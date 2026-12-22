using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Web_Final_Project_sem_5.Data;
using Web_Final_Project_sem_5.Hubs;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Middleware;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Repositories;
using Web_Final_Project_sem_5.Security;
using Web_Final_Project_sem_5.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
builder.Services.AddSignalR();

// Session State Configuration
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Dapper Database Executor & Repositories Dependency Injection
builder.Services.AddScoped<IDbExecutor, DapperDbExecutor>();
builder.Services.AddScoped<IFarmRepository>(sp =>
    new FarmRepository(sp.GetRequiredService<IDbExecutor>()));
builder.Services.AddScoped<ICropRepository>(sp =>
    new CropRepository(sp.GetRequiredService<IDbExecutor>(), sp.GetRequiredService<IMemoryCache>()));
builder.Services.AddScoped<IHarvestRepository>(sp =>
    new HarvestRepository(sp.GetRequiredService<IDbExecutor>()));
builder.Services.AddScoped<ITransactionRepository>(sp =>
    new TransactionRepository(sp.GetRequiredService<IDbExecutor>()));
builder.Services.AddScoped<INotificationRepository>(sp =>
    new NotificationRepository(sp.GetRequiredService<IDbExecutor>()));

// Services Dependency Injection
builder.Services.AddScoped<ICacheService, MemoryCacheService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IWeatherService, WeatherService>();

// Database Connection (EF Core - Identity)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure()));

// ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Policy-Based Authorization (combining Roles & Identity Claims)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(CropCarePolicies.AdminOnly, policy =>
        policy.RequireRole("Admin")
              .RequireClaim(CropCareClaims.AccountStatus, "Active"));

    options.AddPolicy(CropCarePolicies.ManageUsers, policy =>
        policy.RequireRole("Admin")
              .RequireClaim(CropCareClaims.AccountStatus, "Active")
              .RequireClaim(CropCareClaims.Permission, CropCareClaims.Permissions.ManageUsers));

    options.AddPolicy(CropCarePolicies.ManageRoles, policy =>
        policy.RequireRole("Admin")
              .RequireClaim(CropCareClaims.AccountStatus, "Active")
              .RequireClaim(CropCareClaims.Permission, CropCareClaims.Permissions.ManageRoles));

    options.AddPolicy(CropCarePolicies.ManageCropCatalog, policy =>
        policy.RequireRole("Admin")
              .RequireClaim(CropCareClaims.AccountStatus, "Active")
              .RequireClaim(CropCareClaims.Permission, CropCareClaims.Permissions.ManageCropCatalog));

    options.AddPolicy(CropCarePolicies.ActiveFarmer, policy =>
        policy.RequireRole("Farmer")
              .RequireClaim(CropCareClaims.AccountStatus, "Active"));

    options.AddPolicy(CropCarePolicies.FinanceAccess, policy =>
        policy.RequireRole("Farmer")
              .RequireClaim(CropCareClaims.AccountStatus, "Active")
              .RequireClaim(CropCareClaims.Permission, CropCareClaims.Permissions.ManageFinances));
});

var app = builder.Build();

// Auto-migrate EF Core Identity and Initialize Dapper Tables & Admin
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning("DefaultConnection is not configured. Skipping database migration and seeding.");
        }
        else
        {
            var dbContext = services.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.MigrateAsync();

            // Initialize Dapper domain tables
            await DbInitializer.InitializeDatabaseAsync(builder.Configuration);

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles = { "Farmer", "Admin" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Admin credentials seed strictly from configuration/environment variables (no hardcoded passwords)
            var adminEmail = builder.Configuration["AdminSeed:Email"];
            var adminPassword = builder.Configuration["AdminSeed:Password"];
            var adminName = builder.Configuration["AdminSeed:FullName"] ?? "CropCare Administrator";

            if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            {
                var admin = await userManager.FindByEmailAsync(adminEmail);
                if (admin == null)
                {
                    admin = new ApplicationUser
                    {
                        FullName = adminName,
                        UserName = adminEmail,
                        Email = adminEmail,
                        EmailConfirmed = true
                    };

                    var result = await userManager.CreateAsync(admin, adminPassword);
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(admin, "Admin");
                    }
                }
                else if (!await userManager.IsInRoleAsync(admin, "Admin"))
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                }

                if (admin != null)
                {
                    var adminRoles = await userManager.GetRolesAsync(admin);
                    await IdentityClaimHelper.EnsureDefaultClaimsAsync(userManager, admin, adminRoles);
                }
            }
            else
            {
                var logger = services.GetRequiredService<ILogger<Program>>();
                logger.LogInformation("AdminSeed configuration not provided; skipping automatic admin user creation.");
            }
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred during database migration or initialization.");
    }
}

// Configure HTTP request pipeline (order matters: outer exception handler -> logging -> static/routing -> session -> auth -> endpoints).
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<NotificationHub>("/notificationHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

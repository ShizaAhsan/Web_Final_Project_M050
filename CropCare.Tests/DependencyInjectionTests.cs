using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Web_Final_Project_sem_5.Hubs;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Repositories;
using Web_Final_Project_sem_5.Services;

namespace CropCare.Tests
{
    public class DependencyInjectionTests
    {
        [Fact]
        public void AllRepositoriesAndNotificationService_ResolveThroughDI_WithoutAmbiguity()
        {
            var services = new ServiceCollection();

            IConfiguration config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Server=(localdb)\\MSSQLLocalDB;Database=CropCareDB;Trusted_Connection=True;TrustServerCertificate=True"
                })
                .Build();

            services.AddSingleton(config);
            services.AddMemoryCache();
            services.AddSingleton(Mock.Of<IHubContext<NotificationHub>>());

            services.AddScoped<IDbExecutor, DapperDbExecutor>();
            services.AddScoped<IFarmRepository>(sp =>
                new FarmRepository(sp.GetRequiredService<IDbExecutor>()));
            services.AddScoped<ICropRepository>(sp =>
                new CropRepository(sp.GetRequiredService<IDbExecutor>(), sp.GetRequiredService<IMemoryCache>()));
            services.AddScoped<IHarvestRepository>(sp =>
                new HarvestRepository(sp.GetRequiredService<IDbExecutor>()));
            services.AddScoped<ITransactionRepository>(sp =>
                new TransactionRepository(sp.GetRequiredService<IDbExecutor>()));
            services.AddScoped<INotificationRepository>(sp =>
                new NotificationRepository(sp.GetRequiredService<IDbExecutor>()));
            services.AddScoped<INotificationService, NotificationService>();

            using var provider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });

            using var scope = provider.CreateScope();
            var sp = scope.ServiceProvider;

            Assert.IsType<DapperDbExecutor>(sp.GetRequiredService<IDbExecutor>());
            Assert.IsType<FarmRepository>(sp.GetRequiredService<IFarmRepository>());
            Assert.IsType<CropRepository>(sp.GetRequiredService<ICropRepository>());
            Assert.IsType<HarvestRepository>(sp.GetRequiredService<IHarvestRepository>());
            Assert.IsType<TransactionRepository>(sp.GetRequiredService<ITransactionRepository>());
            Assert.IsType<NotificationRepository>(sp.GetRequiredService<INotificationRepository>());
            Assert.IsType<NotificationService>(sp.GetRequiredService<INotificationService>());
        }
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Models.ViewModels;
using Web_Final_Project_sem_5.Security;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Controllers
{
    [Authorize(Roles = "Admin", Policy = CropCarePolicies.AdminOnly)]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IFarmRepository _farmRepository;
        private readonly ICropRepository _cropRepository;
        private readonly IHarvestRepository _harvestRepository;
        private readonly INotificationService _notificationService;
        private readonly ICacheService _cacheService;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IFarmRepository farmRepository,
            ICropRepository cropRepository,
            IHarvestRepository harvestRepository,
            INotificationService notificationService,
            ICacheService cacheService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _farmRepository = farmRepository;
            _cropRepository = cropRepository;
            _harvestRepository = harvestRepository;
            _notificationService = notificationService;
            _cacheService = cacheService;
        }

        public async Task<IActionResult> Dashboard()
        {
            var recentFarmers = (await _userManager.GetUsersInRoleAsync("Farmer"))
                .Take(5)
                .ToList();
            ViewBag.RecentFarmers = recentFarmers;

            var allCrops = (await _cropRepository.GetAllCropsWithDetailsAsync()).ToList();
            ViewBag.PlannedCropsCount = allCrops.Count(c => c.Status == "Planned");
            ViewBag.GrowingCropsCount = allCrops.Count(c => c.Status == "Growing");
            ViewBag.HarvestedCropsCount = allCrops.Count(c => c.Status == "Harvested");
            ViewBag.TotalHarvestCount = await _harvestRepository.GetTotalHarvestsCountAsync();

            return View();
        }

        public async Task<IActionResult> Farmers(string? search)
        {
            var farmers = await _userManager.GetUsersInRoleAsync("Farmer");
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                farmers = farmers.Where(f => (f.FullName != null && f.FullName.ToLower().Contains(search))
                                          || (f.Email != null && f.Email.ToLower().Contains(search))).ToList();
            }
            return View(farmers);
        }

        public async Task<IActionResult> Farms(string? search)
        {
            var farms = await _farmRepository.GetAllFarmsWithFarmerAsync();
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                farms = farms.Where(f => f.FarmName.ToLower().Contains(search) || f.Location.ToLower().Contains(search)).ToList();
            }
            return View(farms);
        }

        public async Task<IActionResult> Crops(string? status)
        {
            var crops = await _cropRepository.GetAllCropsWithDetailsAsync();
            if (!string.IsNullOrWhiteSpace(status))
            {
                crops = crops.Where(c => c.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            return View(crops);
        }

        [Authorize(Policy = CropCarePolicies.ManageCropCatalog)]
        public async Task<IActionResult> CropTypes()
        {
            var types = await _cropRepository.GetCropTypes();
            return View(types);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageCropCatalog)]
        public async Task<IActionResult> AddCropType(CropType cropType)
        {
            if (string.IsNullOrWhiteSpace(cropType.CropName))
            {
                TempData["Error"] = "Crop Name is required.";
                return RedirectToAction(nameof(CropTypes));
            }

            await _cropRepository.AddCropTypeAsync(cropType);
            TempData["Success"] = "New crop type added and cache refreshed!";
            return RedirectToAction(nameof(CropTypes));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageCropCatalog)]
        public async Task<IActionResult> DeleteCropType(int id)
        {
            try
            {
                int rows = await _cropRepository.DeleteCropTypeAsync(id);
                TempData[rows > 0 ? "Success" : "Error"] = rows > 0
                    ? "Crop type deleted and cache invalidated."
                    : "Crop type not found.";
            }
            catch
            {
                TempData["Error"] = "Cannot delete crop type because crops are currently using it.";
            }
            return RedirectToAction(nameof(CropTypes));
        }

        // ---------------- USER MANAGEMENT ----------------

        [Authorize(Policy = CropCarePolicies.ManageUsers)]
        public async Task<IActionResult> Users(string? search)
        {
            var allUsers = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
            var list = new List<AdminUserListItemViewModel>();

            foreach (var user in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var claims = await _userManager.GetClaimsAsync(user);
                bool isLockedOut = await _userManager.IsLockedOutAsync(user);

                list.Add(new AdminUserListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName ?? "(No Name)",
                    Email = user.Email ?? string.Empty,
                    IsLockedOut = isLockedOut,
                    Roles = roles,
                    ClaimCount = claims.Count
                });
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLowerInvariant();
                list = list.Where(u =>
                    u.FullName.ToLowerInvariant().Contains(term) ||
                    u.Email.ToLowerInvariant().Contains(term) ||
                    u.Roles.Any(r => r.ToLowerInvariant().Contains(term))).ToList();
            }

            ViewBag.Search = search;
            return View(list);
        }

        [Authorize(Policy = CropCarePolicies.ManageUsers)]
        public async Task<IActionResult> UserDetails(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            var claims = await _userManager.GetClaimsAsync(user);
            var allRoles = await _roleManager.Roles.Select(r => r.Name!).OrderBy(n => n).ToListAsync();
            var farms = await _farmRepository.GetAllFarmsByFarmerId(user.Id);
            var crops = await _cropRepository.GetAllCropsByFarmerId(user.Id);

            var model = new AdminUserDetailsViewModel
            {
                Id = user.Id,
                FullName = user.FullName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                EmailConfirmed = user.EmailConfirmed,
                IsLockedOut = await _userManager.IsLockedOutAsync(user),
                AssignedRoles = roles,
                AllRoles = allRoles,
                Claims = claims,
                FarmCount = farms.Count(),
                CropCount = crops.Count()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageUsers)]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            if (user.Id == currentUserId)
            {
                TempData["Error"] = "You cannot disable your own active administrator account.";
                return RedirectToAction(nameof(UserDetails), new { id = userId });
            }

            bool currentlyLocked = await _userManager.IsLockedOutAsync(user);
            if (currentlyLocked)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                await SyncAccountStatusClaimAsync(user, "Active");
                TempData["Success"] = $"User {user.Email} has been enabled.";
            }
            else
            {
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                await SyncAccountStatusClaimAsync(user, "Disabled");
                await _userManager.UpdateSecurityStampAsync(user);
                TempData["Success"] = $"User {user.Email} has been disabled.";
            }

            _cacheService.Remove(CacheKeys.AdminDashboardStats);
            return RedirectToAction(nameof(UserDetails), new { id = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageUsers)]
        public async Task<IActionResult> AddUserClaim(string userId, string claimType, string claimValue)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (string.IsNullOrWhiteSpace(claimType) || string.IsNullOrWhiteSpace(claimValue))
            {
                TempData["Error"] = "Both Claim Type and Claim Value are required.";
                return RedirectToAction(nameof(UserDetails), new { id = userId });
            }

            var existing = await _userManager.GetClaimsAsync(user);
            if (existing.Any(c => c.Type == claimType.Trim() && c.Value == claimValue.Trim()))
            {
                TempData["Error"] = "This claim is already assigned to the user.";
                return RedirectToAction(nameof(UserDetails), new { id = userId });
            }

            await _userManager.AddClaimAsync(user, new Claim(claimType.Trim(), claimValue.Trim()));
            await _userManager.UpdateSecurityStampAsync(user);

            TempData["Success"] = $"Claim '{claimType}: {claimValue}' added.";
            return RedirectToAction(nameof(UserDetails), new { id = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageUsers)]
        public async Task<IActionResult> RemoveUserClaim(string userId, string claimType, string claimValue)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            await _userManager.RemoveClaimAsync(user, new Claim(claimType, claimValue));
            await _userManager.UpdateSecurityStampAsync(user);

            TempData["Success"] = $"Claim '{claimType}: {claimValue}' removed.";
            return RedirectToAction(nameof(UserDetails), new { id = userId });
        }

        // ---------------- ROLE MANAGEMENT ----------------

        [Authorize(Policy = CropCarePolicies.ManageRoles)]
        public async Task<IActionResult> Roles()
        {
            var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var roleItems = new List<AdminRoleItemViewModel>();

            foreach (var role in roles)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                roleItems.Add(new AdminRoleItemViewModel
                {
                    RoleId = role.Id,
                    RoleName = role.Name!,
                    UserCount = usersInRole.Count
                });
            }

            var allUsers = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
            var userItems = new List<AdminUserListItemViewModel>();
            foreach (var u in allUsers)
            {
                userItems.Add(new AdminUserListItemViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName ?? "(No Name)",
                    Email = u.Email ?? string.Empty,
                    Roles = await _userManager.GetRolesAsync(u)
                });
            }

            var model = new AdminRolesPageViewModel
            {
                Roles = roleItems,
                Users = userItems
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageRoles)]
        public async Task<IActionResult> CreateRole(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                TempData["Error"] = "Role name is required.";
                return RedirectToAction(nameof(Roles));
            }

            string trimmed = roleName.Trim();
            if (await _roleManager.RoleExistsAsync(trimmed))
            {
                TempData["Error"] = $"Role '{trimmed}' already exists.";
                return RedirectToAction(nameof(Roles));
            }

            var result = await _roleManager.CreateAsync(new IdentityRole(trimmed));
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Role '{trimmed}' created successfully!"
                : string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Roles));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageRoles)]
        public async Task<IActionResult> DeleteRole(string roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null) return NotFound();

            if (role.Name == "Admin" || role.Name == "Farmer")
            {
                TempData["Error"] = $"Core role '{role.Name}' cannot be deleted.";
                return RedirectToAction(nameof(Roles));
            }

            var result = await _roleManager.DeleteAsync(role);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Role '{role.Name}' deleted."
                : string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Roles));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageRoles)]
        public async Task<IActionResult> AssignUserRole(string userId, string roleName, string? returnTo)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (string.IsNullOrWhiteSpace(roleName) || !await _roleManager.RoleExistsAsync(roleName))
            {
                TempData["Error"] = "Selected role does not exist.";
                return returnTo == "UserDetails"
                    ? RedirectToAction(nameof(UserDetails), new { id = userId })
                    : RedirectToAction(nameof(Roles));
            }

            if (!await _userManager.IsInRoleAsync(user, roleName))
            {
                await _userManager.AddToRoleAsync(user, roleName);
                var updatedRoles = await _userManager.GetRolesAsync(user);
                await IdentityClaimHelper.EnsureDefaultClaimsAsync(_userManager, user, updatedRoles);
                await _userManager.UpdateSecurityStampAsync(user);
                _cacheService.Remove(CacheKeys.AdminDashboardStats);
                TempData["Success"] = $"Assigned role '{roleName}' to {user.Email}.";
            }
            else
            {
                TempData["Error"] = $"{user.Email} already has the '{roleName}' role.";
            }

            return returnTo == "UserDetails"
                ? RedirectToAction(nameof(UserDetails), new { id = userId })
                : RedirectToAction(nameof(Roles));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = CropCarePolicies.ManageRoles)]
        public async Task<IActionResult> RemoveUserRole(string userId, string roleName, string? returnTo)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            if (user.Id == currentUserId && roleName == "Admin")
            {
                TempData["Error"] = "You cannot remove your own Admin role while signed in.";
                return returnTo == "UserDetails"
                    ? RedirectToAction(nameof(UserDetails), new { id = userId })
                    : RedirectToAction(nameof(Roles));
            }

            if (await _userManager.IsInRoleAsync(user, roleName))
            {
                await _userManager.RemoveFromRoleAsync(user, roleName);
                await _userManager.UpdateSecurityStampAsync(user);
                _cacheService.Remove(CacheKeys.AdminDashboardStats);
                TempData["Success"] = $"Removed role '{roleName}' from {user.Email}.";
            }

            return returnTo == "UserDetails"
                ? RedirectToAction(nameof(UserDetails), new { id = userId })
                : RedirectToAction(nameof(Roles));
        }

        public IActionResult Notifications()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendNotification(string target, string title, string message)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "Title and message are required.";
                return RedirectToAction(nameof(Notifications));
            }

            if (target == "Farmers")
            {
                await _notificationService.SendNotificationToRoleAsync("Farmer", title, message);
            }
            else
            {
                await _notificationService.SendBroadcastNotificationAsync(title, message);
            }

            TempData["Success"] = $"Real-time notification dispatched to {target}!";
            return RedirectToAction(nameof(Notifications));
        }

        private async Task SyncAccountStatusClaimAsync(ApplicationUser user, string newStatus)
        {
            var claims = await _userManager.GetClaimsAsync(user);
            var existingStatusClaims = claims.Where(c => c.Type == CropCareClaims.AccountStatus).ToList();
            if (existingStatusClaims.Count > 0)
            {
                await _userManager.RemoveClaimsAsync(user, existingStatusClaims);
            }
            await _userManager.AddClaimAsync(user, new Claim(CropCareClaims.AccountStatus, newStatus));
        }
    }
}

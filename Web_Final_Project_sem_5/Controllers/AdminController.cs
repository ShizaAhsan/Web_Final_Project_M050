using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFarmRepository _farmRepository;
        private readonly ICropRepository _cropRepository;
        private readonly INotificationService _notificationService;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            IFarmRepository farmRepository,
            ICropRepository cropRepository,
            INotificationService notificationService)
        {
            _userManager = userManager;
            _farmRepository = farmRepository;
            _cropRepository = cropRepository;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Dashboard()
        {
            var recentFarmers = (await _userManager.GetUsersInRoleAsync("Farmer"))
                .Take(5)
                .ToList();
            ViewBag.RecentFarmers = recentFarmers;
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

        public async Task<IActionResult> CropTypes()
        {
            var types = await _cropRepository.GetCropTypes();
            return View(types);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCropType(CropType cropType)
        {
            if (string.IsNullOrWhiteSpace(cropType.CropName))
            {
                TempData["Error"] = "Crop Name is required.";
                return RedirectToAction(nameof(CropTypes));
            }

            using var connection = new Microsoft.Data.SqlClient.SqlConnection(
                HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"));
            
            await Dapper.SqlMapper.ExecuteAsync(connection, 
                "INSERT INTO CropTypes (CropName, Description) VALUES (@CropName, @Description)", cropType);

            // Invalidate cache
            var cache = HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>();
            cache.Remove("CropTypes_List");

            TempData["Success"] = "New crop type added!";
            return RedirectToAction(nameof(CropTypes));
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
    }
}

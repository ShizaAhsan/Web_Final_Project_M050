using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Security;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Controllers
{
    [Authorize(Roles = "Farmer", Policy = CropCarePolicies.ActiveFarmer)]
    public class HarvestController : Controller
    {
        private readonly IHarvestRepository _harvestRepository;
        private readonly ICropRepository _cropRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notificationService;
        private readonly ICacheService _cacheService;

        public HarvestController(
            IHarvestRepository harvestRepository,
            ICropRepository cropRepository,
            UserManager<ApplicationUser> userManager,
            INotificationService notificationService,
            ICacheService cacheService)
        {
            _harvestRepository = harvestRepository;
            _cropRepository = cropRepository;
            _userManager = userManager;
            _notificationService = notificationService;
            _cacheService = cacheService;
        }

        public async Task<IActionResult> Index()
        {
            var farmerId = _userManager.GetUserId(User)!;
            var harvests = await _harvestRepository.GetAllByFarmerIdAsync(farmerId);
            var activeCrops = await _cropRepository.GetAllCropsByFarmerId(farmerId);

            ViewBag.ActiveCrops = activeCrops.Where(c => c.Status != "Harvested");
            return View(harvests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordHarvest(Harvest harvest)
        {
            var farmerId = _userManager.GetUserId(User)!;
            if (harvest.CropId <= 0 || harvest.Quantity <= 0)
            {
                TempData["Error"] = "Please provide valid harvest details.";
                return RedirectToAction(nameof(Index));
            }

            harvest.FarmerId = farmerId;
            if (harvest.HarvestDate == default)
            {
                harvest.HarvestDate = DateTime.Today;
            }

            await _harvestRepository.AddHarvestAsync(harvest);
            _cacheService.Remove(CacheKeys.FarmerStats(farmerId));
            _cacheService.Remove(CacheKeys.AdminDashboardStats);

            await _notificationService.SendNotificationToUserAsync(
                farmerId,
                "Harvest Recorded",
                $"Harvest record of {harvest.Quantity} {harvest.Unit} saved successfully.");

            TempData["Success"] = "Harvest recorded and crop status updated to Harvested!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var farmerId = _userManager.GetUserId(User)!;
            int rows = await _harvestRepository.DeleteHarvestAsync(id, farmerId);
            if (rows > 0)
            {
                _cacheService.Remove(CacheKeys.FarmerStats(farmerId));
                _cacheService.Remove(CacheKeys.AdminDashboardStats);
            }
            TempData["Success"] = "Harvest entry deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}

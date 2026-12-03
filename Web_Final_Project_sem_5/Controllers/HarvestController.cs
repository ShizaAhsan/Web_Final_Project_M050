using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Controllers
{
    [Authorize(Roles = "Farmer")]
    public class HarvestController : Controller
    {
        private readonly IHarvestRepository _harvestRepository;
        private readonly ICropRepository _cropRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notificationService;

        public HarvestController(
            IHarvestRepository harvestRepository,
            ICropRepository cropRepository,
            UserManager<ApplicationUser> userManager,
            INotificationService notificationService)
        {
            _harvestRepository = harvestRepository;
            _cropRepository = cropRepository;
            _userManager = userManager;
            _notificationService = notificationService;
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
            await _harvestRepository.DeleteHarvestAsync(id, farmerId);
            TempData["Success"] = "Harvest entry deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}

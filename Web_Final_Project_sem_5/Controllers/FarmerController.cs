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
    public class FarmerController : Controller
    {
        private readonly IFarmRepository _farmRepository;
        private readonly ICropRepository _cropRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICacheService _cacheService;

        public FarmerController(
            IFarmRepository farmRepository,
            ICropRepository cropRepository,
            UserManager<ApplicationUser> userManager,
            ICacheService cacheService)
        {
            _farmRepository = farmRepository;
            _cropRepository = cropRepository;
            _userManager = userManager;
            _cacheService = cacheService;
        }

        private string GetFarmerId()
        {
            return _userManager.GetUserId(User)!;
        }

        private void InvalidateStatsCache(string farmerId)
        {
            _cacheService.Remove(CacheKeys.FarmerStats(farmerId));
            _cacheService.Remove(CacheKeys.AdminDashboardStats);
        }

        public async Task<IActionResult> Dashboard()
        {
            string farmerId = GetFarmerId();
            var crops = await _cropRepository.GetAllCropsByFarmerId(farmerId);
            ViewBag.RecentCrops = crops.Take(5);
            return View();
        }

        // ---------------- MY FARMS ----------------

        [HttpGet]
        public async Task<IActionResult> MyFarms()
        {
            string farmerId = GetFarmerId();
            var farms = await _farmRepository.GetAllFarmsByFarmerId(farmerId);
            return View(farms);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFarm(Farm farm)
        {
            if (string.IsNullOrWhiteSpace(farm.FarmName) ||
                string.IsNullOrWhiteSpace(farm.Location) ||
                farm.LandArea <= 0 ||
                string.IsNullOrWhiteSpace(farm.AreaUnit))
            {
                TempData["Error"] = "Please enter valid farm details.";
                return RedirectToAction(nameof(MyFarms));
            }

            farm.FarmerId = GetFarmerId();
            await _farmRepository.AddFarm(farm);
            InvalidateStatsCache(farm.FarmerId);
            TempData["Success"] = "Farm added successfully!";
            return RedirectToAction(nameof(MyFarms));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFarm(Farm farm)
        {
            string farmerId = GetFarmerId();
            var existingFarm = await _farmRepository.GetFarmById(farm.FarmId, farmerId);
            if (existingFarm == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(farm.FarmName) ||
                string.IsNullOrWhiteSpace(farm.Location) ||
                farm.LandArea <= 0 ||
                string.IsNullOrWhiteSpace(farm.AreaUnit))
            {
                TempData["Error"] = "Please enter valid farm details.";
                return RedirectToAction(nameof(MyFarms));
            }

            farm.FarmerId = farmerId;
            await _farmRepository.UpdateFarm(farm);
            InvalidateStatsCache(farmerId);
            TempData["Success"] = "Farm updated successfully!";
            return RedirectToAction(nameof(MyFarms));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFarm(int id)
        {
            string farmerId = GetFarmerId();
            int result = await _farmRepository.DeleteFarm(id, farmerId);
            if (result > 0)
            {
                InvalidateStatsCache(farmerId);
            }

            TempData[result > 0 ? "Success" : "Error"] =
                result > 0 ? "Farm removed successfully!" : "Farm not found.";

            return RedirectToAction(nameof(MyFarms));
        }

        // ---------------- MY CROPS ----------------

        [HttpGet]
        public async Task<IActionResult> MyCrops()
        {
            string farmerId = GetFarmerId();
            var crops = await _cropRepository.GetAllCropsByFarmerId(farmerId);
            ViewBag.Farms = await _farmRepository.GetAllFarmsByFarmerId(farmerId);
            ViewBag.CropTypes = await _cropRepository.GetCropTypes();
            return View(crops);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCrop(Crop crop)
        {
            if (crop.FarmId <= 0 ||
                crop.CropTypeId <= 0 ||
                crop.SowingDate == default ||
                crop.ExpectedHarvestDate == default ||
                crop.ExpectedHarvestDate < crop.SowingDate)
            {
                TempData["Error"] = "Please enter valid crop details.";
                return RedirectToAction(nameof(MyCrops));
            }

            string farmerId = GetFarmerId();
            crop.Status = "Planned";
            int result = await _cropRepository.AddCrop(crop, farmerId);
            if (result > 0)
            {
                InvalidateStatsCache(farmerId);
            }

            TempData[result > 0 ? "Success" : "Error"] =
                result > 0 ? "Crop added successfully!" : "Farm not found. Please select your own farm.";

            return RedirectToAction(nameof(MyCrops));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCrop(Crop crop)
        {
            string farmerId = GetFarmerId();
            var existingCrop = await _cropRepository.GetCropById(crop.CropId, farmerId);
            if (existingCrop == null)
            {
                return NotFound();
            }

            if (crop.FarmId <= 0 ||
                crop.CropTypeId <= 0 ||
                crop.SowingDate == default ||
                crop.ExpectedHarvestDate == default ||
                crop.ExpectedHarvestDate < crop.SowingDate)
            {
                TempData["Error"] = "Please enter valid crop details.";
                return RedirectToAction(nameof(MyCrops));
            }

            int result = await _cropRepository.UpdateCrop(crop, farmerId);
            if (result > 0)
            {
                InvalidateStatsCache(farmerId);
            }

            TempData[result > 0 ? "Success" : "Error"] =
                result > 0 ? "Crop updated successfully!" : "Crop could not be updated.";

            return RedirectToAction(nameof(MyCrops));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCropStatus(int id, string status)
        {
            string[] allowedStatuses = { "Planned", "Growing", "Harvested" };
            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Invalid crop status.";
                return RedirectToAction(nameof(MyCrops));
            }

            string farmerId = GetFarmerId();
            int result = await _cropRepository.UpdateCropStatus(id, status, farmerId);
            if (result > 0)
            {
                InvalidateStatsCache(farmerId);
            }

            TempData[result > 0 ? "Success" : "Error"] =
                result > 0 ? "Crop status updated!" : "Crop not found.";

            return RedirectToAction(nameof(MyCrops));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCrop(int id)
        {
            string farmerId = GetFarmerId();
            int result = await _cropRepository.DeleteCrop(id, farmerId);
            if (result > 0)
            {
                InvalidateStatsCache(farmerId);
            }

            TempData[result > 0 ? "Success" : "Error"] =
                result > 0 ? "Crop removed!" : "Crop not found.";

            return RedirectToAction(nameof(MyCrops));
        }

        // ---------------- PROFILE ----------------

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string fullName, string? currentPassword, string? newPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(fullName))
            {
                user.FullName = fullName.Trim();
                await _userManager.UpdateAsync(user);
            }

            if (!string.IsNullOrWhiteSpace(currentPassword) && !string.IsNullOrWhiteSpace(newPassword))
            {
                var changeResult = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
                if (!changeResult.Succeeded)
                {
                    TempData["Error"] = string.Join(", ", changeResult.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Profile));
                }
            }

            TempData["Success"] = "Profile details updated successfully!";
            return RedirectToAction(nameof(Profile));
        }
    }
}

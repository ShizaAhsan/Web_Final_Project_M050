using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.ViewComponents
{
    public class AdminStatsViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalFarmers { get; set; }
        public int TotalFarms { get; set; }
        public int TotalCrops { get; set; }
        public int TotalHarvests { get; set; }
        public int TotalCropTypes { get; set; }
    }

    public class AdminStatsViewComponent : ViewComponent
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFarmRepository _farmRepo;
        private readonly ICropRepository _cropRepo;
        private readonly IHarvestRepository _harvestRepo;
        private readonly ICacheService _cacheService;

        public AdminStatsViewComponent(
            UserManager<ApplicationUser> userManager,
            IFarmRepository farmRepo,
            ICropRepository cropRepo,
            IHarvestRepository harvestRepo,
            ICacheService cacheService)
        {
            _userManager = userManager;
            _farmRepo = farmRepo;
            _cropRepo = cropRepo;
            _harvestRepo = harvestRepo;
            _cacheService = cacheService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (_cacheService.TryGetValue(CacheKeys.AdminDashboardStats, out AdminStatsViewModel? cachedStats) && cachedStats != null)
            {
                return View(cachedStats);
            }

            var totalUsers = await _userManager.Users.CountAsync();
            var farmers = await _userManager.GetUsersInRoleAsync("Farmer");
            var allFarms = await _farmRepo.GetAllAsync();
            var allCrops = await _cropRepo.GetAllAsync();
            var totalHarvests = await _harvestRepo.GetTotalHarvestsCountAsync();
            var cropTypes = await _cropRepo.GetCropTypes();

            var model = new AdminStatsViewModel
            {
                TotalUsers = totalUsers,
                TotalFarmers = farmers.Count,
                TotalFarms = allFarms.Count(),
                TotalCrops = allCrops.Count(),
                TotalHarvests = totalHarvests,
                TotalCropTypes = cropTypes.Count()
            };

            _cacheService.Set(CacheKeys.AdminDashboardStats, model, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(2));
            return View(model);
        }
    }
}

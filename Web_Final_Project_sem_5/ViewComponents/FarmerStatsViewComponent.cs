using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.ViewComponents
{
    public class FarmerStatsViewModel
    {
        public int TotalFarms { get; set; }
        public int ActiveCrops { get; set; }
        public int UpcomingHarvests { get; set; }
        public decimal NetProfitLoss { get; set; }
    }

    public class FarmerStatsViewComponent : ViewComponent
    {
        private readonly IFarmRepository _farmRepo;
        private readonly ICropRepository _cropRepo;
        private readonly ITransactionRepository _transactionRepo;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICacheService _cacheService;

        public FarmerStatsViewComponent(
            IFarmRepository farmRepo,
            ICropRepository cropRepo,
            ITransactionRepository transactionRepo,
            UserManager<ApplicationUser> userManager,
            ICacheService cacheService)
        {
            _farmRepo = farmRepo;
            _cropRepo = cropRepo;
            _transactionRepo = transactionRepo;
            _userManager = userManager;
            _cacheService = cacheService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var farmerId = _userManager.GetUserId(HttpContext.User);
            if (string.IsNullOrEmpty(farmerId))
            {
                return View(new FarmerStatsViewModel());
            }

            string cacheKey = CacheKeys.FarmerStats(farmerId);
            if (_cacheService.TryGetValue(cacheKey, out FarmerStatsViewModel? cachedModel) && cachedModel != null)
            {
                return View(cachedModel);
            }

            var farms = await _farmRepo.GetAllFarmsByFarmerId(farmerId);
            var activeCropsCount = await _cropRepo.GetActiveCropsCountAsync(farmerId);
            var upcomingCrops = await _cropRepo.GetUpcomingHarvestCropsAsync(farmerId, 30);
            var (income, expense) = await _transactionRepo.GetFinancialSummaryAsync(farmerId);

            var model = new FarmerStatsViewModel
            {
                TotalFarms = farms.Count(),
                ActiveCrops = activeCropsCount,
                UpcomingHarvests = upcomingCrops.Count(),
                NetProfitLoss = income - expense
            };

            _cacheService.Set(cacheKey, model, TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1));
            return View(model);
        }
    }
}

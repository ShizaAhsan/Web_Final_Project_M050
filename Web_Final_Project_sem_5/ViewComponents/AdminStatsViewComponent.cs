using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.ViewComponents
{
    public class AdminStatsViewModel
    {
        public int TotalFarmers { get; set; }
        public int TotalFarms { get; set; }
        public int TotalCrops { get; set; }
        public int TotalCropTypes { get; set; }
    }

    public class AdminStatsViewComponent : ViewComponent
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFarmRepository _farmRepo;
        private readonly ICropRepository _cropRepo;

        public AdminStatsViewComponent(
            UserManager<ApplicationUser> userManager,
            IFarmRepository farmRepo,
            ICropRepository cropRepo)
        {
            _userManager = userManager;
            _farmRepo = farmRepo;
            _cropRepo = cropRepo;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var farmers = await _userManager.GetUsersInRoleAsync("Farmer");
            var allFarms = await _farmRepo.GetAllAsync();
            var allCrops = await _cropRepo.GetAllAsync();
            var cropTypes = await _cropRepo.GetCropTypes();

            var model = new AdminStatsViewModel
            {
                TotalFarmers = farmers.Count,
                TotalFarms = allFarms.Count(),
                TotalCrops = allCrops.Count(),
                TotalCropTypes = cropTypes.Count()
            };

            return View(model);
        }
    }
}

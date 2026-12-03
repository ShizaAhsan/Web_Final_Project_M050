using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.ViewComponents
{
    public class UpcomingHarvestsViewComponent : ViewComponent
    {
        private readonly ICropRepository _cropRepo;
        private readonly UserManager<ApplicationUser> _userManager;

        public UpcomingHarvestsViewComponent(ICropRepository cropRepo, UserManager<ApplicationUser> userManager)
        {
            _cropRepo = cropRepo;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(int days = 30)
        {
            var farmerId = _userManager.GetUserId(HttpContext.User);
            if (string.IsNullOrEmpty(farmerId))
            {
                return View(Enumerable.Empty<Crop>());
            }

            var upcomingCrops = await _cropRepo.GetUpcomingHarvestCropsAsync(farmerId, days);
            return View(upcomingCrops);
        }
    }
}

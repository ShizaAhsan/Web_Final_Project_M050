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
    public class WeatherController : Controller
    {
        private readonly IWeatherService _weatherService;
        private readonly IFarmRepository _farmRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public WeatherController(
            IWeatherService weatherService,
            IFarmRepository farmRepository,
            UserManager<ApplicationUser> userManager)
        {
            _weatherService = weatherService;
            _farmRepository = farmRepository;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string? location)
        {
            var farmerId = _userManager.GetUserId(User)!;
            var farms = (await _farmRepository.GetAllFarmsByFarmerId(farmerId)).ToList();
            ViewBag.Farms = farms;

            // Check if user selected location, or pick from session or first farm
            var sessionFarmLoc = HttpContext.Session.GetString("SelectedFarmLocation");

            string queryLocation = location
                ?? sessionFarmLoc
                ?? farms.FirstOrDefault()?.Location
                ?? "Lahore";

            // Save to session
            HttpContext.Session.SetString("SelectedFarmLocation", queryLocation);

            var weather = await _weatherService.GetWeatherForLocationAsync(queryLocation);
            return View(weather);
        }
    }
}

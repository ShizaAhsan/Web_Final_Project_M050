using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Models.ViewModels;
using Web_Final_Project_sem_5.Security;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ICacheService _cacheService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ICacheService cacheService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _cacheService = cacheService;
        }

        // LOGIN - GET
        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        // LOGIN - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    success = false,
                    message = "Please enter valid login information."
                });
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid email or password."
                });
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                return Json(new
                {
                    success = false,
                    message = "Your account has been disabled or locked. Please contact an administrator."
                });
            }

            bool hasRole = await _userManager.IsInRoleAsync(user, model.Role);

            if (!hasRole)
            {
                return Json(new
                {
                    success = false,
                    message = "Selected role does not match your account."
                });
            }

            var roles = await _userManager.GetRolesAsync(user);
            await IdentityClaimHelper.EnsureDefaultClaimsAsync(_userManager, user, roles);

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true
            );

            if (result.IsLockedOut)
            {
                return Json(new
                {
                    success = false,
                    message = "Your account is locked. Please contact an administrator."
                });
            }

            if (result.Succeeded)
            {
                string? redirectUrl = model.Role == "Admin"
                    ? Url.Action("Dashboard", "Admin")
                    : Url.Action("Dashboard", "Farmer");

                return Json(new
                {
                    success = true,
                    redirectUrl = redirectUrl
                });
            }

            return Json(new
            {
                success = false,
                message = "Invalid email or password."
            });
        }

        // SIGNUP - GET
        [HttpGet]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string roleName = model.Role;

            // Create role if it does not exist
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole(roleName));

                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }

                    return View(model);
                }
            }

            // Create user
            var user = new ApplicationUser
            {
                FullName = model.FullName,
                Email = model.Email,
                UserName = model.Email
            };

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            // Assign selected role
            var roleAssignment = await _userManager.AddToRoleAsync(
                user, roleName);

            if (!roleAssignment.Succeeded)
            {
                foreach (var error in roleAssignment.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await _userManager.DeleteAsync(user);
                return View(model);
            }

            await IdentityClaimHelper.EnsureDefaultClaimsAsync(_userManager, user, new List<string> { roleName });
            _cacheService.Remove(CacheKeys.AdminDashboardStats);

            await _signInManager.SignInAsync(user, isPersistent: false);

            TempData["SuccessMessage"] =
                $"Registration Successful! Welcome to CropCare as {roleName}.";

            if (roleName == "Admin")
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            return RedirectToAction("Dashboard", "Farmer");
        }

        // LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        // ACCESS DENIED
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Existing Register route
        public IActionResult Register()
        {
            return RedirectToAction("SignUp");
        }
    }
}

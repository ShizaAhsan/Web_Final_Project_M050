using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Security;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Controllers
{
    [Authorize(Roles = "Farmer", Policy = CropCarePolicies.FinanceAccess)]
    public class FinanceController : Controller
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly IFarmRepository _farmRepository;
        private readonly ICropRepository _cropRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICacheService _cacheService;

        public FinanceController(
            ITransactionRepository transactionRepository,
            IFarmRepository farmRepository,
            ICropRepository cropRepository,
            UserManager<ApplicationUser> userManager,
            ICacheService cacheService)
        {
            _transactionRepository = transactionRepository;
            _farmRepository = farmRepository;
            _cropRepository = cropRepository;
            _userManager = userManager;
            _cacheService = cacheService;
        }

        public async Task<IActionResult> Index()
        {
            var farmerId = _userManager.GetUserId(User)!;
            var transactions = await _transactionRepository.GetAllByFarmerIdAsync(farmerId);
            var (income, expense) = await _transactionRepository.GetFinancialSummaryAsync(farmerId);

            ViewBag.Farms = await _farmRepository.GetAllFarmsByFarmerId(farmerId);
            ViewBag.Crops = await _cropRepository.GetAllCropsByFarmerId(farmerId);
            ViewBag.TotalIncome = income;
            ViewBag.TotalExpense = expense;
            ViewBag.NetProfit = income - expense;

            return View(transactions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTransaction(Transaction transaction)
        {
            var farmerId = _userManager.GetUserId(User)!;
            if (transaction.Amount <= 0 || string.IsNullOrWhiteSpace(transaction.Category))
            {
                TempData["Error"] = "Please enter valid transaction details.";
                return RedirectToAction(nameof(Index));
            }

            transaction.FarmerId = farmerId;
            if (transaction.TransactionDate == default)
            {
                transaction.TransactionDate = DateTime.Today;
            }

            await _transactionRepository.AddTransactionAsync(transaction);
            _cacheService.Remove(CacheKeys.FarmerStats(farmerId));
            TempData["Success"] = $"{transaction.Type} entry added successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var farmerId = _userManager.GetUserId(User)!;
            int rows = await _transactionRepository.DeleteTransactionAsync(id, farmerId);
            if (rows > 0)
            {
                _cacheService.Remove(CacheKeys.FarmerStats(farmerId));
            }
            TempData["Success"] = "Transaction removed.";
            return RedirectToAction(nameof(Index));
        }
    }
}

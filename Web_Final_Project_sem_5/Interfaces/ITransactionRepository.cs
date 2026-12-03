using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Interfaces
{
    public interface ITransactionRepository : IRepository<Transaction>
    {
        Task<IEnumerable<Transaction>> GetAllByFarmerIdAsync(string farmerId);
        Task<Transaction?> GetByIdAndFarmerAsync(int transactionId, string farmerId);
        Task<int> AddTransactionAsync(Transaction transaction);
        Task<int> DeleteTransactionAsync(int transactionId, string farmerId);
        Task<(decimal TotalIncome, decimal TotalExpense)> GetFinancialSummaryAsync(string farmerId);
    }
}

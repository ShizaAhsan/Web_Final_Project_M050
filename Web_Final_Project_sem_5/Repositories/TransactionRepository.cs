using Dapper;
using Microsoft.Data.SqlClient;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Repositories
{
    public class TransactionRepository : Repository<Transaction>, ITransactionRepository
    {
        public TransactionRepository(IConfiguration configuration) : base(configuration, "Transactions")
        {
        }

        public async Task<IEnumerable<Transaction>> GetAllByFarmerIdAsync(string farmerId)
        {
            using var connection = CreateConnection();
            string query = @"
                SELECT t.*, f.FarmName, ct.CropName
                FROM Transactions t
                LEFT JOIN Farms f ON t.FarmId = f.FarmId
                LEFT JOIN Crops c ON t.CropId = c.CropId
                LEFT JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                WHERE t.FarmerId = @FarmerId
                ORDER BY t.TransactionDate DESC, t.CreatedAt DESC";

            return await connection.QueryAsync<Transaction>(query, new { FarmerId = farmerId });
        }

        public async Task<Transaction?> GetByIdAndFarmerAsync(int transactionId, string farmerId)
        {
            using var connection = CreateConnection();
            string query = @"
                SELECT t.*, f.FarmName, ct.CropName
                FROM Transactions t
                LEFT JOIN Farms f ON t.FarmId = f.FarmId
                LEFT JOIN Crops c ON t.CropId = c.CropId
                LEFT JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                WHERE t.TransactionId = @TransactionId AND t.FarmerId = @FarmerId";

            return await connection.QueryFirstOrDefaultAsync<Transaction>(query, new { TransactionId = transactionId, FarmerId = farmerId });
        }

        public async Task<int> AddTransactionAsync(Transaction transaction)
        {
            using var connection = CreateConnection();
            string query = @"
                INSERT INTO Transactions (FarmerId, FarmId, CropId, Type, Category, Amount, TransactionDate, Description, CreatedAt)
                VALUES (@FarmerId, @FarmId, @CropId, @Type, @Category, @Amount, @TransactionDate, @Description, GETDATE())";

            return await connection.ExecuteAsync(query, transaction);
        }

        public async Task<int> DeleteTransactionAsync(int transactionId, string farmerId)
        {
            using var connection = CreateConnection();
            string query = "DELETE FROM Transactions WHERE TransactionId = @TransactionId AND FarmerId = @FarmerId";
            return await connection.ExecuteAsync(query, new { TransactionId = transactionId, FarmerId = farmerId });
        }

        public async Task<(decimal TotalIncome, decimal TotalExpense)> GetFinancialSummaryAsync(string farmerId)
        {
            using var connection = CreateConnection();
            string query = @"
                SELECT 
                    ISNULL(SUM(CASE WHEN Type = 'Income' THEN Amount ELSE 0 END), 0) AS TotalIncome,
                    ISNULL(SUM(CASE WHEN Type = 'Expense' THEN Amount ELSE 0 END), 0) AS TotalExpense
                FROM Transactions
                WHERE FarmerId = @FarmerId";

            var summary = await connection.QueryFirstOrDefaultAsync<dynamic>(query, new { FarmerId = farmerId });
            if (summary == null) return (0m, 0m);

            return ((decimal)summary.TotalIncome, (decimal)summary.TotalExpense);
        }
    }
}

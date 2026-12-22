using Moq;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Repositories;

namespace CropCare.Tests
{
    public class HarvestTransactionNotificationRepositoryTests
    {
        [Fact]
        public async Task HarvestRepository_AddGetDeleteAndCount_Work()
        {
            var mockDb = new Mock<IDbExecutor>();
            var repo = new HarvestRepository(mockDb.Object);

            var harvest = new Harvest { HarvestId = 1, CropId = 4, FarmerId = "f1", Quantity = 250, Unit = "Kg" };

            mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("INSERT INTO Harvests")), harvest)).ReturnsAsync(1);
            mockDb.Setup(db => db.QueryFirstOrDefaultAsync<Harvest>(It.IsAny<string>(), It.IsAny<object?>())).ReturnsAsync(harvest);
            mockDb.Setup(db => db.ExecuteScalarAsync<int>(It.Is<string>(s => s.Contains("SELECT COUNT(1) FROM Harvests")), null)).ReturnsAsync(12);
            mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("DELETE FROM Harvests")), It.IsAny<object?>())).ReturnsAsync(1);

            Assert.Equal(1, await repo.AddHarvestAsync(harvest));
            var fetched = await repo.GetByIdAndFarmerAsync(1, "f1");
            Assert.NotNull(fetched);
            Assert.Equal(250, fetched!.Quantity);
            Assert.Equal(12, await repo.GetTotalHarvestsCountAsync());
            Assert.Equal(1, await repo.DeleteHarvestAsync(1, "f1"));
        }

        [Fact]
        public async Task HarvestRepository_GetByIdAndFarmerAsync_WhenMissing_ReturnsNull()
        {
            var mockDb = new Mock<IDbExecutor>();
            var repo = new HarvestRepository(mockDb.Object);

            mockDb.Setup(db => db.QueryFirstOrDefaultAsync<Harvest>(It.IsAny<string>(), It.IsAny<object?>()))
                  .ReturnsAsync((Harvest?)null);

            var result = await repo.GetByIdAndFarmerAsync(999, "f1");

            Assert.Null(result);
        }

        [Fact]
        public async Task TransactionRepository_CrudAndSummary_Work()
        {
            var mockDb = new Mock<IDbExecutor>();
            var repo = new TransactionRepository(mockDb.Object);

            var tx = new Transaction { TransactionId = 2, FarmerId = "f1", Type = "Income", Category = "Crop Sale", Amount = 50000 };

            mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("INSERT INTO Transactions")), tx)).ReturnsAsync(1);
            mockDb.Setup(db => db.QueryAsync<Transaction>(It.IsAny<string>(), It.IsAny<object?>())).ReturnsAsync(new List<Transaction> { tx });
            mockDb.Setup(db => db.QueryFirstOrDefaultAsync<FinancialSummaryRow>(It.IsAny<string>(), It.IsAny<object?>()))
                  .ReturnsAsync(new FinancialSummaryRow { TotalIncome = 50000m, TotalExpense = 18000m });
            mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("DELETE FROM Transactions")), It.IsAny<object?>())).ReturnsAsync(1);

            Assert.Equal(1, await repo.AddTransactionAsync(tx));
            var list = await repo.GetAllByFarmerIdAsync("f1");
            Assert.Single(list);

            var (income, expense) = await repo.GetFinancialSummaryAsync("f1");
            Assert.Equal(50000m, income);
            Assert.Equal(18000m, expense);

            Assert.Equal(1, await repo.DeleteTransactionAsync(2, "f1"));
        }

        [Fact]
        public async Task TransactionRepository_GetFinancialSummaryAsync_WhenNull_ReturnsZeros()
        {
            var mockDb = new Mock<IDbExecutor>();
            var repo = new TransactionRepository(mockDb.Object);

            mockDb.Setup(db => db.QueryFirstOrDefaultAsync<FinancialSummaryRow>(It.IsAny<string>(), It.IsAny<object?>()))
                  .ReturnsAsync((FinancialSummaryRow?)null);

            var (income, expense) = await repo.GetFinancialSummaryAsync("unknown");

            Assert.Equal(0m, income);
            Assert.Equal(0m, expense);
        }

        [Fact]
        public async Task NotificationRepository_ReadMarkAndCount_Work()
        {
            var mockDb = new Mock<IDbExecutor>();
            var repo = new NotificationRepository(mockDb.Object);

            var notifications = new List<Notification>
            {
                new Notification { NotificationId = 1, Title = "Alert", Message = "Irrigate tomorrow", IsRead = false }
            };

            mockDb.Setup(db => db.QueryAsync<Notification>(It.IsAny<string>(), It.IsAny<object?>())).ReturnsAsync(notifications);
            mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("SET IsRead = 1")), It.IsAny<object?>())).ReturnsAsync(1);
            mockDb.Setup(db => db.ExecuteScalarAsync<int>(It.IsAny<string>(), It.IsAny<object?>())).ReturnsAsync(3);

            var result = await repo.GetUserNotificationsAsync("u1", "Farmer");
            Assert.Single(result);
            Assert.Equal(1, await repo.MarkAsReadAsync(1));
            Assert.Equal(3, await repo.GetUnreadCountAsync("u1", "Farmer"));
        }
    }
}

using Moq;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Repositories;

namespace CropCare.Tests
{
    public class FarmRepositoryTests
    {
        private readonly Mock<IDbExecutor> _mockDb;
        private readonly FarmRepository _repository;

        public FarmRepositoryTests()
        {
            _mockDb = new Mock<IDbExecutor>();
            _repository = new FarmRepository(_mockDb.Object);
        }

        [Fact]
        public async Task GetAllFarmsByFarmerId_ReturnsFarmerFarms()
        {
            var expected = new List<Farm>
            {
                new Farm { FarmId = 1, FarmerId = "farmer-1", FarmName = "Green Valley", Location = "Lahore", LandArea = 10, IsActive = true },
                new Farm { FarmId = 2, FarmerId = "farmer-1", FarmName = "River Side", Location = "Multan", LandArea = 5, IsActive = true }
            };

            _mockDb.Setup(db => db.QueryAsync<Farm>(It.IsAny<string>(), It.IsAny<object?>()))
                   .ReturnsAsync(expected);

            var result = (await _repository.GetAllFarmsByFarmerId("farmer-1")).ToList();

            Assert.Equal(2, result.Count);
            Assert.Equal("Green Valley", result[0].FarmName);
            _mockDb.Verify(db => db.QueryAsync<Farm>(It.Is<string>(s => s.Contains("FROM Farms")), It.IsAny<object?>()), Times.Once);
        }

        [Fact]
        public async Task GetFarmById_WhenExists_ReturnsFarm()
        {
            var farm = new Farm { FarmId = 7, FarmerId = "farmer-1", FarmName = "North Field", Location = "Sahiwal", LandArea = 12.5m, IsActive = true };

            _mockDb.Setup(db => db.QueryFirstOrDefaultAsync<Farm>(It.IsAny<string>(), It.IsAny<object?>()))
                   .ReturnsAsync(farm);

            var result = await _repository.GetFarmById(7, "farmer-1");

            Assert.NotNull(result);
            Assert.Equal(7, result!.FarmId);
            Assert.Equal("North Field", result.FarmName);
        }

        [Fact]
        public async Task GetFarmById_WhenMissingOrUnauthorized_ReturnsNull()
        {
            _mockDb.Setup(db => db.QueryFirstOrDefaultAsync<Farm>(It.IsAny<string>(), It.IsAny<object?>()))
                   .ReturnsAsync((Farm?)null);

            var result = await _repository.GetFarmById(999, "wrong-farmer");

            Assert.Null(result);
        }

        [Fact]
        public async Task AddFarm_ValidFarm_ReturnsRowsAffected()
        {
            var farm = new Farm
            {
                FarmerId = "farmer-1",
                FarmName = "Sunrise Acres",
                Location = "Faisalabad",
                LandArea = 8,
                AreaUnit = "Acres",
                Description = "Wheat & Maize"
            };

            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("INSERT INTO Farms")), farm))
                   .ReturnsAsync(1);

            int rows = await _repository.AddFarm(farm);

            Assert.Equal(1, rows);
        }

        [Fact]
        public async Task UpdateFarm_ValidFarm_ReturnsRowsAffected()
        {
            var farm = new Farm
            {
                FarmId = 3,
                FarmerId = "farmer-1",
                FarmName = "Updated Farm",
                Location = "Kasur",
                LandArea = 15,
                AreaUnit = "Acres"
            };

            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("UPDATE Farms")), farm))
                   .ReturnsAsync(1);

            int rows = await _repository.UpdateFarm(farm);

            Assert.Equal(1, rows);
        }

        [Fact]
        public async Task DeleteFarm_WhenExists_SoftDeletesAndReturnsOne()
        {
            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("SET IsActive = 0")), It.IsAny<object?>()))
                   .ReturnsAsync(1);

            int rows = await _repository.DeleteFarm(3, "farmer-1");

            Assert.Equal(1, rows);
        }

        [Fact]
        public async Task DeleteFarm_WhenMissing_ReturnsZero()
        {
            _mockDb.Setup(db => db.ExecuteAsync(It.IsAny<string>(), It.IsAny<object?>()))
                   .ReturnsAsync(0);

            int rows = await _repository.DeleteFarm(404, "farmer-1");

            Assert.Equal(0, rows);
        }

        [Fact]
        public async Task GenericRepository_GetByIdAsync_And_DeleteAsync_Work()
        {
            var farm = new Farm { FarmId = 10, FarmName = "BaseRepoFarm" };
            _mockDb.Setup(db => db.QueryFirstOrDefaultAsync<Farm>(It.Is<string>(s => s.Contains("WHERE FarmId = @Id")), It.IsAny<object?>()))
                   .ReturnsAsync(farm);
            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("DELETE FROM Farms WHERE FarmId = @Id")), It.IsAny<object?>()))
                   .ReturnsAsync(1);

            var fetched = await _repository.GetByIdAsync(10);
            int deleted = await _repository.DeleteAsync(10);

            Assert.NotNull(fetched);
            Assert.Equal("BaseRepoFarm", fetched!.FarmName);
            Assert.Equal(1, deleted);
        }
    }
}

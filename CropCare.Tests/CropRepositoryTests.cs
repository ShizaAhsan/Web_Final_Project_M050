using Microsoft.Extensions.Caching.Memory;
using Moq;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Repositories;

namespace CropCare.Tests
{
    public class CropRepositoryTests
    {
        private readonly Mock<IDbExecutor> _mockDb;
        private readonly IMemoryCache _memoryCache;
        private readonly CropRepository _repository;

        public CropRepositoryTests()
        {
            _mockDb = new Mock<IDbExecutor>();
            _memoryCache = new MemoryCache(new MemoryCacheOptions());
            _repository = new CropRepository(_mockDb.Object, _memoryCache);
        }

        [Fact]
        public async Task GetAllCropsByFarmerId_ReturnsCrops()
        {
            var expected = new List<Crop>
            {
                new Crop { CropId = 1, FarmId = 1, CropTypeId = 1, CropName = "Wheat", FarmName = "Green Farm", Status = "Growing" }
            };

            _mockDb.Setup(db => db.QueryAsync<Crop>(It.IsAny<string>(), It.IsAny<object?>()))
                   .ReturnsAsync(expected);

            var crops = (await _repository.GetAllCropsByFarmerId("farmer-1")).ToList();

            Assert.Single(crops);
            Assert.Equal("Wheat", crops[0].CropName);
        }

        [Fact]
        public async Task GetCropById_WhenMissing_ReturnsNull()
        {
            _mockDb.Setup(db => db.QueryFirstOrDefaultAsync<Crop>(It.IsAny<string>(), It.IsAny<object?>()))
                   .ReturnsAsync((Crop?)null);

            var crop = await _repository.GetCropById(999, "farmer-1");

            Assert.Null(crop);
        }

        [Fact]
        public async Task AddCrop_ValidCrop_ReturnsOne()
        {
            var crop = new Crop
            {
                FarmId = 1,
                CropTypeId = 2,
                SowingDate = DateTime.Today,
                ExpectedHarvestDate = DateTime.Today.AddDays(90),
                Status = "Planned"
            };

            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("INSERT INTO Crops")), It.IsAny<object?>()))
                   .ReturnsAsync(1);

            int rows = await _repository.AddCrop(crop, "farmer-1");

            Assert.Equal(1, rows);
        }

        [Fact]
        public async Task UpdateCrop_ValidCrop_ReturnsOne()
        {
            var crop = new Crop
            {
                CropId = 5,
                FarmId = 1,
                CropTypeId = 2,
                SowingDate = DateTime.Today,
                ExpectedHarvestDate = DateTime.Today.AddDays(100),
                Notes = "Updated notes"
            };

            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("UPDATE c")), It.IsAny<object?>()))
                   .ReturnsAsync(1);

            int rows = await _repository.UpdateCrop(crop, "farmer-1");

            Assert.Equal(1, rows);
        }

        [Fact]
        public async Task UpdateCropStatus_ValidCrop_ReturnsOne()
        {
            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("SET c.Status = @Status")), It.IsAny<object?>()))
                   .ReturnsAsync(1);

            int rows = await _repository.UpdateCropStatus(5, "Harvested", "farmer-1");

            Assert.Equal(1, rows);
        }

        [Fact]
        public async Task DeleteCrop_WhenMissing_ReturnsZero()
        {
            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("DELETE c")), It.IsAny<object?>()))
                   .ReturnsAsync(0);

            int rows = await _repository.DeleteCrop(888, "farmer-1");

            Assert.Equal(0, rows);
        }

        [Fact]
        public async Task GetCropTypes_CachesResultOnFirstCall()
        {
            var types = new List<CropType>
            {
                new CropType { CropTypeId = 1, CropName = "Wheat" },
                new CropType { CropTypeId = 2, CropName = "Rice" }
            };

            _mockDb.Setup(db => db.QueryAsync<CropType>(It.IsAny<string>(), null))
                   .ReturnsAsync(types);

            var firstCall = (await _repository.GetCropTypes()).ToList();
            var secondCall = (await _repository.GetCropTypes()).ToList();

            Assert.Equal(2, firstCall.Count);
            Assert.Equal(2, secondCall.Count);
            _mockDb.Verify(db => db.QueryAsync<CropType>(It.IsAny<string>(), null), Times.Once);
        }

        [Fact]
        public async Task AddCropTypeAsync_InvalidatesCacheAndFetchesFreshData()
        {
            var initialTypes = new List<CropType> { new CropType { CropTypeId = 1, CropName = "Wheat" } };
            var updatedTypes = new List<CropType>
            {
                new CropType { CropTypeId = 1, CropName = "Wheat" },
                new CropType { CropTypeId = 2, CropName = "Canola" }
            };

            _mockDb.SetupSequence(db => db.QueryAsync<CropType>(It.IsAny<string>(), null))
                   .ReturnsAsync(initialTypes)
                   .ReturnsAsync(updatedTypes);

            _mockDb.Setup(db => db.ExecuteAsync(It.Is<string>(s => s.Contains("INSERT INTO CropTypes")), It.IsAny<object?>()))
                   .ReturnsAsync(1);

            var before = (await _repository.GetCropTypes()).ToList();
            Assert.Single(before);

            await _repository.AddCropTypeAsync(new CropType { CropName = "Canola" });

            var after = (await _repository.GetCropTypes()).ToList();
            Assert.Equal(2, after.Count);
            _mockDb.Verify(db => db.QueryAsync<CropType>(It.IsAny<string>(), null), Times.Exactly(2));
        }
    }
}

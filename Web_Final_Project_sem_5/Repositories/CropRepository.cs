using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;
using Web_Final_Project_sem_5.Services;

namespace Web_Final_Project_sem_5.Repositories
{
    public class CropRepository : Repository<Crop>, ICropRepository
    {
        private readonly IMemoryCache _memoryCache;

        public CropRepository(IConfiguration configuration, IMemoryCache memoryCache)
            : base(configuration, "Crops")
        {
            _memoryCache = memoryCache;
        }

        [ActivatorUtilitiesConstructor]
        public CropRepository(IDbExecutor dbExecutor, IMemoryCache memoryCache)
            : base(dbExecutor, "Crops")
        {
            _memoryCache = memoryCache;
        }

        public async Task<IEnumerable<Crop>> GetAllCropsByFarmerId(string farmerId)
        {
            string query = @"
                SELECT c.*, ct.CropName, f.FarmName
                FROM Crops c
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE f.FarmerId = @FarmerId AND f.IsActive = 1
                ORDER BY c.CreatedAt DESC";

            return await _db.QueryAsync<Crop>(query, new { FarmerId = farmerId });
        }

        public async Task<Crop?> GetCropById(int cropId, string farmerId)
        {
            string query = @"
                SELECT c.*, ct.CropName, f.FarmName
                FROM Crops c
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE c.CropId = @CropId AND f.FarmerId = @FarmerId AND f.IsActive = 1";

            return await _db.QueryFirstOrDefaultAsync<Crop>(query, new { CropId = cropId, FarmerId = farmerId });
        }

        public async Task<IEnumerable<CropType>> GetCropTypes()
        {
            if (_memoryCache.TryGetValue(CacheKeys.CropTypesList, out IEnumerable<CropType>? cachedTypes) && cachedTypes != null)
            {
                return cachedTypes;
            }

            string query = "SELECT CropTypeId, CropName, Description FROM CropTypes ORDER BY CropName";
            var cropTypes = (await _db.QueryAsync<CropType>(query)).ToList();

            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(30))
                .SetSlidingExpiration(TimeSpan.FromMinutes(10));

            _memoryCache.Set(CacheKeys.CropTypesList, cropTypes, cacheEntryOptions);
            return cropTypes;
        }

        public async Task<int> AddCropTypeAsync(CropType cropType)
        {
            string query = "INSERT INTO CropTypes (CropName, Description) VALUES (@CropName, @Description)";
            int rows = await _db.ExecuteAsync(query, cropType);
            if (rows > 0)
            {
                _memoryCache.Remove(CacheKeys.CropTypesList);
                _memoryCache.Remove(CacheKeys.AdminDashboardStats);
            }
            return rows;
        }

        public async Task<int> DeleteCropTypeAsync(int cropTypeId)
        {
            string query = "DELETE FROM CropTypes WHERE CropTypeId = @CropTypeId";
            int rows = await _db.ExecuteAsync(query, new { CropTypeId = cropTypeId });
            if (rows > 0)
            {
                _memoryCache.Remove(CacheKeys.CropTypesList);
                _memoryCache.Remove(CacheKeys.AdminDashboardStats);
            }
            return rows;
        }

        public async Task<int> AddCrop(Crop crop, string farmerId)
        {
            string query = @"
                INSERT INTO Crops (FarmId, CropTypeId, SowingDate, ExpectedHarvestDate, Status, Notes, CreatedAt)
                SELECT @FarmId, @CropTypeId, @SowingDate, @ExpectedHarvestDate, @Status, @Notes, GETDATE()
                FROM Farms WHERE FarmId = @FarmId AND FarmerId = @FarmerId AND IsActive = 1";

            return await _db.ExecuteAsync(query, new
            {
                crop.FarmId,
                crop.CropTypeId,
                crop.SowingDate,
                crop.ExpectedHarvestDate,
                crop.Status,
                crop.Notes,
                FarmerId = farmerId
            });
        }

        public async Task<int> UpdateCrop(Crop crop, string farmerId)
        {
            string query = @"
                UPDATE c
                SET c.FarmId = @FarmId,
                    c.CropTypeId = @CropTypeId,
                    c.SowingDate = @SowingDate,
                    c.ExpectedHarvestDate = @ExpectedHarvestDate,
                    c.Notes = @Notes
                FROM Crops c
                INNER JOIN Farms oldFarm ON c.FarmId = oldFarm.FarmId
                WHERE c.CropId = @CropId
                AND oldFarm.FarmerId = @FarmerId
                AND oldFarm.IsActive = 1
                AND EXISTS (
                    SELECT 1 FROM Farms newFarm 
                    WHERE newFarm.FarmId = @FarmId AND newFarm.FarmerId = @FarmerId AND newFarm.IsActive = 1
                )";

            return await _db.ExecuteAsync(query, new
            {
                crop.CropId,
                crop.FarmId,
                crop.CropTypeId,
                crop.SowingDate,
                crop.ExpectedHarvestDate,
                crop.Notes,
                FarmerId = farmerId
            });
        }

        public async Task<int> UpdateCropStatus(int cropId, string status, string farmerId)
        {
            string query = @"
                UPDATE c
                SET c.Status = @Status,
                    c.ActualHarvestDate = CASE WHEN @Status = 'Harvested' THEN CAST(GETDATE() AS DATE) ELSE c.ActualHarvestDate END
                FROM Crops c
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE c.CropId = @CropId AND f.FarmerId = @FarmerId AND f.IsActive = 1";

            return await _db.ExecuteAsync(query, new { CropId = cropId, Status = status, FarmerId = farmerId });
        }

        public async Task<int> DeleteCrop(int cropId, string farmerId)
        {
            string query = @"
                DELETE c
                FROM Crops c
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE c.CropId = @CropId AND f.FarmerId = @FarmerId AND f.IsActive = 1";

            return await _db.ExecuteAsync(query, new { CropId = cropId, FarmerId = farmerId });
        }

        public async Task<IEnumerable<Crop>> GetFarmHistory(int farmId, string farmerId)
        {
            string query = @"
                SELECT c.*, ct.CropName, f.FarmName
                FROM Crops c
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE c.FarmId = @FarmId AND f.FarmerId = @FarmerId AND f.IsActive = 1
                ORDER BY c.SowingDate DESC";

            return await _db.QueryAsync<Crop>(query, new { FarmId = farmId, FarmerId = farmerId });
        }

        public async Task<IEnumerable<Crop>> GetAllCropsWithDetailsAsync()
        {
            string query = @"
                SELECT c.*, ct.CropName, f.FarmName
                FROM Crops c
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                ORDER BY c.CreatedAt DESC";

            return await _db.QueryAsync<Crop>(query);
        }

        public async Task<int> GetActiveCropsCountAsync(string farmerId)
        {
            string query = @"
                SELECT COUNT(1)
                FROM Crops c
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE f.FarmerId = @FarmerId AND f.IsActive = 1 AND c.Status IN ('Planned', 'Growing')";

            return await _db.ExecuteScalarAsync<int>(query, new { FarmerId = farmerId });
        }

        public async Task<IEnumerable<Crop>> GetUpcomingHarvestCropsAsync(string farmerId, int days = 30)
        {
            string query = @"
                SELECT c.*, ct.CropName, f.FarmName
                FROM Crops c
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE f.FarmerId = @FarmerId 
                AND f.IsActive = 1 
                AND c.Status = 'Growing'
                AND c.ExpectedHarvestDate BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(day, @Days, CAST(GETDATE() AS DATE))
                ORDER BY c.ExpectedHarvestDate ASC";

            return await _db.QueryAsync<Crop>(query, new { FarmerId = farmerId, Days = days });
        }
    }
}

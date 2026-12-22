using Microsoft.Extensions.DependencyInjection;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Repositories
{
    public class FarmRepository : Repository<Farm>, IFarmRepository
    {
        public FarmRepository(IConfiguration configuration) : base(configuration, "Farms")
        {
        }

        [ActivatorUtilitiesConstructor]
        public FarmRepository(IDbExecutor dbExecutor) : base(dbExecutor, "Farms")
        {
        }

        public async Task<IEnumerable<Farm>> GetAllFarmsByFarmerId(string farmerId)
        {
            string query = @"
                SELECT *
                FROM Farms
                WHERE FarmerId = @FarmerId AND IsActive = 1
                ORDER BY CreatedAt DESC";

            return await _db.QueryAsync<Farm>(query, new { FarmerId = farmerId });
        }

        public async Task<Farm?> GetFarmById(int farmId, string farmerId)
        {
            string query = @"
                SELECT *
                FROM Farms
                WHERE FarmId = @FarmId
                AND FarmerId = @FarmerId
                AND IsActive = 1";

            return await _db.QueryFirstOrDefaultAsync<Farm>(query, new { FarmId = farmId, FarmerId = farmerId });
        }

        public async Task<int> AddFarm(Farm farm)
        {
            string query = @"
                INSERT INTO Farms
                (FarmerId, FarmName, Location, LandArea, AreaUnit, Description, CreatedAt, IsActive)
                VALUES
                (@FarmerId, @FarmName, @Location, @LandArea, @AreaUnit, @Description, GETDATE(), 1)";

            return await _db.ExecuteAsync(query, farm);
        }

        public async Task<int> UpdateFarm(Farm farm)
        {
            string query = @"
                UPDATE Farms
                SET FarmName = @FarmName,
                    Location = @Location,
                    LandArea = @LandArea,
                    AreaUnit = @AreaUnit,
                    Description = @Description
                WHERE FarmId = @FarmId
                AND FarmerId = @FarmerId
                AND IsActive = 1";

            return await _db.ExecuteAsync(query, farm);
        }

        public async Task<int> DeleteFarm(int farmId, string farmerId)
        {
            string query = @"
                UPDATE Farms
                SET IsActive = 0
                WHERE FarmId = @FarmId
                AND FarmerId = @FarmerId";

            return await _db.ExecuteAsync(query, new { FarmId = farmId, FarmerId = farmerId });
        }

        public async Task<IEnumerable<Farm>> GetAllFarmsWithFarmerAsync()
        {
            string query = @"
                SELECT f.*, u.FullName AS Description
                FROM Farms f
                LEFT JOIN AspNetUsers u ON f.FarmerId = u.Id
                ORDER BY f.CreatedAt DESC";

            return await _db.QueryAsync<Farm>(query);
        }
    }
}

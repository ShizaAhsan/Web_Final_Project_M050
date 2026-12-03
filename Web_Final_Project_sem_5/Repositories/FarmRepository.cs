using Dapper;
using Microsoft.Data.SqlClient;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Repositories
{
    public class FarmRepository : Repository<Farm>, IFarmRepository
    {
        public FarmRepository(IConfiguration configuration) : base(configuration, "Farms")
        {
        }

        public async Task<IEnumerable<Farm>> GetAllFarmsByFarmerId(string farmerId)
        {
            using var connection = CreateConnection();
            string query = @"
                SELECT *
                FROM Farms
                WHERE FarmerId = @FarmerId AND IsActive = 1
                ORDER BY CreatedAt DESC";

            return await connection.QueryAsync<Farm>(query, new { FarmerId = farmerId });
        }

        public async Task<Farm?> GetFarmById(int farmId, string farmerId)
        {
            using var connection = CreateConnection();
            string query = @"
                SELECT *
                FROM Farms
                WHERE FarmId = @FarmId
                AND FarmerId = @FarmerId
                AND IsActive = 1";

            return await connection.QueryFirstOrDefaultAsync<Farm>(query, new { FarmId = farmId, FarmerId = farmerId });
        }

        public async Task<int> AddFarm(Farm farm)
        {
            using var connection = CreateConnection();
            string query = @"
                INSERT INTO Farms
                (FarmerId, FarmName, Location, LandArea, AreaUnit, Description, CreatedAt, IsActive)
                VALUES
                (@FarmerId, @FarmName, @Location, @LandArea, @AreaUnit, @Description, GETDATE(), 1)";

            return await connection.ExecuteAsync(query, farm);
        }

        public async Task<int> UpdateFarm(Farm farm)
        {
            using var connection = CreateConnection();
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

            return await connection.ExecuteAsync(query, farm);
        }

        public async Task<int> DeleteFarm(int farmId, string farmerId)
        {
            using var connection = CreateConnection();
            string query = @"
                UPDATE Farms
                SET IsActive = 0
                WHERE FarmId = @FarmId
                AND FarmerId = @FarmerId";

            return await connection.ExecuteAsync(query, new { FarmId = farmId, FarmerId = farmerId });
        }

        public async Task<IEnumerable<Farm>> GetAllFarmsWithFarmerAsync()
        {
            using var connection = CreateConnection();
            string query = @"
                SELECT f.*, u.FullName AS Description
                FROM Farms f
                LEFT JOIN AspNetUsers u ON f.FarmerId = u.Id
                ORDER BY f.CreatedAt DESC";

            return await connection.QueryAsync<Farm>(query);
        }
    }
}

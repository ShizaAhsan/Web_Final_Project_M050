using Microsoft.Extensions.DependencyInjection;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Repositories
{
    public class HarvestRepository : Repository<Harvest>, IHarvestRepository
    {
        public HarvestRepository(IConfiguration configuration) : base(configuration, "Harvests")
        {
        }

        [ActivatorUtilitiesConstructor]
        public HarvestRepository(IDbExecutor dbExecutor) : base(dbExecutor, "Harvests")
        {
        }

        public async Task<IEnumerable<Harvest>> GetAllByFarmerIdAsync(string farmerId)
        {
            string query = @"
                SELECT h.*, ct.CropName, f.FarmName
                FROM Harvests h
                INNER JOIN Crops c ON h.CropId = c.CropId
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE h.FarmerId = @FarmerId
                ORDER BY h.HarvestDate DESC";

            return await _db.QueryAsync<Harvest>(query, new { FarmerId = farmerId });
        }

        public async Task<Harvest?> GetByIdAndFarmerAsync(int harvestId, string farmerId)
        {
            string query = @"
                SELECT h.*, ct.CropName, f.FarmName
                FROM Harvests h
                INNER JOIN Crops c ON h.CropId = c.CropId
                INNER JOIN CropTypes ct ON c.CropTypeId = ct.CropTypeId
                INNER JOIN Farms f ON c.FarmId = f.FarmId
                WHERE h.HarvestId = @HarvestId AND h.FarmerId = @FarmerId";

            return await _db.QueryFirstOrDefaultAsync<Harvest>(query, new { HarvestId = harvestId, FarmerId = farmerId });
        }

        public async Task<int> AddHarvestAsync(Harvest harvest)
        {
            string query = @"
                INSERT INTO Harvests (CropId, FarmerId, HarvestDate, Quantity, Unit, QualityGrade, Notes, CreatedAt)
                VALUES (@CropId, @FarmerId, @HarvestDate, @Quantity, @Unit, @QualityGrade, @Notes, GETDATE());

                UPDATE Crops
                SET Status = 'Harvested', ActualHarvestDate = @HarvestDate
                WHERE CropId = @CropId;";

            return await _db.ExecuteAsync(query, harvest);
        }

        public async Task<int> DeleteHarvestAsync(int harvestId, string farmerId)
        {
            string query = "DELETE FROM Harvests WHERE HarvestId = @HarvestId AND FarmerId = @FarmerId";
            return await _db.ExecuteAsync(query, new { HarvestId = harvestId, FarmerId = farmerId });
        }

        public async Task<int> GetHarvestsCountAsync(string farmerId)
        {
            string query = "SELECT COUNT(1) FROM Harvests WHERE FarmerId = @FarmerId";
            return await _db.ExecuteScalarAsync<int>(query, new { FarmerId = farmerId });
        }

        public async Task<int> GetTotalHarvestsCountAsync()
        {
            string query = "SELECT COUNT(1) FROM Harvests";
            return await _db.ExecuteScalarAsync<int>(query);
        }
    }
}

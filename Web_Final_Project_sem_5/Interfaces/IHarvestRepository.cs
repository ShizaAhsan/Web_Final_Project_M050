using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Interfaces
{
    public interface IHarvestRepository : IRepository<Harvest>
    {
        Task<IEnumerable<Harvest>> GetAllByFarmerIdAsync(string farmerId);
        Task<Harvest?> GetByIdAndFarmerAsync(int harvestId, string farmerId);
        Task<int> AddHarvestAsync(Harvest harvest);
        Task<int> DeleteHarvestAsync(int harvestId, string farmerId);
        Task<int> GetHarvestsCountAsync(string farmerId);
        Task<int> GetTotalHarvestsCountAsync();
    }
}

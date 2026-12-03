using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Interfaces
{
    public interface IFarmRepository : IRepository<Farm>
    {
        Task<IEnumerable<Farm>> GetAllFarmsByFarmerId(string farmerId);
        Task<Farm?> GetFarmById(int farmId, string farmerId);
        Task<int> AddFarm(Farm farm);
        Task<int> UpdateFarm(Farm farm);
        Task<int> DeleteFarm(int farmId, string farmerId);
        Task<IEnumerable<Farm>> GetAllFarmsWithFarmerAsync();
    }
}

using Microsoft.Extensions.Caching.Memory;

namespace Web_Final_Project_sem_5.Services
{
    public static class CacheKeys
    {
        public const string CropTypesList = "CropTypes_List";
        public const string AdminDashboardStats = "Admin_Dashboard_Stats";
        public static string FarmerStats(string farmerId) => $"Farmer_Stats_{farmerId}";
    }

    public interface ICacheService
    {
        bool TryGetValue<T>(string key, out T? value);
        void Set<T>(string key, T value, TimeSpan absoluteExpiration, TimeSpan? slidingExpiration = null);
        void Remove(string key);
    }

    public class MemoryCacheService : ICacheService
    {
        private readonly IMemoryCache _memoryCache;

        public MemoryCacheService(IMemoryCache memoryCache)
        {
            _memoryCache = memoryCache;
        }

        public bool TryGetValue<T>(string key, out T? value)
        {
            return _memoryCache.TryGetValue(key, out value);
        }

        public void Set<T>(string key, T value, TimeSpan absoluteExpiration, TimeSpan? slidingExpiration = null)
        {
            var options = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(absoluteExpiration);

            if (slidingExpiration.HasValue)
            {
                options.SetSlidingExpiration(slidingExpiration.Value);
            }

            _memoryCache.Set(key, value, options);
        }

        public void Remove(string key)
        {
            _memoryCache.Remove(key);
        }
    }
}

using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Interfaces
{
    public interface INotificationRepository : IRepository<Notification>
    {
        Task<IEnumerable<Notification>> GetUserNotificationsAsync(string? userId, string? role);
        Task<int> MarkAsReadAsync(int notificationId);
        Task<int> GetUnreadCountAsync(string? userId, string? role);
    }
}

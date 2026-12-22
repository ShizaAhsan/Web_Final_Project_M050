using Microsoft.Extensions.DependencyInjection;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Repositories
{
    public class NotificationRepository : Repository<Notification>, INotificationRepository
    {
        public NotificationRepository(IConfiguration configuration) : base(configuration, "Notifications")
        {
        }

        [ActivatorUtilitiesConstructor]
        public NotificationRepository(IDbExecutor dbExecutor) : base(dbExecutor, "Notifications")
        {
        }

        public async Task<IEnumerable<Notification>> GetUserNotificationsAsync(string? userId, string? role)
        {
            string query = @"
                SELECT TOP 30 *
                FROM Notifications
                WHERE (UserId = @UserId OR (UserId IS NULL AND (Role IS NULL OR Role = @Role)))
                ORDER BY CreatedAt DESC";

            return await _db.QueryAsync<Notification>(query, new { UserId = userId, Role = role });
        }

        public async Task<int> MarkAsReadAsync(int notificationId)
        {
            string query = "UPDATE Notifications SET IsRead = 1 WHERE NotificationId = @NotificationId";
            return await _db.ExecuteAsync(query, new { NotificationId = notificationId });
        }

        public async Task<int> GetUnreadCountAsync(string? userId, string? role)
        {
            string query = @"
                SELECT COUNT(1)
                FROM Notifications
                WHERE IsRead = 0
                AND (UserId = @UserId OR (UserId IS NULL AND (Role IS NULL OR Role = @Role)))";

            return await _db.ExecuteScalarAsync<int>(query, new { UserId = userId, Role = role });
        }
    }
}

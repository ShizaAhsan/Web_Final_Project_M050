using Microsoft.AspNetCore.SignalR;
using Web_Final_Project_sem_5.Hubs;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Services
{
    public interface INotificationService
    {
        Task SendNotificationToUserAsync(string userId, string title, string message);
        Task SendNotificationToRoleAsync(string role, string title, string message);
        Task SendBroadcastNotificationAsync(string title, string message);
    }

    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepo;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationService(INotificationRepository notificationRepo, IHubContext<NotificationHub> hubContext)
        {
            _notificationRepo = notificationRepo;
            _hubContext = hubContext;
        }

        public async Task SendNotificationToUserAsync(string userId, string title, string message)
        {
            var notification = new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _notificationRepo.AddAsync(notification);
            await _hubContext.Clients.User(userId).SendAsync("ReceiveNotification", title, message);
        }

        public async Task SendNotificationToRoleAsync(string role, string title, string message)
        {
            var notification = new Notification
            {
                Role = role,
                Title = title,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _notificationRepo.AddAsync(notification);
            await _hubContext.Clients.Group(role).SendAsync("ReceiveNotification", title, message);
        }

        public async Task SendBroadcastNotificationAsync(string title, string message)
        {
            var notification = new Notification
            {
                Title = title,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _notificationRepo.AddAsync(notification);
            await _hubContext.Clients.All.SendAsync("ReceiveNotification", title, message);
        }
    }
}

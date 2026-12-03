using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web_Final_Project_sem_5.Interfaces;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.ViewComponents
{
    public class NotificationMenuViewModel
    {
        public IEnumerable<Notification> Notifications { get; set; } = Enumerable.Empty<Notification>();
        public int UnreadCount { get; set; }
    }

    public class NotificationsViewComponent : ViewComponent
    {
        private readonly INotificationRepository _notificationRepo;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsViewComponent(INotificationRepository notificationRepo, UserManager<ApplicationUser> userManager)
        {
            _notificationRepo = notificationRepo;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = HttpContext.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return View(new NotificationMenuViewModel());
            }

            var userId = _userManager.GetUserId(user);
            var role = user.IsInRole("Admin") ? "Admin" : "Farmer";

            var list = await _notificationRepo.GetUserNotificationsAsync(userId, role);
            var unreadCount = await _notificationRepo.GetUnreadCountAsync(userId, role);

            var model = new NotificationMenuViewModel
            {
                Notifications = list,
                UnreadCount = unreadCount
            };

            return View(model);
        }
    }
}

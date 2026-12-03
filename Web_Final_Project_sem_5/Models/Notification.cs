namespace Web_Final_Project_sem_5.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }
        public string? UserId { get; set; }
        public string? Role { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

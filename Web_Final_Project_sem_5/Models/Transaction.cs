namespace Web_Final_Project_sem_5.Models
{
    public class Transaction
    {
        public int TransactionId { get; set; }
        public string FarmerId { get; set; } = string.Empty;
        public int? FarmId { get; set; }
        public int? CropId { get; set; }
        public string Type { get; set; } = "Expense"; // "Income" or "Expense"
        public string Category { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.Today;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Joined Display Properties
        public string? FarmName { get; set; }
        public string? CropName { get; set; }
    }
}

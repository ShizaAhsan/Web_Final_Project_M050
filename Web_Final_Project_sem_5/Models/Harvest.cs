namespace Web_Final_Project_sem_5.Models
{
    public class Harvest
    {
        public int HarvestId { get; set; }
        public int CropId { get; set; }
        public string FarmerId { get; set; } = string.Empty;
        public DateTime HarvestDate { get; set; }
        public decimal Quantity { get; set; }
        public string Unit { get; set; } = "Kg";
        public string QualityGrade { get; set; } = "Standard";
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Joined Display Properties
        public string? CropName { get; set; }
        public string? FarmName { get; set; }
    }
}

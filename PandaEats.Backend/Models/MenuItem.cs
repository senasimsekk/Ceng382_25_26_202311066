namespace PandaEats.Backend.Models
{
    public class MenuItem
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string MenuType { get; set; } = string.Empty;

      
        public string ImagePath { get; set; } = string.Empty;

        
        public string ImageUrl { get; set; } = string.Empty;

        
        public string Category { get; set; } = string.Empty;

        public bool IsAvailable { get; set; } = true;

        public int CatererId { get; set; }

        public Caterer? Caterer { get; set; }

        public List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        public List<Rating> Ratings { get; set; } = new List<Rating>();

        public List<CustomizationOption> CustomizationOptions { get; set; } = new List<CustomizationOption>();
    }
}
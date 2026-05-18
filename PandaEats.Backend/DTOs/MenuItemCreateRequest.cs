namespace PandaEats.Backend.DTOs
{
    public class MenuItemCreateRequest
    {
        public string Title { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string Description { get; set; } = string.Empty;

        public string ImagePath { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string MenuType { get; set; } = string.Empty;

        public bool IsAvailable { get; set; } = true;

        public int CatererId { get; set; }

        public List<CustomizationOptionCreateRequest> CustomizationOptions { get; set; } = new List<CustomizationOptionCreateRequest>();
    }

    public class CustomizationOptionCreateRequest
    {
        public string Name { get; set; } = string.Empty;

        public string OptionType { get; set; } = string.Empty;

        public decimal ExtraPrice { get; set; }
    }
}
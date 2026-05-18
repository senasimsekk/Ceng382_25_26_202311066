namespace PandaEats.Backend.Models
{
    public class CustomizationOption
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // Example: Removable, Addition, Sauce, Side
        public string OptionType { get; set; } = string.Empty;

        public decimal ExtraPrice { get; set; } = 0;

        public int MenuItemId { get; set; }

        public MenuItem? MenuItem { get; set; }
    }
}
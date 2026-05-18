namespace PandaEats.Backend.DTOs
{
    public class CustomizationOptionRequest
    {
        public string Name { get; set; } = string.Empty;

        public string OptionType { get; set; } = string.Empty;

        public decimal ExtraPrice { get; set; }
    }
}
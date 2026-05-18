namespace PandaEats.Backend.DTOs
{
    public class OrderItemRequest
    {
        public int MenuItemId { get; set; }

        public int Quantity { get; set; }

        public string SelectedOptionsText { get; set; } = string.Empty;
    }
}
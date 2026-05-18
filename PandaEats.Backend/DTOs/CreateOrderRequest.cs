namespace PandaEats.Backend.DTOs
{
    public class CreateOrderRequest
    {
        public int UserId { get; set; }

        public int CatererId { get; set; }

        public List<OrderItemRequest> Items { get; set; } = new List<OrderItemRequest>();
    }
}
namespace PandaEats.Backend.Models
{
    public class Order
    {
        public int Id { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public decimal TotalPrice { get; set; }

        // Pending, Preparing, Completed, Cancelled
        public string Status { get; set; } = "Pending";

        public bool PaymentSimulated { get; set; } = false;

        public string ReceiptPath { get; set; } = string.Empty;

        public string AgreementPath { get; set; } = string.Empty;

        public int UserId { get; set; }

        public User? User { get; set; }

        public int CatererId { get; set; }

        public Caterer? Caterer { get; set; }

        public List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        public Rating? Rating { get; set; }
    }
}
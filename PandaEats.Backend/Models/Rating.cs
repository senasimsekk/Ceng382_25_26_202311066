namespace PandaEats.Backend.Models
{
    public class Rating
    {
        public int Id { get; set; }

        public int MenuItemRating { get; set; }

        public int CatererRating { get; set; }

        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int UserId { get; set; }

        public User? User { get; set; }

        public int MenuItemId { get; set; }

        public MenuItem? MenuItem { get; set; }

        public int OrderId { get; set; }

        public Order? Order { get; set; }
    }
}
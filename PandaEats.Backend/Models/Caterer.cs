namespace PandaEats.Backend.Models
{
    public class Caterer
    {
        public int Id { get; set; }

        public string RestaurantName { get; set; } = string.Empty;

        public string BusinessPhone { get; set; } = string.Empty;

        public string RestaurantAddress { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public bool IsApproved { get; set; } = false;

        public bool IsBlocked { get; set; } = false;

        public int UserId { get; set; }

        public User? User { get; set; }

        public List<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

        public List<Order> Orders { get; set; } = new List<Order>();
    }
}
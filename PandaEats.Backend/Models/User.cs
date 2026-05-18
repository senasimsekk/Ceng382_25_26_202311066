namespace PandaEats.Backend.Models
{
    public class User
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int RoleId { get; set; }

        public Role? Role { get; set; }

        public Caterer? Caterer { get; set; }

        public List<Order> Orders { get; set; } = new List<Order>();

        public List<Rating> Ratings { get; set; } = new List<Rating>();
    }
}
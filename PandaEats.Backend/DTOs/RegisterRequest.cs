namespace PandaEats.Backend.DTOs
{
    public class RegisterRequest
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        // "User" or "Caterer"
        public string RoleName { get; set; } = "User";

        // Caterer fields
        public string? RestaurantName { get; set; }

        public string? BusinessPhone { get; set; }

        public string? RestaurantAddress { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }
    }
}
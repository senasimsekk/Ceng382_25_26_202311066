namespace PandaEats.Backend.DTOs
{
    public class AuthResponse
    {
        public int UserId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string RoleName { get; set; } = string.Empty;

        public int? CatererId { get; set; }
    }
}
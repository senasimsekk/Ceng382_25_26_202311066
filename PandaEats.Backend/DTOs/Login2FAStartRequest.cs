namespace PandaEats.Backend.DTOs
{
    public class Login2FAStartRequest
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}
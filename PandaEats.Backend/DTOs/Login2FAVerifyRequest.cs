namespace PandaEats.Backend.DTOs
{
    public class Login2FAVerifyRequest
    {
        public int UserId { get; set; }

        public string Code { get; set; } = string.Empty;
    }
}
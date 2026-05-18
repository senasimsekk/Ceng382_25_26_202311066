namespace PandaEats.Backend.Models
{
    public class SystemLog
    {
        public int Id { get; set; }

        public string LogType { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public string UserEmail { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
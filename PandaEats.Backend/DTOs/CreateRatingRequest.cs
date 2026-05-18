namespace PandaEats.Backend.DTOs
{
    public class CreateRatingRequest
    {
        public int UserId { get; set; }

        public int OrderId { get; set; }

        public int MenuItemId { get; set; }

        public int MenuItemRating { get; set; }

        public int CatererRating { get; set; }

        public string Comment { get; set; } = string.Empty;
    }
}
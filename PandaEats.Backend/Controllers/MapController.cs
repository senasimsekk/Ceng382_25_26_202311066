using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MapController : ControllerBase
    {
        private readonly AppDbContext db;

        public MapController(AppDbContext db)
        {
            this.db = db;
        }

        [HttpGet("caterers")]
        public async Task<IActionResult> GetCaterersForMap()
        {
            var caterers = await db.Caterers
                .Include(c => c.User)
                .Where(c => c.IsApproved && !c.IsBlocked)
                .Select(c => new
                {
                    c.Id,
                    c.RestaurantName,
                    c.RestaurantAddress,
                    c.BusinessPhone,
                    c.Latitude,
                    c.Longitude,
                    OwnerName = c.User != null ? c.User.FirstName + " " + c.User.LastName : "",
                    OwnerEmail = c.User != null ? c.User.Email : ""
                })
                .ToListAsync();

            return Ok(caterers);
        }
    }
}
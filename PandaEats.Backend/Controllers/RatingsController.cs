using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;
using PandaEats.Backend.DTOs;
using PandaEats.Backend.Models;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RatingsController : ControllerBase
    {
        private readonly AppDbContext db;

        public RatingsController(AppDbContext db)
        {
            this.db = db;
        }

        [HttpPost]
        public async Task<IActionResult> CreateRating(CreateRatingRequest request)
        {
            if (request.MenuItemRating < 1 || request.MenuItemRating > 5)
            {
                return BadRequest("Menu item rating must be between 1 and 5.");
            }

            if (request.CatererRating < 1 || request.CatererRating > 5)
            {
                return BadRequest("Caterer rating must be between 1 and 5.");
            }

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId);

            if (user == null)
            {
                return BadRequest("User not found.");
            }

            var order = await db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == request.OrderId);

            if (order == null)
            {
                return BadRequest("Order not found.");
            }

            if (order.UserId != request.UserId)
            {
                return BadRequest("This order does not belong to this user.");
            }

            if (order.Status != "Completed")
            {
                return BadRequest("Only completed orders can be rated.");
            }

            var menuItem = await db.MenuItems
                .Include(m => m.Caterer)
                .FirstOrDefaultAsync(m => m.Id == request.MenuItemId);

            if (menuItem == null)
            {
                return BadRequest("Menu item not found.");
            }

            var orderContainsItem = order.OrderItems
                .Any(oi => oi.MenuItemId == request.MenuItemId);

            if (!orderContainsItem)
            {
                return BadRequest("This menu item is not in the selected order.");
            }

            var existingRating = await db.Ratings
                .FirstOrDefaultAsync(r =>
                    r.OrderId == request.OrderId &&
                    r.MenuItemId == request.MenuItemId);

            if (existingRating != null)
            {
                return BadRequest("This item has already been rated for this order.");
            }

            var rating = new Rating
            {
                UserId = request.UserId,
                OrderId = request.OrderId,
                MenuItemId = request.MenuItemId,
                MenuItemRating = request.MenuItemRating,
                CatererRating = request.CatererRating,
                Comment = request.Comment,
                CreatedAt = DateTime.Now
            };

            db.Ratings.Add(rating);

            var log = new SystemLog
            {
                LogType = "RATING_CREATED",
                Level = "Success",
                Message = "New rating created for menu item id: " + request.MenuItemId,
                UserEmail = user.Email
            };

            db.SystemLogs.Add(log);

            await db.SaveChangesAsync();

            return Ok(new
            {
                Message = "Rating created successfully.",
                RatingId = rating.Id
            });
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetRatingsByUser(int userId)
        {
            var ratings = await db.Ratings
                .Include(r => r.MenuItem)
                .Include(r => r.Order)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.Id,
                    r.UserId,
                    r.OrderId,
                    r.MenuItemId,
                    MenuItemTitle = r.MenuItem != null ? r.MenuItem.Title : "",
                    r.MenuItemRating,
                    r.CatererRating,
                    r.Comment,
                    r.CreatedAt,
                    OrderStatus = r.Order != null ? r.Order.Status : ""
                })
                .ToListAsync();

            return Ok(ratings);
        }

        [HttpGet("menu-item/{menuItemId}")]
        public async Task<IActionResult> GetRatingsByMenuItem(int menuItemId)
        {
            var ratings = await db.Ratings
                .Include(r => r.User)
                .Where(r => r.MenuItemId == menuItemId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.Id,
                    r.MenuItemId,
                    UserName = r.User != null ? r.User.FirstName + " " + r.User.LastName : "",
                    r.MenuItemRating,
                    r.CatererRating,
                    r.Comment,
                    r.CreatedAt
                })
                .ToListAsync();

            return Ok(ratings);
        }

        [HttpGet("caterer/{catererId}")]
        public async Task<IActionResult> GetRatingsByCaterer(int catererId)
        {
            var ratings = await db.Ratings
                .Include(r => r.User)
                .Include(r => r.MenuItem)
                .ThenInclude(m => m!.Caterer)
                .Where(r => r.MenuItem != null && r.MenuItem.CatererId == catererId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.Id,
                    r.UserId,
                    UserName = r.User != null ? r.User.FirstName + " " + r.User.LastName : "",
                    r.MenuItemId,
                    MenuItemTitle = r.MenuItem != null ? r.MenuItem.Title : "",
                    r.MenuItemRating,
                    r.CatererRating,
                    r.Comment,
                    r.CreatedAt
                })
                .ToListAsync();

            return Ok(ratings);
        }
    }
}
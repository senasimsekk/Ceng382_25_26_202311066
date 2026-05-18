using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;
using PandaEats.Backend.DTOs;
using PandaEats.Backend.Models;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext db;

        public UsersController(AppDbContext db)
        {
            this.db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await db.Users
                .Include(u => u.Role)
                .Include(u => u.Caterer)
                .OrderBy(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    FullName = u.FirstName + " " + u.LastName,
                    u.Email,
                    u.City,
                    u.Address,
                    u.IsActive,
                    RoleName = u.Role != null ? u.Role.Name : "",
                    CatererId = u.Caterer != null ? u.Caterer.Id : (int?)null,
                    RestaurantName = u.Caterer != null ? u.Caterer.RestaurantName : "",
                    IsApproved = u.Caterer != null ? u.Caterer.IsApproved : (bool?)null,
                    IsBlocked = u.Caterer != null ? u.Caterer.IsBlocked : (bool?)null
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpPut("{id}/active")]
        public async Task<IActionResult> UpdateUserActive(int id, UpdateUserActiveRequest request)
        {
            var user = await db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            user.IsActive = request.IsActive;

            var log = new SystemLog
            {
                LogType = "USER_ACTIVE_UPDATED",
                Level = "Success",
                Message = "User active status updated. User id: " + user.Id + ", active: " + request.IsActive,
                UserEmail = user.Email
            };

            db.SystemLogs.Add(log);

            await db.SaveChangesAsync();

            return Ok("User active status updated successfully.");
        }

        [HttpPut("caterer/{catererId}/approve")]
        public async Task<IActionResult> UpdateCatererApprove(int catererId, UpdateCatererStatusRequest request)
        {
            var caterer = await db.Caterers
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == catererId);

            if (caterer == null)
            {
                return NotFound("Caterer not found.");
            }

            caterer.IsApproved = request.Value;

            var log = new SystemLog
            {
                LogType = "CATERER_APPROVAL_UPDATED",
                Level = "Success",
                Message = "Caterer approval updated. Caterer id: " + catererId + ", approved: " + request.Value,
                UserEmail = caterer.User != null ? caterer.User.Email : ""
            };

            db.SystemLogs.Add(log);

            await db.SaveChangesAsync();

            return Ok("Caterer approval updated successfully.");
        }

        [HttpPut("caterer/{catererId}/block")]
        public async Task<IActionResult> UpdateCatererBlock(int catererId, UpdateCatererStatusRequest request)
        {
            var caterer = await db.Caterers
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == catererId);

            if (caterer == null)
            {
                return NotFound("Caterer not found.");
            }

            caterer.IsBlocked = request.Value;

            var log = new SystemLog
            {
                LogType = "CATERER_BLOCK_UPDATED",
                Level = "Success",
                Message = "Caterer block updated. Caterer id: " + catererId + ", blocked: " + request.Value,
                UserEmail = caterer.User != null ? caterer.User.Email : ""
            };

            db.SystemLogs.Add(log);

            await db.SaveChangesAsync();

            return Ok("Caterer block updated successfully.");
        }
        // PUT: api/Users/5/email
[HttpPut("{id}/email")]
public async Task<IActionResult> UpdateUserEmail(int id, [FromBody] UpdateUserEmailRequest request)
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);

    if (user == null)
    {
        return NotFound("User not found.");
    }

    if (string.IsNullOrWhiteSpace(request.Email))
    {
        return BadRequest("Email cannot be empty.");
    }

    user.Email = request.Email;

    db.SystemLogs.Add(new SystemLog
    {
        LogType = "USER_EMAIL_UPDATED",
        Level = "Success",
        Message = "User email was updated for user id: " + user.Id,
        UserEmail = request.Email
    });

    await db.SaveChangesAsync();

    return Ok("User email updated successfully.");
}

    }
    public class UpdateUserEmailRequest
{
    public string Email { get; set; } = "";
}
}
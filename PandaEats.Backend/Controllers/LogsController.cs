using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LogsController : ControllerBase
    {
        private readonly AppDbContext db;

        public LogsController(AppDbContext db)
        {
            this.db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllLogs()
        {
            var logs = await db.SystemLogs
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new
                {
                    l.Id,
                    l.LogType,
                    l.Level,
                    l.Message,
                    l.UserEmail,
                    l.CreatedAt
                })
                .ToListAsync();

            return Ok(logs);
        }

        [HttpGet("type/{logType}")]
        public async Task<IActionResult> GetLogsByType(string logType)
        {
            var logs = await db.SystemLogs
                .Where(l => l.LogType == logType)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new
                {
                    l.Id,
                    l.LogType,
                    l.Level,
                    l.Message,
                    l.UserEmail,
                    l.CreatedAt
                })
                .ToListAsync();

            return Ok(logs);
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;
using PandaEats.Backend.DTOs;
using PandaEats.Backend.Models;
using PandaEats.Backend.Services;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext db;
        private readonly IEmailService emailService;

        public AuthController(AppDbContext db, IEmailService emailService)
        {
            this.db = db;
            this.emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            var existingUser = await db.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (existingUser != null)
            {
                return BadRequest("Email is already registered.");
            }

            var role = await db.Roles
                .FirstOrDefaultAsync(r => r.Name == request.RoleName);

            if (role == null)
            {
                role = new Role
                {
                    Name = request.RoleName
                };

                db.Roles.Add(role);
                await db.SaveChangesAsync();
            }

            var user = new User
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                PasswordHash = request.Password,
                City = request.City,
                Address = request.Address,
                RoleId = role.Id,
                IsActive = true
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            if (request.RoleName == "Caterer")
            {
                var caterer = new Caterer
                {
                    RestaurantName = request.RestaurantName ?? "",
                    BusinessPhone = request.BusinessPhone ?? "",
                    RestaurantAddress = request.RestaurantAddress ?? "",
                    Latitude = request.Latitude ?? 0,
                    Longitude = request.Longitude ?? 0,
                    UserId = user.Id,
                    IsApproved = false,
                    IsBlocked = false
                };

                db.Caterers.Add(caterer);
                await db.SaveChangesAsync();
            }

            var log = new SystemLog
            {
                LogType = "REGISTER",
                Level = "Success",
                Message = "New user registered.",
                UserEmail = user.Email
            };

            db.SystemLogs.Add(log);
            await db.SaveChangesAsync();

            return Ok("Registration successful.");
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var user = await db.Users
                .Include(u => u.Role)
                .Include(u => u.Caterer)
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
            {
                await AddLoginLog(request.Email, "Error", "Login failed. User not found.");
                return Unauthorized("Invalid email or password.");
            }

            if (!user.IsActive)
            {
                await AddLoginLog(request.Email, "Error", "Login failed. User is blocked.");
                return Unauthorized("This account is blocked.");
            }

            if (user.PasswordHash != request.Password)
            {
                await AddLoginLog(request.Email, "Error", "Login failed. Wrong password.");
                return Unauthorized("Invalid email or password.");
            }

            await AddLoginLog(request.Email, "Success", "User logged in successfully.");

            var response = new AuthResponse
            {
                UserId = user.Id,
                FullName = user.FirstName + " " + user.LastName,
                Email = user.Email,
                RoleName = user.Role?.Name ?? "",
                CatererId = user.Caterer?.Id
            };

            return Ok(response);
        }
        [HttpPost("login-2fa-start")]
public async Task<IActionResult> Login2FAStart(Login2FAStartRequest request)
{
    var user = await db.Users
        .Include(u => u.Role)
        .Include(u => u.Caterer)
        .FirstOrDefaultAsync(u => u.Email == request.Email);

    if (user == null)
    {
        return BadRequest("Invalid email or password.");
    }

    if (user.PasswordHash!= request.Password)
    {
        return BadRequest("Invalid email or password.");
    }

    if (!user.IsActive)
    {
        return BadRequest("This account is passive.");
    }

    if (user.Caterer != null && user.Caterer.IsBlocked)
    {
        return BadRequest("This caterer account is blocked.");
    }

    var random = new Random();
    var code = random.Next(100000, 999999).ToString();

    var oldCodes = await db.TwoFactorCodes
        .Where(c => c.UserId == user.Id && !c.IsUsed)
        .ToListAsync();

    foreach (var oldCode in oldCodes)
    {
        oldCode.IsUsed = true;
    }

    var twoFactorCode = new TwoFactorCode
    {
        UserId = user.Id,
        Code = code,
        ExpiresAt = DateTime.Now.AddMinutes(5),
        IsUsed = false
    };

    db.TwoFactorCodes.Add(twoFactorCode);

    await db.SaveChangesAsync();

    var emailBody = $@"
        <h2>🐼 PandaBites Login Verification</h2>
        <p>Hello {user.FirstName},</p>
        <p>Your verification code is:</p>
        <h1>{code}</h1>
        <p>This code expires in 5 minutes.</p>
    ";

    try
    {
        await emailService.SendEmailAsync(
            user.Email,
            "PandaBites Login Verification Code",
            emailBody
        );

        db.SystemLogs.Add(new SystemLog
        {
            LogType = "TWO_FACTOR_CODE_SENT",
            Level = "Success",
            Message = "Two-factor verification code sent.",
            UserEmail = user.Email
        });

        await db.SaveChangesAsync();
    }
    catch
    {
        db.SystemLogs.Add(new SystemLog
        {
            LogType = "TWO_FACTOR_EMAIL_FAILED",
            Level = "Error",
            Message = "Two-factor email could not be sent.",
            UserEmail = user.Email
        });

        await db.SaveChangesAsync();

        return BadRequest("Verification email could not be sent.");
    }

    return Ok(new
    {
        Message = "Verification code sent to email.",
        UserId = user.Id
    });
}

[HttpPost("login-2fa-verify")]
public async Task<IActionResult> Login2FAVerify(Login2FAVerifyRequest request)
{
    var user = await db.Users
        .Include(u => u.Role)
        .Include(u => u.Caterer)
        .FirstOrDefaultAsync(u => u.Id == request.UserId);

    if (user == null)
    {
        return BadRequest("User not found.");
    }

    var code = await db.TwoFactorCodes
        .Where(c =>
            c.UserId == request.UserId &&
            c.Code == request.Code &&
            !c.IsUsed)
        .OrderByDescending(c => c.CreatedAt)
        .FirstOrDefaultAsync();

    if (code == null)
    {
        return BadRequest("Invalid verification code.");
    }

    if (code.ExpiresAt < DateTime.Now)
    {
        return BadRequest("Verification code expired.");
    }

    code.IsUsed = true;

    db.SystemLogs.Add(new SystemLog
    {
        LogType = "TWO_FACTOR_LOGIN_SUCCESS",
        Level = "Success",
        Message = "User logged in with email two-factor authentication.",
        UserEmail = user.Email
    });

    await db.SaveChangesAsync();

    return Ok(new
    {
        Message = "Login successful.",
        UserId = user.Id,
        FullName = user.FirstName + " " + user.LastName,
        Email = user.Email,
        RoleName = user.Role != null ? user.Role.Name : "",
        CatererId = user.Caterer != null ? user.Caterer.Id : (int?)null
    });
}

        private async Task AddLoginLog(string email, string level, string message)
        {
            var log = new SystemLog
            {
                LogType = "LOGIN",
                Level = level,
                Message = message,
                UserEmail = email
            };

            db.SystemLogs.Add(log);
            await db.SaveChangesAsync();
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;
using PandaEats.Backend.DTOs;
using PandaEats.Backend.Models;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MenuItemsController : ControllerBase
    {
        private readonly AppDbContext db;
        private readonly IWebHostEnvironment environment;

        public MenuItemsController(AppDbContext db, IWebHostEnvironment environment)
        {
            this.db = db;
            this.environment = environment;
        }

        // GET: api/MenuItems
        [HttpGet]
        public async Task<IActionResult> GetAllMenuItems()
        {
            var items = await db.MenuItems
                .Include(m => m.Caterer)
                .Include(m => m.CustomizationOptions)
                .Where(m => m.IsAvailable)
                .Select(m => new
                {
                    m.Id,
                    m.Title,
                    m.Price,
                    m.Description,
                    m.ImagePath,
                    m.ImageUrl,
                    m.Category,
                    m.MenuType,
                    m.IsAvailable,
                    m.CatererId,
                    RestaurantName = m.Caterer != null ? m.Caterer.RestaurantName : "",
                    CustomizationOptions = m.CustomizationOptions.Select(o => new
                    {
                        o.Id,
                        o.Name,
                        o.OptionType,
                        o.ExtraPrice
                    }).ToList()
                })
                .ToListAsync();

            return Ok(items);
        }

        // GET: api/MenuItems/caterer/1
        [HttpGet("caterer/{catererId}")]
        public async Task<IActionResult> GetMenuItemsByCaterer(int catererId)
        {
            var catererExists = await db.Caterers.AnyAsync(c => c.Id == catererId);

            if (!catererExists)
            {
                return NotFound("Caterer not found.");
            }

            var items = await db.MenuItems
                .Include(m => m.CustomizationOptions)
                .Where(m => m.CatererId == catererId)
                .Select(m => new
                {
                    m.Id,
                    m.Title,
                    m.Price,
                    m.Description,
                    m.ImagePath,
                    m.ImageUrl,
                    m.Category,
                    m.MenuType,
                    m.IsAvailable,
                    m.CatererId,
                    CustomizationOptions = m.CustomizationOptions.Select(o => new
                    {
                        o.Id,
                        o.Name,
                        o.OptionType,
                        o.ExtraPrice
                    }).ToList()
                })
                .ToListAsync();

            return Ok(items);
        }

        // POST: api/MenuItems
        [HttpPost]
        public async Task<IActionResult> CreateMenuItem(MenuItemCreateRequest request)
        {
            var caterer = await db.Caterers
                .FirstOrDefaultAsync(c => c.Id == request.CatererId);

            if (caterer == null)
            {
                return BadRequest("Caterer not found.");
            }

            if (caterer.IsBlocked)
            {
                return BadRequest("This caterer is blocked.");
            }

            if (!caterer.IsApproved)
            {
                return BadRequest("This caterer is not approved yet.");
            }

            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest("Menu name is required.");
            }

            if (request.Price <= 0)
            {
                return BadRequest("Price must be greater than zero.");
            }

            var imagePath = request.ImagePath ?? "";

            var menuItem = new MenuItem
            {
                Title = request.Title,
                Price = request.Price,
                Description = request.Description ?? "",
                ImagePath = imagePath,
                ImageUrl = imagePath,
                Category = request.Category ?? "",
                MenuType = request.MenuType ?? request.Category ?? "",
                IsAvailable = request.IsAvailable,
                CatererId = request.CatererId
            };

            if (request.CustomizationOptions != null)
            {
                foreach (var option in request.CustomizationOptions)
                {
                    var customization = new CustomizationOption
                    {
                        Name = option.Name,
                        OptionType = option.OptionType,
                        ExtraPrice = option.ExtraPrice
                    };

                    menuItem.CustomizationOptions.Add(customization);
                }
            }

            db.MenuItems.Add(menuItem);

            db.SystemLogs.Add(new SystemLog
            {
                LogType = "MENU_ITEM_CREATED",
                Level = "Success",
                Message = "A new menu package was created: " + request.Title,
                UserEmail = ""
            });

            await db.SaveChangesAsync();

            return Ok(new
            {
                Message = "Menu item created successfully.",
                MenuItemId = menuItem.Id,
                ImagePath = menuItem.ImagePath
            });
        }

        // POST: api/MenuItems/upload-image
        [HttpPost("upload-image")]
        public async Task<IActionResult> UploadImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return BadRequest("Image file is required.");
            }

            var allowedExtensions = new List<string> { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(imageFile.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest("Only jpg, jpeg, png, and webp files are allowed.");
            }

            var uploadsFolder = Path.Combine(environment.WebRootPath, "uploads");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var fileName = Guid.NewGuid().ToString() + extension;
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            var imagePath = "/uploads/" + fileName;

            db.SystemLogs.Add(new SystemLog
            {
                LogType = "MENU_IMAGE_UPLOADED",
                Level = "Success",
                Message = "Menu image uploaded: " + fileName,
                UserEmail = ""
            });

            await db.SaveChangesAsync();

            return Ok(new
            {
                Message = "Image uploaded successfully.",
                ImagePath = imagePath,
                ImageUrl = imagePath
            });
        }

       // DELETE: api/MenuItems/1
[HttpDelete("{id}")]
public async Task<IActionResult> DeleteMenuItem(int id)
{
    var menuItem = await db.MenuItems
        .FirstOrDefaultAsync(m => m.Id == id);

    if (menuItem == null)
    {
        return NotFound("Menu item not found.");
    }

    // We do not delete the item from database because old orders or ratings
    // may still be connected to this menu item.
    // Instead, we hide it from the customer menu.
    menuItem.IsAvailable = false;

    db.SystemLogs.Add(new SystemLog
    {
        LogType = "MENU_ITEM_REMOVED",
        Level = "Success",
        Message = "Menu item was removed from menu: " + menuItem.Title,
        UserEmail = ""
    });

    await db.SaveChangesAsync();

    return Ok("Menu item removed from menu successfully.");
}
    }
}
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Models;

namespace PandaEats.Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Caterer> Caterers => Set<Caterer>();
        public DbSet<MenuItem> MenuItems => Set<MenuItem>();
        public DbSet<CustomizationOption> CustomizationOptions => Set<CustomizationOption>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Rating> Ratings => Set<Rating>();
        public DbSet<SystemLog> SystemLogs => Set<SystemLog>();

        public DbSet<TwoFactorCode> TwoFactorCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Role>()
                .HasMany(r => r.Users)
                .WithOne(u => u.Role)
                .HasForeignKey(u => u.RoleId);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Caterer)
                .WithOne(c => c.User)
                .HasForeignKey<Caterer>(c => c.UserId);

            modelBuilder.Entity<Caterer>()
                .HasMany(c => c.MenuItems)
                .WithOne(m => m.Caterer)
                .HasForeignKey(m => m.CatererId);

            modelBuilder.Entity<User>()
                .HasMany(u => u.Orders)
                .WithOne(o => o.User)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Caterer>()
                .HasMany(c => c.Orders)
                .WithOne(o => o.Caterer)
                .HasForeignKey(o => o.CatererId)
                .OnDelete(DeleteBehavior.Restrict);

          modelBuilder.Entity<Order>()
    .HasOne(o => o.Rating)
    .WithOne(r => r.Order)
    .HasForeignKey<Rating>(r => r.OrderId)
    .OnDelete(DeleteBehavior.Restrict);

modelBuilder.Entity<User>()
    .HasMany(u => u.Ratings)
    .WithOne(r => r.User)
    .HasForeignKey(r => r.UserId)
    .OnDelete(DeleteBehavior.Restrict);

modelBuilder.Entity<MenuItem>()
    .HasMany(m => m.Ratings)
    .WithOne(r => r.MenuItem)
    .HasForeignKey(r => r.MenuItemId)
    .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MenuItem>()
                .HasMany(m => m.OrderItems)
                .WithOne(oi => oi.MenuItem)
                .HasForeignKey(oi => oi.MenuItemId);

            modelBuilder.Entity<MenuItem>()
                .HasMany(m => m.CustomizationOptions)
                .WithOne(co => co.MenuItem)
                .HasForeignKey(co => co.MenuItemId);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.Rating)
                .WithOne(r => r.Order)
                .HasForeignKey<Rating>(r => r.OrderId);
        }
    }
}
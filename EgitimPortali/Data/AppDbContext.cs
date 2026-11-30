using EgitimPortali.Models;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<AppUser> AppUsers { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Başlangıç Admin hesabı (Seed Data)
            modelBuilder.Entity<AppUser>().HasData(
                new AppUser
                {
                    Id = 1,
                    FullName = "Sistem Yöneticisi",
                    Email = "admin@egitimportali.com",
                    Password = "123456",
                    Role = "Admin"
                }
            );

            // Örnek Kategoriler
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Yazılım Geliştirme", Description = "Web, mobil ve masaüstü programlama eğitimleri", IsActive = true },
                new Category { Id = 2, Name = "Veritabanı ve Veri Bilimi", Description = "SQL, veri analizi ve yapay zeka eğitimleri", IsActive = true }
            );
        }
    }
}
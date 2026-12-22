using EgitimPortali.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Data
{
    public class AppDbContext : IdentityDbContext<AppUser, AppRole, int>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<CourseEnrollment> CourseEnrollments { get; set; }
        public DbSet<CourseReview> CourseReviews { get; set; }
        public DbSet<LessonProgress> LessonProgresses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Aynı kullanıcı aynı kursa birden fazla kez kayıt olamasın
            modelBuilder.Entity<CourseEnrollment>()
                .HasIndex(e => new { e.UserId, e.CourseId })
                .IsUnique();

            // Aynı kullanıcı aynı kursa birden fazla ayrı yorum açamasın
            modelBuilder.Entity<CourseReview>()
                .HasIndex(r => new { r.UserId, r.CourseId })
                .IsUnique();

            // Aynı kullanıcı aynı dersi birden fazla kez tamamlandı kaydı açamasın
            modelBuilder.Entity<LessonProgress>()
                .HasIndex(p => new { p.UserId, p.LessonId })
                .IsUnique();

            // Örnek Kategoriler
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Yazılım Geliştirme", Description = "Web, mobil ve masaüstü programlama eğitimleri", IsActive = true },
                new Category { Id = 2, Name = "Veritabanı ve Veri Bilimi", Description = "SQL, veri analizi ve yapay zeka eğitimleri", IsActive = true }
            );
        }
    }
}
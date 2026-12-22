using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPortali.Models
{
    public class CourseEnrollment
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidPrice { get; set; }

        public DateTime EnrolledDate { get; set; } = DateTime.Now;
    }
}
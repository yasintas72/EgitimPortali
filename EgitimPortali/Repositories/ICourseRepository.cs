using EgitimPortali.Models;

namespace EgitimPortali.Repositories
{
    public interface ICourseRepository : IGenericRepository<Course>
    {
        Task<List<Course>> GetCoursesWithDetailsAsync();
        Task<Course?> GetCourseWithDetailsAsync(int id);
    }
}
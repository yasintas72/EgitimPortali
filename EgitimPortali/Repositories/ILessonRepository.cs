using EgitimPortali.Models;

namespace EgitimPortali.Repositories
{
    public interface ILessonRepository : IGenericRepository<Lesson>
    {
        Task<List<Lesson>> GetLessonsWithCourseAsync();
        Task<List<Lesson>> GetLessonsByCourseIdAsync(int courseId);
    }
}
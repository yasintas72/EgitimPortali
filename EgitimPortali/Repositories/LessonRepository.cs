using EgitimPortali.Data;
using EgitimPortali.Models;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Repositories
{
    public class LessonRepository : GenericRepository<Lesson>, ILessonRepository
    {
        public LessonRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<Lesson>> GetLessonsWithCourseAsync()
        {
            return await _context.Lessons
                .Include(l => l.Course)
                .OrderBy(l => l.CourseId)
                .ThenBy(l => l.OrderIndex)
                .ToListAsync();
        }

        public async Task<List<Lesson>> GetLessonsByCourseIdAsync(int courseId)
        {
            return await _context.Lessons
                .Where(l => l.CourseId == courseId)
                .OrderBy(l => l.OrderIndex)
                .ToListAsync();
        }
    }
}
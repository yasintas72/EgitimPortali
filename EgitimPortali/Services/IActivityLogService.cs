using EgitimPortali.Models;

namespace EgitimPortali.Services
{
    public interface IActivityLogService
    {
        Task LogAsync(string module, string actionType, string description, string? userName = null);
        Task<List<ActivityLog>> GetLogsAsync(string? module = null, string? actionType = null, string? search = null);
        Task<List<ActivityLog>> GetRecentLogsAsync(int count = 6);
        Task DeleteAsync(int id);
        Task ClearAllAsync();
    }
}
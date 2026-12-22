using EgitimPortali.Hubs;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EgitimPortali.Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly IGenericRepository<ActivityLog> _logRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IHubContext<AdminNotificationHub> _hubContext;

        public ActivityLogService(
            IGenericRepository<ActivityLog> logRepository,
            IHttpContextAccessor httpContextAccessor,
            IHubContext<AdminNotificationHub> hubContext)
        {
            _logRepository = logRepository;
            _httpContextAccessor = httpContextAccessor;
            _hubContext = hubContext;
        }

        public async Task LogAsync(string module, string actionType, string description, string? userName = null)
        {
            var actor = !string.IsNullOrWhiteSpace(userName)
                ? userName
                : _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "Sistem";

            var log = new ActivityLog
            {
                UserName = actor,
                Module = module,
                ActionType = actionType,
                Description = description,
                CreatedDate = DateTime.Now
            };

            await _logRepository.AddAsync(log);

            try
            {
                await _hubContext.Clients.All.SendAsync("ReceiveAdminNotification", new
                {
                    id = log.Id,
                    userName = log.UserName,
                    module = log.Module,
                    actionType = log.ActionType,
                    description = log.Description,
                    createdDate = log.CreatedDate.ToString("HH:mm:ss")
                });
            }
            catch
            {
                // SignalR yayınında geçici sorun olsa bile log kaydını bozma
            }
        }

        public async Task<List<ActivityLog>> GetLogsAsync(string? module = null, string? actionType = null, string? search = null)
        {
            var logs = await _logRepository.GetAllAsync();
            var query = logs.OrderByDescending(l => l.CreatedDate).ThenByDescending(l => l.Id).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(module))
                query = query.Where(l => l.Module == module);

            if (!string.IsNullOrWhiteSpace(actionType))
                query = query.Where(l => l.ActionType == actionType);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(l =>
                    l.Description.ToLowerInvariant().Contains(term) ||
                    l.UserName.ToLowerInvariant().Contains(term));
            }

            return query.ToList();
        }

        public async Task<List<ActivityLog>> GetRecentLogsAsync(int count = 6)
        {
            var logs = await _logRepository.GetAllAsync();
            return logs
                .OrderByDescending(l => l.CreatedDate)
                .ThenByDescending(l => l.Id)
                .Take(count)
                .ToList();
        }

        public async Task DeleteAsync(int id)
        {
            await _logRepository.DeleteAsync(id);
        }

        public async Task ClearAllAsync()
        {
            var logs = await _logRepository.GetAllAsync();
            foreach (var log in logs)
            {
                await _logRepository.DeleteAsync(log.Id);
            }
        }
    }
}
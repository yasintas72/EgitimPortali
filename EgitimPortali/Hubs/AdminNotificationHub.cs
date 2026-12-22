using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EgitimPortali.Hubs
{
    [Authorize(Roles = "Admin")]
    public class AdminNotificationHub : Hub
    {
        private static readonly ConcurrentDictionary<string, string> ConnectedAdmins = new();

        private static int GetOnlineAdminCount()
        {
            return ConnectedAdmins.Values
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
        }

        public override async Task OnConnectedAsync()
        {
            var userKey = Context.UserIdentifier ?? Context.User?.Identity?.Name ?? Context.ConnectionId;
            ConnectedAdmins[Context.ConnectionId] = userKey;

            await Clients.All.SendAsync("UpdateOnlineCount", GetOnlineAdminCount());
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            ConnectedAdmins.TryRemove(Context.ConnectionId, out _);

            await Clients.All.SendAsync("UpdateOnlineCount", GetOnlineAdminCount());
            await base.OnDisconnectedAsync(exception);
        }
    }
}
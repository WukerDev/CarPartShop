using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace CarPartShop.Backend.Hubs;

public class ShopHub : Hub
{
    public async Task JoinOrderUpdates(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return;

        var currentUser = Context.User?.Identity?.Name ?? Context.User?.FindFirst("preferred_username")?.Value;
        var isAdmin = Context.User?.IsInRole("admin") == true;

        if (isAdmin || string.Equals(currentUser, userId, StringComparison.OrdinalIgnoreCase))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId.ToLowerInvariant()}");
        }
    }

    public async Task LeaveOrderUpdates(string userId)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId.ToLowerInvariant()}");
        }
    }

    public override async Task OnConnectedAsync()
    {
        var currentUser = Context.User?.Identity?.Name ?? Context.User?.FindFirst("preferred_username")?.Value;
        if (!string.IsNullOrWhiteSpace(currentUser))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{currentUser.ToLowerInvariant()}");
        }

        if (Context.User?.IsInRole("admin") == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        }

        await base.OnConnectedAsync();
    }
}

using Microsoft.AspNetCore.SignalR;
using ParqueaderoInteligente.Infrastructure.Hubs;

namespace ParqueaderoInteligente.Infrastructure.Hubs;

public class ParkingHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "parking");
        await base.OnConnectedAsync();
    }
}

public class NotificationHub : Hub
{
    public async Task JoinUserGroup(string userId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
    }
}

public class LprHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "lpr");
        await base.OnConnectedAsync();
    }
}

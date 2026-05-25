using Microsoft.AspNetCore.SignalR;
using ParqueaderoInteligente.Application.LPR.DTOs;
using ParqueaderoInteligente.Application.LPR.Interfaces;
using ParqueaderoInteligente.Infrastructure.Hubs;

namespace ParqueaderoInteligente.Infrastructure.LPR;

public class LprNotificationHubService : ILprNotificationHub
{
    private readonly IHubContext<LprHub> _hub;

    public LprNotificationHubService(IHubContext<LprHub> hub) => _hub = hub;

    public Task NotifyPlateDetectedAsync(PlateDetectionDto deteccion, CancellationToken cancellationToken = default)
        => _hub.Clients.Group("lpr").SendAsync("PlateDetected", deteccion, cancellationToken);

    public Task NotifyDashboardUpdatedAsync(LprDashboardDto dashboard, CancellationToken cancellationToken = default)
        => _hub.Clients.Group("lpr").SendAsync("DashboardUpdated", dashboard, cancellationToken);

    public Task NotifyCameraStatusAsync(LprCameraDto camera, CancellationToken cancellationToken = default)
        => _hub.Clients.Group("lpr").SendAsync("CameraStatus", camera, cancellationToken);
}

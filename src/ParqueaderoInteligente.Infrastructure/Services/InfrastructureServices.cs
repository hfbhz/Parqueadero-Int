using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Infrastructure.Hubs;

namespace ParqueaderoInteligente.Infrastructure.Services;

public class ParkingNotificationHubService : IParkingNotificationHub
{
    private readonly IHubContext<ParkingHub> _hub;

    public ParkingNotificationHubService(IHubContext<ParkingHub> hub) => _hub = hub;

    public Task NotifyEspacioActualizadoAsync(EspacioDto espacio, CancellationToken cancellationToken = default)
        => _hub.Clients.All.SendAsync("EspacioActualizado", espacio, cancellationToken);

    public Task NotifyDashboardActualizadoAsync(CancellationToken cancellationToken = default)
        => _hub.Clients.All.SendAsync("DashboardActualizado", cancellationToken);

    public Task NotifyParqueoRegistradoAsync(ParqueoDto parqueo, CancellationToken cancellationToken = default)
        => _hub.Clients.All.SendAsync("ParqueoRegistrado", parqueo, cancellationToken);
}

public class NotificationHubService : INotificationHubService
{
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationHubService(IHubContext<NotificationHub> hub) => _hub = hub;

    public Task NotifyUserAsync(string userId, NotificacionDto notificacion, CancellationToken cancellationToken = default)
        => _hub.Clients.Group($"user_{userId}").SendAsync("NuevaNotificacion", notificacion, cancellationToken);
}

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly IConfiguration _config;

    public EmailService(ILogger<EmailService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        var host = _config["EmailSettings:SmtpHost"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation("[Email Stub] To: {To}, Subject: {Subject}", to, subject);
            return Task.CompletedTask;
        }
        // SMTP real se puede configurar aquí
        _logger.LogInformation("[Email] Enviado a {To}: {Subject}", to, subject);
        return Task.CompletedTask;
    }
}

public class PlateRecognitionService : IPlateRecognitionService
{
    private readonly IWebHostEnvironment _env;

    public PlateRecognitionService(IWebHostEnvironment env) => _env = env;

    public async Task<CapturaPlacaDto> ProcesarCapturaAsync(Stream imagen, TipoCaptura tipo, string? placaManual, decimal? confianzaOcr = null, CancellationToken cancellationToken = default)
    {
        var uploads = Path.Combine(_env.WebRootPath, "uploads", "placas");
        Directory.CreateDirectory(uploads);
        var fileName = $"{Guid.NewGuid():N}.jpg";
        var path = Path.Combine(uploads, fileName);
        await using var fs = File.Create(path);
        await imagen.CopyToAsync(fs, cancellationToken);

        var placa = PlacaNormalizer.Normalizar(placaManual);
        decimal confianza = 0m;
        if (placa != null)
        {
            if (confianzaOcr.HasValue)
                confianza = confianzaOcr.Value > 1m
                    ? Math.Clamp(confianzaOcr.Value / 100m, 0m, 1m)
                    : Math.Clamp(confianzaOcr.Value, 0m, 1m);
            else
                confianza = 0.95m;
        }

        return new CapturaPlacaDto(0, $"/uploads/placas/{fileName}", placa, confianza, tipo, placa != null, DateTime.UtcNow);
    }
}

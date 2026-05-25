using ParqueaderoInteligente.Application.Interfaces;

namespace ParqueaderoInteligente.Infrastructure.BackgroundServices;

public class ReservaExpirationService : BackgroundService
{
    private readonly IServiceProvider _services;

    public ReservaExpirationService(IServiceProvider services) => _services = services;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _services.CreateScope();
            var reservaService = scope.ServiceProvider.GetRequiredService<IReservaService>();
            await reservaService.ExpirarReservasAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}

public class MembresiaVencimientoService : BackgroundService
{
    private readonly IServiceProvider _services;

    public MembresiaVencimientoService(IServiceProvider services) => _services = services;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _services.CreateScope();
            var membresiaService = scope.ServiceProvider.GetRequiredService<IMembresiaService>();
            await membresiaService.NotificarVencimientosAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
        }
    }
}

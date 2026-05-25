using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Interfaces;
using ParqueaderoInteligente.Infrastructure.BackgroundServices;
using ParqueaderoInteligente.Infrastructure.Data;
using ParqueaderoInteligente.Infrastructure.Identity;
using ParqueaderoInteligente.Application.LPR.Interfaces;
using ParqueaderoInteligente.Infrastructure.LPR;
using ParqueaderoInteligente.Infrastructure.Repositories;
using ParqueaderoInteligente.Infrastructure.Services;

namespace ParqueaderoInteligente.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 6;
            options.SignIn.RequireConfirmedAccount = false;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders()
        .AddErrorDescriber<SpanishIdentityErrorDescriber>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IEspacioService, EspacioService>();
        services.AddScoped<IMapaLayoutService, MapaLayoutService>();
        services.AddScoped<IParqueoService, ParqueoService>();
        services.AddScoped<IReservaService, ReservaService>();
        services.AddScoped<IMembresiaService, MembresiaService>();
        services.AddScoped<ILavadoService, LavadoService>();
        services.AddScoped<IPagoService, PagoService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IVehiculoService, VehiculoService>();
        services.AddScoped<ITarifaService, TarifaService>();
        services.AddScoped<INotificacionService, NotificacionService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IFacturaPdfService, FacturaPdfService>();
        services.AddScoped<IPlateRecognitionService, PlateRecognitionService>();
        services.AddScoped<ICapturaPlacaService, CapturaPlacaService>();
        services.AddScoped<IHistorialAccesoService, HistorialAccesoService>();
        services.AddScoped<IParkingNotificationHub, ParkingNotificationHubService>();
        services.AddScoped<INotificationHubService, NotificationHubService>();

        services.Configure<LprOptions>(configuration.GetSection(LprOptions.SectionName));
        services.AddHttpClient<ILprRecognitionEngine, LprRecognitionEngineClient>((sp, client) =>
        {
            var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<LprOptions>>().Value;
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        });
        services.AddScoped<ILprCameraService, LprCameraService>();
        services.AddScoped<ILprLogService, LprLogService>();
        services.AddScoped<ILprDetectionService, LprDetectionService>();
        services.AddScoped<ILprDashboardService, LprDashboardService>();
        services.AddScoped<ILprAccessService, LprAccessService>();
        services.AddScoped<ILprNotificationHub, LprNotificationHubService>();

        services.AddHostedService<ReservaExpirationService>();
        services.AddHostedService<MembresiaVencimientoService>();

        return services;
    }
}

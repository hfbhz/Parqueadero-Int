using Microsoft.AspNetCore.Authorization;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Infrastructure;
using ParqueaderoInteligente.Infrastructure.Data;
using ParqueaderoInteligente.Infrastructure.Hubs;
using ParqueaderoInteligente.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddSignalR();

var authBuilder = builder.Services.AddAuthentication();

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var googleConfigured = !string.IsNullOrWhiteSpace(googleClientId)
    && !googleClientId.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase)
    && !string.IsNullOrWhiteSpace(googleClientSecret)
    && !googleClientSecret.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

if (googleConfigured)
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId!;
        options.ClientSecret = googleClientSecret!;
    });
}

builder.Services.AddSingleton(new GoogleAuthSettings { Enabled = googleConfigured });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole(AppRoles.Administrador));
    options.AddPolicy("EmpleadoOrAdmin", p => p.RequireRole(AppRoles.Administrador, AppRoles.Empleado));
    options.AddPolicy("ClienteOnly", p => p.RequireRole(AppRoles.Cliente));
    options.AddPolicy("LavadorOrAdmin", p => p.RequireRole(AppRoles.Administrador, AppRoles.Lavador, AppRoles.Empleado));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<ParkingHub>("/hubs/parking");
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHub<LprHub>("/hubs/lpr");

if (app.Environment.IsDevelopment())
{
    await DbSeeder.SeedAsync(app.Services);
}

app.Run();

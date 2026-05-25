using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Entities.Lpr;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Infrastructure.Data;

public static class DbSeeder
{
    private const string LegacyDemoClienteEmail = "cliente@parqueadero.com";
    private const string LegacyDemoPlaca = "ABC123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        await context.Database.MigrateAsync();
        await EnsureMapaElementosTableAsync(context, logger);
        await EnsureEspacioRotacionColumnAsync(context, logger);
        await EnsureEspacioNumeroIndexActivoAsync(context, logger);
        await EnsureTipoMembresiaMesesLavadoColumnsAsync(context, logger);
        await EnsureTiposMembresiaPorMesAsync(context, logger);
        await EnsureServiciosLavadoCatalogoAsync(context, logger);
        await EnsurePagoRenovacionMembresiaColumnsAsync(context, logger);
        await RepararNumerosCuposActivosAsync(context, logger);

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        if (await userManager.FindByEmailAsync("admin@parqueadero.com") == null)
        {
            var admin = new ApplicationUser
            {
                UserName = "admin@parqueadero.com",
                Email = "admin@parqueadero.com",
                EmailConfirmed = true,
                Nombre = "Administrador",
                Documento = "1000000001",
                Telefono = "3001234567",
                FechaRegistro = DateTime.UtcNow
            };
            await userManager.CreateAsync(admin, "Admin123!");
            await userManager.AddToRoleAsync(admin, AppRoles.Administrador);
        }

        if (await userManager.FindByEmailAsync(AppUsers.VisitanteOcasionalEmail) == null)
        {
            var visitante = new ApplicationUser
            {
                UserName = AppUsers.VisitanteOcasionalEmail,
                Email = AppUsers.VisitanteOcasionalEmail,
                EmailConfirmed = true,
                Nombre = AppUsers.VisitanteOcasionalNombre,
                Documento = AppUsers.VisitanteOcasionalDocumento,
                Activo = true,
                FechaRegistro = DateTime.UtcNow
            };
            await userManager.CreateAsync(visitante, "Visitante123!");
            await userManager.AddToRoleAsync(visitante, AppRoles.Cliente);
        }

        await RemoveLegacyDemoDataAsync(context, userManager, logger);
        await ReconcileEspacioEstadosAsync(context);

        if (!await context.Espacios.AnyAsync())
        {
            for (var i = 1; i <= 20; i++)
            {
                var row = (i - 1) / 5;
                var col = (i - 1) % 5;
                context.Espacios.Add(new Espacio
                {
                    Numero = $"E{i:D2}",
                    PosicionX = 20 + col * 120,
                    PosicionY = 20 + row * 80,
                    Ancho = 100,
                    Alto = 60,
                    Estado = EstadoEspacio.Libre,
                    Activo = true
                });
            }
            await context.SaveChangesAsync();
        }

        if (!await context.Tarifas.AnyAsync())
        {
            context.Tarifas.AddRange(
                new Tarifa { TipoVehiculo = TipoVehiculo.Automovil, PrecioHora = 3000, PrecioMinimo = 3000 },
                new Tarifa { TipoVehiculo = TipoVehiculo.Camioneta, PrecioHora = 4000, PrecioMinimo = 4000 },
                new Tarifa { TipoVehiculo = TipoVehiculo.Moto, PrecioHora = 2000, PrecioMinimo = 2000 });
            await context.SaveChangesAsync();
        }

        if (!await context.ServiciosLavado.AnyAsync())
        {
            foreach (var def in ServicioLavadoCatalogo.Servicios)
            {
                context.ServiciosLavado.Add(new ServicioLavado
                {
                    Nombre = def.Nombre,
                    Descripcion = def.Descripcion,
                    Precio = def.Precio,
                    DuracionEstimadaMinutos = def.DuracionEstimadaMinutos,
                    Activo = true
                });
            }
            await context.SaveChangesAsync();
        }

        if (!await context.ElementosMapa.AnyAsync())
        {
            context.ElementosMapa.AddRange(
                new ElementoMapa { Tipo = TipoElementoMapa.Entrada, Etiqueta = "ENTRADA", PosicionX = 280, PosicionY = 12, Ancho = 140, Alto = 52, Capa = 2 },
                new ElementoMapa { Tipo = TipoElementoMapa.Salida, Etiqueta = "SALIDA", PosicionX = 480, PosicionY = 12, Ancho = 140, Alto = 52, Capa = 2 },
                new ElementoMapa { Tipo = TipoElementoMapa.Via, Etiqueta = "Vía principal", PosicionX = 40, PosicionY = 88, Ancho = 620, Alto = 44, Capa = 0 },
                new ElementoMapa { Tipo = TipoElementoMapa.Via, Etiqueta = "Vía central", PosicionX = 300, PosicionY = 200, Ancho = 44, Alto = 280, Capa = 0 },
                new ElementoMapa { Tipo = TipoElementoMapa.Columna, Etiqueta = "Columna A", PosicionX = 280, PosicionY = 180, Ancho = 48, Alto = 48, Capa = 0 },
                new ElementoMapa { Tipo = TipoElementoMapa.ColumnaRedonda, Etiqueta = "Columna B", PosicionX = 280, PosicionY = 340, Ancho = 48, Alto = 48, Capa = 0 },
                new ElementoMapa { Tipo = TipoElementoMapa.AscensorEscalera, Etiqueta = "Ascensor / Escaleras", PosicionX = 620, PosicionY = 200, Ancho = 140, Alto = 120, Capa = 0 },
                new ElementoMapa { Tipo = TipoElementoMapa.ZonaLavado, Etiqueta = "Zona lavado", PosicionX = 40, PosicionY = 420, Ancho = 220, Alto = 90, Capa = 0 });
            await context.SaveChangesAsync();
        }

        if (!await context.LprCameras.AnyAsync())
        {
            context.LprCameras.Add(new LprCamera
            {
                Nombre = "Webcam entrada principal",
                Tipo = TipoCamaraLpr.WebcamUsb,
                Ubicacion = "Entrada principal",
                Activa = true,
                EsPredeterminada = true,
                ModoOperacion = ModoOperacionLpr.Entrada,
                Estado = EstadoCamaraLpr.Desconectada,
                FechaCreacion = DateTime.UtcNow
            });
            context.LprLogs.Add(new LprLog
            {
                Nivel = NivelLogLpr.Info,
                Mensaje = "Módulo LPR inicializado",
                Detalle = "Cámara predeterminada registrada",
                Fecha = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        await ReconcileEspacioEstadosAsync(context);
        logger.LogInformation("Seed de base de datos completado.");
    }

    /// <summary>Elimina usuarios, parqueos y ocupación ficticios del seed antiguo.</summary>
    private static async Task RemoveLegacyDemoDataAsync(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger logger)
    {
        var demoLogs = await context.LprLogs
            .Where(l => l.Detalle != null && l.Detalle.Contains("demo"))
            .ToListAsync();
        if (demoLogs.Count > 0)
        {
            context.LprLogs.RemoveRange(demoLogs);
            await context.SaveChangesAsync();
        }

        var demoUser = await userManager.FindByEmailAsync(LegacyDemoClienteEmail);
        if (demoUser == null)
            return;

        var demoVehiculoIds = await context.Vehiculos
            .Where(v => v.UsuarioId == demoUser.Id && v.Placa == LegacyDemoPlaca)
            .Select(v => v.Id)
            .ToListAsync();

        if (demoVehiculoIds.Count == 0)
            return;

        var demoParqueoIds = await context.Parqueos
            .Where(p => demoVehiculoIds.Contains(p.VehiculoId))
            .Select(p => p.Id)
            .ToListAsync();

        if (demoParqueoIds.Count > 0)
        {
            var facturas = await context.Facturas
                .Where(f => f.ParqueoId != null && demoParqueoIds.Contains(f.ParqueoId.Value))
                .ToListAsync();
            var pagoIds = facturas.Select(f => f.PagoId).Distinct().ToList();

            if (facturas.Count > 0)
                context.Facturas.RemoveRange(facturas);

            var pagos = await context.Pagos.Where(p => pagoIds.Contains(p.Id)).ToListAsync();
            if (pagos.Count > 0)
                context.Pagos.RemoveRange(pagos);

            var parqueos = await context.Parqueos.Where(p => demoParqueoIds.Contains(p.Id)).ToListAsync();
            context.Parqueos.RemoveRange(parqueos);
        }

        var lavados = await context.Lavados.Where(l => l.UsuarioId == demoUser.Id).ToListAsync();
        if (lavados.Count > 0)
            context.Lavados.RemoveRange(lavados);

        var membresias = await context.Membresias.Where(m => m.UsuarioId == demoUser.Id).ToListAsync();
        if (membresias.Count > 0)
            context.Membresias.RemoveRange(membresias);

        var reservas = await context.Reservas.Where(r => r.UsuarioId == demoUser.Id).ToListAsync();
        if (reservas.Count > 0)
            context.Reservas.RemoveRange(reservas);

        var vehiculos = await context.Vehiculos.Where(v => demoVehiculoIds.Contains(v.Id)).ToListAsync();
        context.Vehiculos.RemoveRange(vehiculos);

        await context.SaveChangesAsync();
        await userManager.DeleteAsync(demoUser);
        logger.LogInformation("Datos demo legacy eliminados ({Email}, placa {Placa}).", LegacyDemoClienteEmail, LegacyDemoPlaca);
    }

    /// <summary>Alinea el estado de cada espacio con parqueos y reservas reales.</summary>
    public static async Task ReconcileEspacioEstadosAsync(AppDbContext context)
    {
        var ocupados = await context.Parqueos
            .Where(p => p.Activo)
            .Select(p => p.EspacioId)
            .ToListAsync();

        var reservados = await context.Reservas
            .Where(r => r.Estado == EstadoReserva.Activa)
            .Select(r => r.EspacioId)
            .ToListAsync();

        var espacios = await context.Espacios.Where(e => e.Activo).ToListAsync();
        foreach (var espacio in espacios)
        {
            espacio.Estado = ocupados.Contains(espacio.Id)
                ? EstadoEspacio.Ocupado
                : reservados.Contains(espacio.Id)
                    ? EstadoEspacio.Reservado
                    : EstadoEspacio.Libre;
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Crea ElementosMapa si la migración no se aplicó (instalaciones previas al módulo mapa).</summary>
    private static async Task EnsureMapaElementosTableAsync(AppDbContext context, ILogger logger)
    {
        const string sql = """
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ElementosMapa')
            BEGIN
                CREATE TABLE [ElementosMapa] (
                    [Id] int NOT NULL IDENTITY,
                    [Tipo] int NOT NULL,
                    [Etiqueta] nvarchar(80) NOT NULL,
                    [PosicionX] int NOT NULL,
                    [PosicionY] int NOT NULL,
                    [Ancho] int NOT NULL,
                    [Alto] int NOT NULL,
                    [Capa] int NOT NULL,
                    CONSTRAINT [PK_ElementosMapa] PRIMARY KEY ([Id])
                );
            END
            IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260524190000_AddMapaElementos')
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260524190000_AddMapaElementos', N'8.0.0');
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo verificar la tabla ElementosMapa automáticamente.");
        }
    }

    private static async Task EnsureEspacioRotacionColumnAsync(AppDbContext context, ILogger logger)
    {
        const string sql = """
            IF COL_LENGTH('Espacios', 'Rotacion') IS NULL
                ALTER TABLE [Espacios] ADD [Rotacion] int NOT NULL CONSTRAINT [DF_Espacios_Rotacion] DEFAULT 0;
            IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260524210000_AddEspacioRotacion')
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260524210000_AddEspacioRotacion', N'8.0.0');
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo verificar la columna Espacios.Rotacion automáticamente.");
        }
    }

    private static async Task EnsureEspacioNumeroIndexActivoAsync(AppDbContext context, ILogger logger)
    {
        const string sql = """
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Espacios_Numero' AND object_id = OBJECT_ID('Espacios'))
                DROP INDEX [IX_Espacios_Numero] ON [Espacios];
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Espacios_Numero_Activos' AND object_id = OBJECT_ID('Espacios'))
                DROP INDEX [IX_Espacios_Numero_Activos] ON [Espacios];
            CREATE UNIQUE INDEX [IX_Espacios_Numero_Activos] ON [Espacios]([Numero]) WHERE [Activo] = 1;
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo aplicar el índice único de número por cupo activo.");
        }
    }

    private static async Task EnsureTipoMembresiaMesesLavadoColumnsAsync(AppDbContext context, ILogger logger)
    {
        const string sql = """
            IF COL_LENGTH('TiposMembresia', 'DuracionMeses') IS NULL
                ALTER TABLE [TiposMembresia] ADD [DuracionMeses] int NOT NULL CONSTRAINT [DF_TiposMembresia_DuracionMeses] DEFAULT 0;
            IF COL_LENGTH('TiposMembresia', 'LavadoGratisIncluido') IS NULL
                ALTER TABLE [TiposMembresia] ADD [LavadoGratisIncluido] bit NOT NULL CONSTRAINT [DF_TiposMembresia_LavadoGratis] DEFAULT 1;
            IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260524230000_AddTipoMembresiaMesesLavado')
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260524230000_AddTipoMembresiaMesesLavado', N'8.0.0');
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron verificar columnas de TiposMembresia (meses/lavado).");
        }
    }

    /// <summary>Planes de 1 a 12 meses con lavado incluido.</summary>
    private static async Task EnsureTiposMembresiaPorMesAsync(AppDbContext context, ILogger logger)
    {
        try
        {
            for (var meses = 1; meses <= 12; meses++)
            {
                if (await context.TiposMembresia.AnyAsync(t => t.DuracionMeses == meses))
                    continue;

                context.TiposMembresia.Add(new TipoMembresia
                {
                    Nombre = meses == 1 ? "1 mes" : $"{meses} meses",
                    Descripcion = $"Parqueo ilimitado por {meses} mes(es). Lavado de vehículo gratis.",
                    Precio = meses == 12 ? 1_500_000m : 150_000m * meses,
                    DuracionMeses = meses,
                    DuracionDias = meses * 30,
                    LavadoGratisIncluido = true,
                    Activa = true
                });
            }

            var legacy = await context.TiposMembresia
                .Where(t => t.DuracionMeses == 0 && t.Activa)
                .ToListAsync();
            foreach (var t in legacy)
                t.Activa = false;

            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron crear los tipos de membresía por mes.");
        }
    }

    /// <summary>Sincroniza los tres servicios de lavado oficiales y desactiva el resto.</summary>
    private static async Task EnsureServiciosLavadoCatalogoAsync(AppDbContext context, ILogger logger)
    {
        try
        {
            var existentes = await context.ServiciosLavado.ToListAsync();
            var nombresOficiales = ServicioLavadoCatalogo.Servicios
                .Select(s => s.Nombre)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var def in ServicioLavadoCatalogo.Servicios)
            {
                var fila = existentes.FirstOrDefault(e =>
                    e.Nombre.Equals(def.Nombre, StringComparison.OrdinalIgnoreCase));

                if (fila == null)
                {
                    var legacy = existentes.FirstOrDefault(e =>
                        ServicioLavadoCatalogo.ResolverNombreCanonico(e.Nombre) == def.Nombre
                        && !e.Nombre.Equals(def.Nombre, StringComparison.OrdinalIgnoreCase));

                    if (legacy != null)
                    {
                        fila = legacy;
                        fila.Nombre = def.Nombre;
                    }
                }

                if (fila == null)
                {
                    fila = new ServicioLavado { Nombre = def.Nombre };
                    context.ServiciosLavado.Add(fila);
                    existentes.Add(fila);
                }

                fila.Descripcion = def.Descripcion;
                fila.Precio = def.Precio;
                fila.DuracionEstimadaMinutos = def.DuracionEstimadaMinutos;
                fila.Activo = true;
            }

            foreach (var e in existentes)
            {
                if (!nombresOficiales.Contains(e.Nombre))
                    e.Activo = false;
            }

            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo sincronizar el catálogo de servicios de lavado.");
        }
    }

    private static async Task EnsurePagoRenovacionMembresiaColumnsAsync(AppDbContext context, ILogger logger)
    {
        const string sql = """
            IF COL_LENGTH('Pagos', 'Confirmado') IS NULL
                ALTER TABLE [Pagos] ADD [Confirmado] bit NOT NULL CONSTRAINT [DF_Pagos_Confirmado] DEFAULT 1;
            IF COL_LENGTH('Pagos', 'MembresiaRenovacionId') IS NULL
                ALTER TABLE [Pagos] ADD [MembresiaRenovacionId] int NULL;
            IF COL_LENGTH('Pagos', 'MembresiaRenovacionMeses') IS NULL
                ALTER TABLE [Pagos] ADD [MembresiaRenovacionMeses] int NULL;
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron verificar columnas de renovación en Pagos.");
        }
    }

    /// <summary>Corrige cupos activos con números T/I temporales y deja E01, E02… en orden.</summary>
    private static async Task RepararNumerosCuposActivosAsync(AppDbContext context, ILogger logger)
    {
        try
        {
            var activos = await context.Espacios.Where(e => e.Activo).OrderBy(e => e.Id).ToListAsync();
            for (var i = 0; i < activos.Count; i++)
                activos[i].Numero = i + 1 < 100 ? $"E{i + 1:D2}" : $"E{i + 1}";
            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron reparar los números de cupos activos.");
        }
    }
}

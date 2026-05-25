using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Entities.Lpr;

namespace ParqueaderoInteligente.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Espacio> Espacios => Set<Espacio>();
    public DbSet<ElementoMapa> ElementosMapa => Set<ElementoMapa>();
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<Parqueo> Parqueos => Set<Parqueo>();
    public DbSet<Reserva> Reservas => Set<Reserva>();
    public DbSet<Tarifa> Tarifas => Set<Tarifa>();
    public DbSet<TipoMembresia> TiposMembresia => Set<TipoMembresia>();
    public DbSet<Membresia> Membresias => Set<Membresia>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Factura> Facturas => Set<Factura>();
    public DbSet<ServicioLavado> ServiciosLavado => Set<ServicioLavado>();
    public DbSet<Lavado> Lavados => Set<Lavado>();
    public DbSet<HistorialAcceso> HistorialAccesos => Set<HistorialAcceso>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<CapturaPlaca> CapturasPlaca => Set<CapturaPlaca>();
    public DbSet<LprCamera> LprCameras => Set<LprCamera>();
    public DbSet<PlateDetection> PlateDetections => Set<PlateDetection>();
    public DbSet<PlateImage> PlateImages => Set<PlateImage>();
    public DbSet<LprLog> LprLogs => Set<LprLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            e.Property(x => x.Documento).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Documento);
        });

        builder.Entity<Espacio>(e =>
        {
            e.Property(x => x.Numero).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.Numero).IsUnique().HasFilter("[Activo] = 1");
            e.Property(x => x.Estado).HasConversion<int>();
        });

        builder.Entity<ElementoMapa>(e =>
        {
            e.Property(x => x.Etiqueta).HasMaxLength(80).IsRequired();
            e.Property(x => x.Tipo).HasConversion<int>();
        });

        builder.Entity<Vehiculo>(e =>
        {
            e.Property(x => x.Placa).HasMaxLength(10).IsRequired();
            e.Property(x => x.FotoUrl).HasMaxLength(300);
            e.HasIndex(x => x.Placa).IsUnique();
            e.Property(x => x.Tipo).HasConversion<int>();
            e.HasOne(x => x.Usuario).WithMany(u => u.Vehiculos).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Parqueo>(e =>
        {
            e.Property(x => x.ValorTotal).HasPrecision(18, 2);
            e.HasOne(x => x.Espacio).WithMany(s => s.Parqueos).HasForeignKey(x => x.EspacioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Vehiculo).WithMany(v => v.Parqueos).HasForeignKey(x => x.VehiculoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany(u => u.Parqueos).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Factura).WithOne(f => f.Parqueo).HasForeignKey<Factura>(f => f.ParqueoId);
        });

        builder.Entity<Reserva>(e =>
        {
            e.Property(x => x.Estado).HasConversion<int>();
            e.HasOne(x => x.Espacio).WithMany(s => s.Reservas).HasForeignKey(x => x.EspacioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Vehiculo).WithMany(v => v.Reservas).HasForeignKey(x => x.VehiculoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany(u => u.Reservas).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Tarifa>(e =>
        {
            e.Property(x => x.PrecioHora).HasPrecision(18, 2);
            e.Property(x => x.PrecioMinimo).HasPrecision(18, 2);
            e.Property(x => x.TipoVehiculo).HasConversion<int>();
        });

        builder.Entity<TipoMembresia>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(50).IsRequired();
            e.Property(x => x.Precio).HasPrecision(18, 2);
        });

        builder.Entity<Membresia>(e =>
        {
            e.Property(x => x.QrCode).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.TipoMembresia).WithMany(t => t.Membresias).HasForeignKey(x => x.TipoMembresiaId);
            e.HasOne(x => x.Usuario).WithMany(u => u.Membresias).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Factura).WithOne(f => f.Membresia).HasForeignKey<Factura>(f => f.MembresiaId);
        });

        builder.Entity<Pago>(e =>
        {
            e.Property(x => x.Monto).HasPrecision(18, 2);
            e.Property(x => x.Metodo).HasConversion<int>();
            e.HasOne(x => x.Usuario).WithMany(u => u.Pagos).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Factura).WithOne(f => f.Pago).HasForeignKey<Factura>(f => f.PagoId);
        });

        builder.Entity<Factura>(e =>
        {
            e.Property(x => x.Numero).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Numero).IsUnique();
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
        });

        builder.Entity<ServicioLavado>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(50).IsRequired();
            e.Property(x => x.Precio).HasPrecision(18, 2);
        });

        builder.Entity<Lavado>(e =>
        {
            e.Property(x => x.Estado).HasConversion<int>();
            e.Property(x => x.Precio).HasPrecision(18, 2);
            e.HasOne(x => x.Vehiculo).WithMany(v => v.Lavados).HasForeignKey(x => x.VehiculoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ServicioLavado).WithMany(s => s.Lavados).HasForeignKey(x => x.ServicioLavadoId);
            e.HasOne(x => x.Empleado).WithMany(u => u.LavadosAsignados).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Factura).WithOne(f => f.Lavado).HasForeignKey<Factura>(f => f.LavadoId);
        });

        builder.Entity<HistorialAcceso>(e =>
        {
            e.HasOne(x => x.Usuario).WithMany(u => u.HistorialAccesos).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Notificacion>(e =>
        {
            e.Property(x => x.Tipo).HasConversion<int>();
            e.HasOne(x => x.Usuario).WithMany(u => u.Notificaciones).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CapturaPlaca>(e =>
        {
            e.Property(x => x.TipoCaptura).HasConversion<int>();
            e.Property(x => x.Confianza).HasPrecision(5, 2);
            e.HasOne(x => x.Parqueo).WithMany().HasForeignKey(x => x.ParqueoId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<LprCamera>(e =>
        {
            e.ToTable("Cameras");
            e.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
            e.Property(x => x.Url).HasMaxLength(500);
            e.Property(x => x.RtspUrl).HasMaxLength(500);
            e.Property(x => x.Ubicacion).HasMaxLength(120).IsRequired();
            e.Property(x => x.Tipo).HasConversion<int>();
            e.Property(x => x.Estado).HasConversion<int>();
            e.Property(x => x.ModoOperacion).HasConversion<int>();
        });

        builder.Entity<PlateDetection>(e =>
        {
            e.ToTable("PlateDetections");
            e.Property(x => x.PlacaDetectada).HasMaxLength(10).IsRequired();
            e.Property(x => x.Confianza).HasPrecision(5, 4);
            e.Property(x => x.TipoOperacion).HasConversion<int>();
            e.Property(x => x.Mensaje).HasMaxLength(500);
            e.HasOne(x => x.Camera).WithMany(c => c.Detecciones).HasForeignKey(x => x.CameraId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Vehiculo).WithMany().HasForeignKey(x => x.VehiculoId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Parqueo).WithMany().HasForeignKey(x => x.ParqueoId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.Fecha);
            e.HasIndex(x => x.PlacaDetectada);
        });

        builder.Entity<PlateImage>(e =>
        {
            e.ToTable("PlateImages");
            e.Property(x => x.RutaImagen).HasMaxLength(300).IsRequired();
            e.Property(x => x.RutaRecorte).HasMaxLength(300);
            e.HasOne(x => x.Deteccion).WithMany(d => d.Imagenes).HasForeignKey(x => x.PlateDetectionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LprLog>(e =>
        {
            e.ToTable("LprLogs");
            e.Property(x => x.Mensaje).HasMaxLength(300).IsRequired();
            e.Property(x => x.Detalle).HasMaxLength(2000);
            e.Property(x => x.Nivel).HasConversion<int>();
            e.HasOne(x => x.Deteccion).WithMany(d => d.Logs).HasForeignKey(x => x.PlateDetectionId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Camera).WithMany().HasForeignKey(x => x.CameraId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}

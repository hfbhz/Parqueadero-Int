using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Interfaces;
using ParqueaderoInteligente.Infrastructure.Data;

namespace ParqueaderoInteligente.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(AppDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FindAsync([id], cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().Where(predicate).ToListAsync(cancellationToken);
    }

    public virtual async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await DbSet.AddAsync(entity, cancellationToken);
        return entity;
    }

    public virtual Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        DbSet.Update(entity);
        return Task.CompletedTask;
    }

    public virtual Task DeleteAsync(T entity, CancellationToken cancellationToken = default)
    {
        DbSet.Remove(entity);
        return Task.CompletedTask;
    }

    public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        return predicate == null
            ? await DbSet.CountAsync(cancellationToken)
            : await DbSet.CountAsync(predicate, cancellationToken);
    }
}

public class EspacioRepository : Repository<Espacio>, IEspacioRepository
{
    public EspacioRepository(AppDbContext context) : base(context) { }

    public async Task<Espacio?> GetLibreAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Espacios
            .Where(e => e.Activo && e.Estado == EstadoEspacio.Libre)
            .OrderBy(e => e.Numero)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Espacio>> GetActivosAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Espacios.AsNoTracking().Where(e => e.Activo).OrderBy(e => e.Numero).ToListAsync(cancellationToken);
    }
}

public class ParqueoRepository : Repository<Parqueo>, IParqueoRepository
{
    public ParqueoRepository(AppDbContext context) : base(context) { }

    public async Task<Parqueo?> GetActivoPorEspacioAsync(int espacioId, CancellationToken cancellationToken = default)
    {
        return await Context.Parqueos
            .Include(p => p.Vehiculo)
            .Include(p => p.Espacio)
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.EspacioId == espacioId && p.Activo, cancellationToken);
    }

    public async Task<IReadOnlyList<Parqueo>> GetRecientesAsync(int cantidad, CancellationToken cancellationToken = default)
    {
        return await Context.Parqueos
            .AsNoTracking()
            .Include(p => p.Vehiculo)
            .Include(p => p.Espacio)
            .Include(p => p.Usuario)
            .OrderByDescending(p => p.Entrada)
            .Take(cantidad)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetIngresosDelDiaAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateTime.UtcNow.Date;
        return await Context.Parqueos
            .Where(p => p.Salida.HasValue && p.Salida.Value.Date == hoy)
            .SumAsync(p => p.ValorTotal, cancellationToken);
    }
}

public class ReservaRepository : Repository<Reserva>, IReservaRepository
{
    public ReservaRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Reserva>> GetActivasAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Reservas
            .AsNoTracking()
            .Include(r => r.Espacio)
            .Include(r => r.Vehiculo)
            .Include(r => r.Usuario)
            .Where(r => r.Estado == EstadoReserva.Activa)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Reserva>> GetExpiradasAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await Context.Reservas
            .Include(r => r.Espacio)
            .Where(r => r.Estado == EstadoReserva.Activa && r.FechaLimite < now)
            .ToListAsync(cancellationToken);
    }
}

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        Espacios = new EspacioRepository(context);
        Parqueos = new ParqueoRepository(context);
        Reservas = new ReservaRepository(context);
        Vehiculos = new Repository<Vehiculo>(context);
        Tarifas = new Repository<Tarifa>(context);
        TiposMembresia = new Repository<TipoMembresia>(context);
        Membresias = new Repository<Membresia>(context);
        Pagos = new Repository<Pago>(context);
        Facturas = new Repository<Factura>(context);
        ServiciosLavado = new Repository<ServicioLavado>(context);
        Lavados = new Repository<Lavado>(context);
        HistorialAccesos = new Repository<HistorialAcceso>(context);
        Notificaciones = new Repository<Notificacion>(context);
        CapturasPlaca = new Repository<CapturaPlaca>(context);
    }

    public IEspacioRepository Espacios { get; }
    public IParqueoRepository Parqueos { get; }
    public IReservaRepository Reservas { get; }
    public IRepository<Vehiculo> Vehiculos { get; }
    public IRepository<Tarifa> Tarifas { get; }
    public IRepository<TipoMembresia> TiposMembresia { get; }
    public IRepository<Membresia> Membresias { get; }
    public IRepository<Pago> Pagos { get; }
    public IRepository<Factura> Facturas { get; }
    public IRepository<ServicioLavado> ServiciosLavado { get; }
    public IRepository<Lavado> Lavados { get; }
    public IRepository<HistorialAcceso> HistorialAccesos { get; }
    public IRepository<Notificacion> Notificaciones { get; }
    public IRepository<CapturaPlaca> CapturasPlaca { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);
}

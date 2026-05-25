using System.Linq.Expressions;
using ParqueaderoInteligente.Domain.Entities;

namespace ParqueaderoInteligente.Domain.Interfaces;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(T entity, CancellationToken cancellationToken = default);
    Task DeleteAsync(T entity, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);
}

public interface IEspacioRepository : IRepository<Espacio>
{
    Task<Espacio?> GetLibreAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Espacio>> GetActivosAsync(CancellationToken cancellationToken = default);
}

public interface IParqueoRepository : IRepository<Parqueo>
{
    Task<Parqueo?> GetActivoPorEspacioAsync(int espacioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Parqueo>> GetRecientesAsync(int cantidad, CancellationToken cancellationToken = default);
    Task<decimal> GetIngresosDelDiaAsync(CancellationToken cancellationToken = default);
}

public interface IReservaRepository : IRepository<Reserva>
{
    Task<IReadOnlyList<Reserva>> GetActivasAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Reserva>> GetExpiradasAsync(CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    IEspacioRepository Espacios { get; }
    IParqueoRepository Parqueos { get; }
    IReservaRepository Reservas { get; }
    IRepository<Vehiculo> Vehiculos { get; }
    IRepository<Tarifa> Tarifas { get; }
    IRepository<TipoMembresia> TiposMembresia { get; }
    IRepository<Membresia> Membresias { get; }
    IRepository<Pago> Pagos { get; }
    IRepository<Factura> Facturas { get; }
    IRepository<ServicioLavado> ServiciosLavado { get; }
    IRepository<Lavado> Lavados { get; }
    IRepository<HistorialAcceso> HistorialAccesos { get; }
    IRepository<Notificacion> Notificaciones { get; }
    IRepository<CapturaPlaca> CapturasPlaca { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

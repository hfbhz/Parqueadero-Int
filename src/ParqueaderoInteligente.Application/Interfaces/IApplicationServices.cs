using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OcupacionHoraDto>> GetOcupacionPorHoraAsync(DateOnly fecha, CancellationToken cancellationToken = default);
    Task<IngresosSerieDto> GetIngresosSerieAsync(string periodo, CancellationToken cancellationToken = default);
    Task<PublicDisplayDto> GetPublicDisplayAsync(CancellationToken cancellationToken = default);
}

public interface IEspacioService
{
    Task<IReadOnlyList<EspacioDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EspacioDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EspacioDetalleMapaDto?> GetDetalleMapaAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EspacioCupoOpcionDto>> GetCuposLibresAsync(int? excluirEspacioId = null, CancellationToken cancellationToken = default);
    Task<EspacioTrasladoResultDto> TrasladarVehiculoAsync(EspacioTrasladoDto dto, CancellationToken cancellationToken = default);
    Task<EspacioDto> CreateAsync(EspacioFormViewModel model, CancellationToken cancellationToken = default);
    Task<EspacioDto> CreateFromMapaAsync(EspacioMapaCreateDto dto, CancellationToken cancellationToken = default);
    Task UpdateAsync(EspacioFormViewModel model, CancellationToken cancellationToken = default);
    Task UpdatePosicionAsync(EspacioUpdateDto dto, CancellationToken cancellationToken = default);
    Task UpdateEstadoAsync(EspacioEstadoDto dto, CancellationToken cancellationToken = default);
    Task<EspacioDto> UpdateFromMapaAsync(EspacioMapaSalvarDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EspacioDto>> RenumerarActivosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EspacioDto>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IMapaLayoutService
{
    Task<IReadOnlyList<ElementoMapaDto>> GetElementosAsync(CancellationToken cancellationToken = default);
    Task<ElementoMapaDto> CreateElementoAsync(ElementoMapaCreateDto dto, CancellationToken cancellationToken = default);
    Task UpdateElementoAsync(ElementoMapaUpdateDto dto, CancellationToken cancellationToken = default);
    Task DeleteElementoAsync(int id, CancellationToken cancellationToken = default);
}

public interface IParqueoService
{
    Task<IReadOnlyList<ParqueoDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParqueoDto>> BuscarPorPlacaAsync(string placa, CancellationToken cancellationToken = default);
    Task<ParqueoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ParqueoSalidaDetalleDto?> GetSalidaDetalleAsync(int parqueoId, CancellationToken cancellationToken = default);
    Task<ParqueoSalidaDetalleDto?> GetParqueoResumenAsync(int parqueoId, CancellationToken cancellationToken = default);
    Task<string?> GetFacturaPdfUrlPorParqueoAsync(int parqueoId, CancellationToken cancellationToken = default);
    Task<ParqueoDto> RegistrarEntradaAsync(EntradaParqueoViewModel model, string? usuarioId, CancellationToken cancellationToken = default);
    Task<ParqueoDto> RegistrarSalidaAsync(SalidaParqueoViewModel model, CancellationToken cancellationToken = default);
    Task<ParqueoDto?> GetActivoPorPlacaAsync(string placa, CancellationToken cancellationToken = default);
    Task<SalidaParqueoPreviewDto?> PreviewSalidaPorPlacaAsync(string placa, CancellationToken cancellationToken = default);
    Task<ParqueoDto> RegistrarSalidaPorPlacaAsync(string placa, MetodoPago metodo, bool confirmarPago = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParqueoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParqueoValorActivoDto>> GetValoresActivosAsync(IReadOnlyList<int>? parqueoIds = null, CancellationToken cancellationToken = default);
}

public interface IReservaService
{
    Task<IReadOnlyList<ReservaDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ReservaDto> CrearAsync(ReservaFormViewModel model, string usuarioId, CancellationToken cancellationToken = default);
    Task CancelarAsync(int id, CancellationToken cancellationToken = default);
    Task ExpirarReservasAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReservaDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
}

public interface IMembresiaService
{
    Task<IReadOnlyList<MembresiaDto>> GetAllAsync(string? busqueda = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetUsuarioIdsConMembresiaActivaAsync(CancellationToken cancellationToken = default);
    Task<MembresiaDto?> GetActivaByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<MembresiaDto> CrearAsync(MembresiaFormViewModel model, CancellationToken cancellationToken = default);
    Task<RenovacionMembresiaResultado> RenovarConPagoAsync(
        string usuarioId,
        int mesesAdicionales,
        MetodoPago metodoPago,
        CancellationToken cancellationToken = default);
    Task<MembresiaDto> ConfirmarRenovacionEfectivoAsync(int pagoId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PagoDto>> ListarRenovacionesPendientesEfectivoAsync(CancellationToken cancellationToken = default);
    Task<PagoDto?> GetRenovacionPendientePorUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MembresiaRenovacionMovimientoDto>> ListarHistorialRenovacionesAsync(
        int membresiaId,
        CancellationToken cancellationToken = default);
    Task<MembresiaDto> EstablecerRenovacionAutomaticaAsync(string usuarioId, bool activa, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TipoMembresiaResumenDto>> ListarTiposActivosAsync(CancellationToken cancellationToken = default);
    Task<bool> TieneLavadoGratisAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<byte[]> GenerarQrAsync(int membresiaId, CancellationToken cancellationToken = default);
    Task NotificarVencimientosAsync(CancellationToken cancellationToken = default);
}

public interface ILavadoService
{
    Task<IReadOnlyList<LavadoDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LavadoDto> SolicitarAsync(LavadoFormViewModel model, string usuarioId, CancellationToken cancellationToken = default);
    Task CambiarEstadoAsync(int id, EstadoLavado estado, string? empleadoId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LavadoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
}

public interface IPagoService
{
    Task<IReadOnlyList<PagoDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PagoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<PagoDto> RegistrarPagoAsync(
        decimal monto,
        MetodoPago metodo,
        string usuarioId,
        string? referencia,
        string? descripcion,
        bool confirmado = true,
        int? membresiaRenovacionId = null,
        int? membresiaRenovacionMeses = null,
        CancellationToken cancellationToken = default);
    Task<byte[]> GenerarFacturaPdfAsync(int facturaId, CancellationToken cancellationToken = default);
    Task<string?> GetFacturaPdfUrlAsync(int pagoId, CancellationToken cancellationToken = default);
    Task<string?> GetFacturaPdfUrlParaUsuarioAsync(int pagoId, string usuarioId, CancellationToken cancellationToken = default);
}

public interface IUsuarioService
{
    Task<IReadOnlyList<UsuarioDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UsuarioDto>> ListarPorLlegadaAsync(string? busqueda, bool descendente = false, CancellationToken cancellationToken = default);
    Task<UsuarioDto?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<UsuarioDto> CreateAsync(UsuarioFormViewModel model, CancellationToken cancellationToken = default);
    Task UpdateAsync(UsuarioFormViewModel model, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public interface IVehiculoService
{
    Task<IReadOnlyList<VehiculoDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VehiculoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<VehiculoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<VehiculoDto?> GetByPlacaAsync(string placa, CancellationToken cancellationToken = default);
    Task<VehiculoDto> CreateAsync(VehiculoFormViewModel model, CancellationToken cancellationToken = default);
    Task UpdateAsync(VehiculoFormViewModel model, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface ITarifaService
{
    Task<IReadOnlyList<TarifaDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TarifaDto> CreateAsync(TarifaFormViewModel model, CancellationToken cancellationToken = default);
    Task UpdateAsync(TarifaFormViewModel model, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<decimal> CalcularTarifaAsync(TipoVehiculo tipo, int minutos, string? usuarioId, CancellationToken cancellationToken = default);
    Task<TarifaDesgloseDto> CalcularDesgloseAsync(TipoVehiculo tipo, int minutos, string? usuarioId, CancellationToken cancellationToken = default);
}

public interface INotificacionService
{
    Task<IReadOnlyList<NotificacionDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task CrearAsync(string usuarioId, string titulo, string mensaje, TipoNotificacion tipo, CancellationToken cancellationToken = default);
    Task MarcarLeidaAsync(int id, CancellationToken cancellationToken = default);
}

public interface IEmailService
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}

public interface IFacturaPdfService
{
    Task<string> GenerarAsync(int facturaId, CancellationToken cancellationToken = default);
}

public interface IPlateRecognitionService
{
    Task<CapturaPlacaDto> ProcesarCapturaAsync(Stream imagen, TipoCaptura tipo, string? placaManual, decimal? confianzaOcr = null, CancellationToken cancellationToken = default);
}

public interface ICapturaPlacaService
{
    Task<IReadOnlyList<CapturaPlacaDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CapturaPlacaDto> RegistrarAsync(CapturaPlacaFormViewModel model, Stream? imagen, CancellationToken cancellationToken = default);
    Task<PlateConsultaDto?> ConsultarPlacaAsync(string placa, CancellationToken cancellationToken = default);
    Task<PlateScanResultDto> ProcesarCapturaYAccesoAsync(CapturaPlacaFormViewModel model, Stream? imagen, string? operadorId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IHistorialAccesoService
{
    Task RegistrarAsync(string? usuarioId, string? ip, string? userAgent, bool exito, string? detalle, CancellationToken cancellationToken = default);
}

public interface IParkingNotificationHub
{
    Task NotifyEspacioActualizadoAsync(EspacioDto espacio, CancellationToken cancellationToken = default);
    Task NotifyDashboardActualizadoAsync(CancellationToken cancellationToken = default);
    Task NotifyParqueoRegistradoAsync(ParqueoDto parqueo, CancellationToken cancellationToken = default);
}

public interface INotificationHubService
{
    Task NotifyUserAsync(string userId, NotificacionDto notificacion, CancellationToken cancellationToken = default);
}

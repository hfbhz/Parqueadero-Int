using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.DTOs;

public record DashboardDto(
    int CuposLibres,
    int CuposOcupados,
    int ReservasActivas,
    int LavadosPendientes,
    int VehiculosActivos,
    decimal IngresosDiarios,
    int TotalEspacios,
    IReadOnlyList<ParqueoRecienteDto> HistorialReciente,
    IReadOnlyList<OcupacionHoraDto> OcupacionPorHora);

public record ParqueoRecienteDto(
    int Id,
    string Placa,
    string Espacio,
    DateTime Entrada,
    DateTime? Salida,
    decimal Valor,
    bool Activo,
    int EspacioId);
public record OcupacionHoraDto(
    int Hora,
    int Entradas,
    int Salidas,
    int VehiculosEnParqueo,
    int Capacidad);
public record IngresoPeriodoDto(string Etiqueta, decimal Monto);
public record IngresosSerieDto(
    string Periodo,
    string Titulo,
    string Subtitulo,
    decimal Total,
    IReadOnlyList<IngresoPeriodoDto> Puntos);

public record EspacioDto(
    int Id, string Numero, int PosicionX, int PosicionY, int Ancho, int Alto, int Rotacion,
    EstadoEspacio Estado, bool Activo, string? PlacaActual, int? MinutosOcupado);

public record EspacioDetalleMapaDto(
    int Id,
    string Numero,
    EstadoEspacio Estado,
    int Rotacion,
    EspacioVehiculoDetalleDto? Vehiculo);

public record EspacioVehiculoDetalleDto(
    int? ParqueoId,
    int? ReservaId,
    string Placa,
    string Marca,
    string Modelo,
    string Color,
    string TipoVehiculo,
    string ClienteNombre,
    string TipoCliente,
    bool MembresiaActiva,
    string? TipoMembresia,
    string? MembresiaVencimiento,
    string? EntradaTexto,
    int? MinutosEstadia,
    string? TiempoEstadia,
    decimal? MontoEstimado,
    bool RequierePago,
    string? ImagenPlacaUrl,
    string? ImagenRecorteUrl,
    decimal? ConfianzaPlaca,
    string? ReservaHasta,
    string? LavadoServicio,
    string? Mensaje,
    TarifaDesgloseDto? DesgloseTarifa = null);

public record TarifaDesgloseLineaDto(string Concepto, string Detalle, decimal Monto);

public record TarifaDesgloseDto(
    decimal Total,
    bool MembresiaActiva,
    bool MinimoAplicado,
    int MinutosEstadia,
    int HorasCobradas,
    decimal PrecioHora,
    decimal PrecioMinimo,
    string TipoVehiculo,
    IReadOnlyList<TarifaDesgloseLineaDto> Lineas,
    string? Nota = null);

public record EspacioUpdateDto(int Id, int PosicionX, int PosicionY, int Ancho, int Alto, int Rotacion = 0);
public record EspacioEstadoDto(int Id, EstadoEspacio Estado);

public record EspacioMapaSalvarDto(int Id, EstadoEspacio Estado, string Numero, int Rotacion = 0);

public record EspacioTrasladoDto(int EspacioOrigenId, int EspacioDestinoId);

public record EspacioTrasladoResultDto(EspacioDto Origen, EspacioDto Destino, string Mensaje);

public record EspacioCupoOpcionDto(int Id, string Numero);

public record EspacioMapaCreateDto(
    string? Numero,
    int PosicionX,
    int PosicionY,
    int Ancho = 100,
    int Alto = 60,
    int Rotacion = 0);

public record ElementoMapaDto(
    int Id,
    TipoElementoMapa Tipo,
    string Etiqueta,
    int PosicionX,
    int PosicionY,
    int Ancho,
    int Alto,
    int Capa);

public record ElementoMapaCreateDto(
    TipoElementoMapa Tipo,
    string? Etiqueta,
    int PosicionX,
    int PosicionY,
    int? Ancho = null,
    int? Alto = null);
public record ElementoMapaUpdateDto(int Id, int PosicionX, int PosicionY, int Ancho, int Alto, string? Etiqueta);

public record VehiculoDto(int Id, string Placa, string Marca, string Modelo, string Color, TipoVehiculo Tipo, string UsuarioId, string? UsuarioNombre, string? FotoUrl = null);
public record SalidaParqueoPreviewDto(
    int ParqueoId,
    decimal Monto,
    bool MembresiaActiva,
    bool RequierePago,
    int MinutosEstadia);

public record ParqueoSalidaDetalleDto(
    int ParqueoId,
    int EspacioId,
    string Espacio,
    string Placa,
    string Marca,
    string Modelo,
    string Color,
    string TipoVehiculo,
    string ClienteNombre,
    string TipoCliente,
    bool MembresiaActiva,
    string? TipoMembresia,
    string? MembresiaVencimiento,
    string EntradaTexto,
    int MinutosEstadia,
    string TiempoEstadia,
    decimal Monto,
    bool RequierePago,
    string? ImagenPlacaUrl,
    string? ImagenRecorteUrl,
    TarifaDesgloseDto Desglose,
    string? SalidaTexto = null,
    bool Cerrado = false);

public record ParqueoDto(
    int Id,
    DateTime Entrada,
    DateTime? Salida,
    int? TiempoTotalMinutos,
    decimal ValorTotal,
    bool Activo,
    string Placa,
    string Espacio,
    string UsuarioNombre,
    int EspacioId = 0,
    string? ImagenPlacaUrl = null,
    string? ImagenRecorteUrl = null,
    int? FacturaId = null,
    string? FacturaNumero = null,
    string? FacturaPdfUrl = null,
    bool ValorEnVivo = false);

public record ParqueoValorActivoDto(int Id, decimal Valor, int MinutosEstadia, bool SinCargo);
public record ReservaDto(int Id, DateTime Inicio, DateTime Fin, DateTime FechaLimite, EstadoReserva Estado, string Espacio, string Placa, string UsuarioNombre);
public record MembresiaDto(
    int Id,
    string Tipo,
    DateTime Inicio,
    DateTime Fin,
    bool Activa,
    string QrCode,
    string UsuarioNombre,
    int DuracionMeses = 0,
    bool LavadoGratisIncluido = true,
    string UsuarioId = "",
    string PlacasTexto = "N/A",
    string UsuarioDocumento = "",
    string? UsuarioEmail = null,
    string? UsuarioTelefono = null,
    int TipoMembresiaId = 0,
    bool RenovacionAutomatica = false,
    string TipoDescripcion = "",
    decimal PrecioPlan = 0);

public record TipoMembresiaResumenDto(
    int Id,
    string Nombre,
    string Descripcion,
    decimal Precio,
    int DuracionMeses,
    bool LavadoGratisIncluido);
public record PagoDto(
    int Id,
    decimal Monto,
    MetodoPago Metodo,
    DateTime Fecha,
    string? Referencia,
    string? Descripcion,
    string UsuarioNombre,
    int? FacturaId = null,
    string? FacturaNumero = null,
    string? FacturaPdfUrl = null,
    int? ParqueoId = null,
    bool Confirmado = true,
    int? MembresiaRenovacionId = null,
    int? MembresiaRenovacionMeses = null,
    string UsuarioId = "");
public record LavadoDto(int Id, string Servicio, string Placa, EstadoLavado Estado, int ColaPosicion, decimal Precio, string? EmpleadoNombre, DateTime FechaSolicitud);
public record NotificacionDto(int Id, string Titulo, string Mensaje, TipoNotificacion Tipo, bool Leida, DateTime Fecha);
public record TarifaDto(int Id, TipoVehiculo TipoVehiculo, decimal PrecioHora, decimal PrecioMinimo, bool Activa);
public record UsuarioDto(
    string Id,
    string Nombre,
    string Documento,
    string Email,
    string? Telefono,
    string? Direccion,
    string? FotoUrl,
    DateTime FechaRegistro,
    bool Activo,
    IReadOnlyList<string> Roles);
public record PublicDisplayDto(
    int Disponibles,
    int Ocupados,
    int Reservados,
    int EnLavado,
    int EnMantenimiento,
    int Total,
    IReadOnlyList<EspacioDto> EspaciosMapa,
    IReadOnlyList<ElementoMapaDto> ElementosMapa,
    IReadOnlyList<TarifaDto> Tarifas);
public record CapturaPlacaDto(int Id, string ImagenUrl, string? PlacaDetectada, decimal Confianza, TipoCaptura TipoCaptura, bool Procesada, DateTime Fecha, int? ParqueoId = null);

public record PlateConsultaDto(
    string Placa,
    bool VehiculoRegistrado,
    bool UsuarioActivo,
    string? UsuarioNombre,
    string? VehiculoDescripcion,
    bool ParqueoActivo,
    int? ParqueoId,
    string? EspacioActual,
    DateTime? EntradaParqueo,
    bool MembresiaActiva,
    string? TipoMembresia,
    DateTime? MembresiaVencimiento,
    bool EsUsuarioOcasional);

public record PlateScanResultDto(
    bool Exito,
    string Mensaje,
    CapturaPlacaDto? Captura,
    PlateConsultaDto? Consulta,
    ParqueoDto? Parqueo);

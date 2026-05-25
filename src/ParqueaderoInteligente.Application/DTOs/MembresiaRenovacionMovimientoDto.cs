using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.DTOs;

/// <summary>Movimiento de pago asociado a renovación de membresía (historial).</summary>
public record MembresiaRenovacionMovimientoDto(
    int PagoId,
    DateTime Fecha,
    int Meses,
    decimal Monto,
    MetodoPago Metodo,
    bool Confirmado,
    string? Referencia,
    string Estado,
    string PlanInicial,
    int? FacturaId = null,
    string? FacturaNumero = null,
    string? FacturaPdfUrl = null);

using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.DTOs;

public record RenovacionMembresiaResultado(
    bool Completada,
    bool PendienteTaquilla,
    int PagoId,
    decimal Monto,
    int Meses,
    MetodoPago Metodo,
    DateTime? NuevaFechaFinUtc,
    string MensajeCliente);
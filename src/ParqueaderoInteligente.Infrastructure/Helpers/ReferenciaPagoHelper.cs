using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Domain.Entities;

namespace ParqueaderoInteligente.Infrastructure.Helpers;

internal static class ReferenciaPagoHelper
{
    public static async Task<string> GenerarUnicaAsync(IQueryable<Pago> pagos, CancellationToken cancellationToken = default)
    {
        for (var intento = 0; intento < 30; intento++)
        {
            var codigo = "PI-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            if (!await pagos.AnyAsync(p => p.Referencia == codigo, cancellationToken))
                return codigo;
        }

        throw new InvalidOperationException("No se pudo generar una referencia de pago única.");
    }
}

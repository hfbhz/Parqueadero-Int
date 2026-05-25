using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Infrastructure.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ParqueaderoInteligente.Infrastructure.Services;

public class FacturaPdfService : IFacturaPdfService
{
    private const string EmpresaNombre = "Parqueadero Inteligente";
    private const string EmpresaNit = "900.000.000-1";
    private const string EmpresaDireccion = "Calle 123 #45-67 · Bogotá, Colombia";
    private const string EmpresaContacto = "contacto@parqueaderointeligente.com · (601) 123 4567";

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public FacturaPdfService(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<string> GenerarAsync(int facturaId, CancellationToken cancellationToken = default)
    {
        var factura = await CargarFacturaAsync(facturaId, cancellationToken)
            ?? throw new InvalidOperationException("Factura no encontrada");

        var dir = Path.Combine(_env.WebRootPath, "facturas");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"{factura.Numero}.pdf");

        var modelo = ConstruirModelo(factura);
        Document.Create(doc => ComponerDocumento(doc, modelo)).GeneratePdf(path);

        factura.PdfUrl = $"/facturas/{factura.Numero}.pdf";
        await _context.SaveChangesAsync(cancellationToken);
        return path;
    }

    private async Task<Factura?> CargarFacturaAsync(int facturaId, CancellationToken cancellationToken) =>
        await _context.Facturas
            .Include(f => f.Pago).ThenInclude(p => p!.Usuario)
            .Include(f => f.Parqueo).ThenInclude(p => p!.Espacio)
            .Include(f => f.Parqueo).ThenInclude(p => p!.Vehiculo)
            .Include(f => f.Membresia).ThenInclude(m => m!.TipoMembresia)
            .Include(f => f.Lavado).ThenInclude(l => l!.ServicioLavado)
            .Include(f => f.Lavado).ThenInclude(l => l!.Vehiculo)
            .FirstOrDefaultAsync(f => f.Id == facturaId, cancellationToken);

    private static FacturaPdfModelo ConstruirModelo(Factura factura)
    {
        var pago = factura.Pago;
        var usuario = pago?.Usuario;
        var lineas = ConstruirLineas(factura, pago);
        var tipoServicio = DeterminarTipoServicio(factura, pago);
        var (planInicialNombre, planInicialMeses) = ObtenerPlanInicial(factura);

        return new FacturaPdfModelo(
            factura.Numero,
            AppTime.FormatDateTime(factura.FechaEmision),
            tipoServicio,
            usuario?.Nombre ?? "—",
            usuario?.Documento ?? "—",
            usuario?.Email ?? "—",
            usuario?.Telefono ?? "—",
            planInicialNombre,
            planInicialMeses,
            pago?.Referencia ?? "—",
            pago != null ? AppTime.FormatDateTime(pago.Fecha) : "—",
            MetodoPagoTexto(pago?.Metodo),
            EstadoPagoTexto(pago),
            pago?.Descripcion ?? tipoServicio,
            pago?.Id.ToString("D5") ?? "—",
            lineas,
            factura.Subtotal,
            factura.Total,
            NotasPie(factura, pago));
    }

    private static (string Nombre, int Meses) ObtenerPlanInicial(Factura factura) =>
        (
            factura.Membresia?.TipoMembresia?.Nombre ?? "—",
            factura.Membresia?.TipoMembresia?.DuracionMeses ?? 0);

    private static string DeterminarTipoServicio(Factura factura, Pago? pago)
    {
        if (factura.ParqueoId.HasValue) return "Parqueo de vehículo";
        if (factura.LavadoId.HasValue) return "Servicio de lavado";
        if (pago?.MembresiaRenovacionId != null) return "Renovación de membresía";
        if (factura.MembresiaId.HasValue) return "Membresía";
        return "Servicio del parqueadero";
    }

    private static List<FacturaPdfLinea> ConstruirLineas(Factura factura, Pago? pago)
    {
        if (factura.Parqueo is { } parqueo)
        {
            var placa = parqueo.Vehiculo?.Placa ?? "—";
            var espacio = parqueo.Espacio?.Numero ?? "—";
            var minutos = parqueo.TiempoTotalMinutos ?? 0;
            var detalle = $"Placa {placa} · Espacio {espacio}";
            if (parqueo.Entrada != default)
                detalle += $" · Entrada {AppTime.FormatDateTime(parqueo.Entrada)}";
            if (parqueo.Salida.HasValue)
                detalle += $" · Salida {AppTime.FormatDateTime(parqueo.Salida.Value)}";
            if (minutos > 0)
                detalle += $" · {minutos} min";

            return
            [
                new("Parqueo de vehículo", detalle, 1, factura.Total, factura.Total)
            ];
        }

        if (factura.Lavado is { } lavado)
        {
            var placa = lavado.Vehiculo?.Placa ?? "—";
            var servicio = lavado.ServicioLavado?.Nombre ?? "Lavado";
            var detalle = $"Placa {placa} · {servicio}";
            if (lavado.Fin.HasValue)
                detalle += $" · {AppTime.FormatDateTime(lavado.Fin.Value)}";

            return
            [
                new(servicio, detalle, 1, lavado.Precio > 0 ? lavado.Precio : factura.Total, factura.Total)
            ];
        }

        if (pago?.MembresiaRenovacionId != null
            && pago.MembresiaRenovacionMeses is int mesesRenovacion
            && mesesRenovacion > 0)
        {
            var (planNombre, planMeses) = ObtenerPlanInicial(factura);
            var precioUnit = factura.Total / mesesRenovacion;
            var detallePlan = planNombre != "—"
                ? $"Plan inicial contratado: {planNombre} ({Math.Max(1, planMeses)} mes/es)"
                : "Plan inicial contratado";
            return
            [
                new(
                    $"Renovación · {planNombre}",
                    $"{detallePlan} · {mesesRenovacion} mes(es) adicionales · Ref. {pago.Referencia ?? "—"}",
                    mesesRenovacion,
                    precioUnit,
                    factura.Total)
            ];
        }

        if (factura.Membresia is { } membresia)
        {
            var plan = membresia.TipoMembresia?.Nombre ?? "Membresía";
            var meses = membresia.TipoMembresia?.DuracionMeses ?? 1;
            return
            [
                new(
                    $"Membresía {plan}",
                    $"Vigencia desde {AppTime.FormatDateTime(membresia.Inicio)} hasta {AppTime.FormatDateTime(membresia.Fin)}",
                    Math.Max(1, meses),
                    meses > 0 ? factura.Total / meses : factura.Total,
                    factura.Total)
            ];
        }

        return
        [
            new(
                pago?.Descripcion ?? "Servicio",
                pago?.Referencia != null ? $"Ref. {pago.Referencia}" : "—",
                1,
                factura.Total,
                factura.Total)
        ];
    }

    private static string NotasPie(Factura factura, Pago? pago)
    {
        var notas = new List<string>
        {
            "Documento generado electrónicamente por Parqueadero Inteligente.",
            "Conserve este comprobante para sus registros o reclamaciones."
        };

        if (pago?.Metodo == MetodoPago.Efectivo && pago.Confirmado == false)
            notas.Add("Pago en efectivo pendiente de confirmación en taquilla.");

        if (pago?.Metodo is MetodoPago.Tarjeta or MetodoPago.Nequi)
            notas.Add($"El monto fue procesado mediante {MetodoPagoTexto(pago.Metodo)}.");

        if (factura.ParqueoId.HasValue)
            notas.Add("Tarifa calculada según tiempo de estadía y tipo de vehículo.");

        return string.Join(" ", notas);
    }

    private static string MetodoPagoTexto(MetodoPago? metodo) => metodo switch
    {
        MetodoPago.Efectivo => "Efectivo",
        MetodoPago.Tarjeta => "Tarjeta",
        MetodoPago.Nequi => "Nequi",
        MetodoPago.Daviplata => "Daviplata",
        _ => "—"
    };

    private static string EstadoPagoTexto(Pago? pago)
    {
        if (pago == null) return "—";
        return pago.Confirmado ? "Confirmado" : "Pendiente de confirmación";
    }

    private static void ComponerDocumento(IDocumentContainer doc, FacturaPdfModelo m)
    {
        doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));

            page.Header().Element(c => Encabezado(c, m));
            page.Content().PaddingVertical(16).Element(c => Cuerpo(c, m));
            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Página ");
                text.CurrentPageNumber();
                text.Span(" de ");
                text.TotalPages();
            });
        });
    }

    private static void Encabezado(IContainer container, FacturaPdfModelo m)
    {
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text(EmpresaNombre).FontSize(18).Bold().FontColor(Colors.Blue.Darken2);
                    left.Item().Text($"NIT {EmpresaNit}").FontSize(9).FontColor(Colors.Grey.Darken1);
                    left.Item().Text(EmpresaDireccion).FontSize(9);
                    left.Item().Text(EmpresaContacto).FontSize(9);
                });

                row.ConstantItem(200).Background(Colors.Blue.Lighten5).Padding(12).Column(right =>
                {
                    right.Item().Text("COMPROBANTE DE PAGO").FontSize(11).Bold().FontColor(Colors.Blue.Darken2);
                    right.Item().PaddingTop(4).Text($"No. {m.Numero}").FontSize(13).Bold();
                    right.Item().Text($"Emisión: {m.FechaEmision}").FontSize(9);
                    right.Item().Text($"Tipo: {m.TipoServicio}").FontSize(9);
                });
            });

            col.Item().PaddingTop(12).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
        });
    }

    private static void Cuerpo(IContainer container, FacturaPdfModelo m)
    {
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Element(c => BloqueInfo(c, "Cliente", new (string, string)[]
                {
                    ("Nombre", m.ClienteNombre),
                    ("Documento", m.ClienteDocumento),
                    ("Correo", m.ClienteEmail),
                    ("Teléfono", m.ClienteTelefono)
                }));

                row.RelativeItem().Element(c => BloqueInfo(c, "Información del pago", CamposPago(m)));
            });

            if (m.PlanInicialNombre != "—")
            {
                col.Item().PaddingTop(10).Element(c => BloqueInfo(c, "Membresía", new (string, string)[]
                {
                    ("Plan inicial contratado", FormatearPlanInicial(m.PlanInicialNombre, m.PlanInicialMeses))
                }));
            }

            col.Item().PaddingTop(14).Text("Detalle").FontSize(11).Bold();
            col.Item().PaddingTop(6).Element(c => TablaLineas(c, m));

            col.Item().PaddingTop(12).AlignRight().Width(220).Element(c => Totales(c, m));

            if (!string.IsNullOrWhiteSpace(m.DescripcionPago))
            {
                col.Item().PaddingTop(14).Background(Colors.Grey.Lighten4).Padding(10).Column(nota =>
                {
                    nota.Item().Text("Concepto").Bold().FontSize(9);
                    nota.Item().Text(m.DescripcionPago).FontSize(9);
                });
            }

            col.Item().PaddingTop(14).Text(m.NotasPie).FontSize(8).FontColor(Colors.Grey.Darken1).Italic();
        });
    }

    private static (string Etiqueta, string Valor)[] CamposPago(FacturaPdfModelo m) =>
    [
        ("ID pago", m.PagoId),
        ("Referencia", m.Referencia),
        ("Fecha pago", m.FechaPago),
        ("Método", m.MetodoPago),
        ("Estado", m.EstadoPago)
    ];

    private static string FormatearPlanInicial(string nombre, int meses) =>
        meses > 0 ? $"{nombre} ({meses} mes/es)" : nombre;

    private static void BloqueInfo(IContainer container, string titulo, (string Etiqueta, string Valor)[] campos)
    {
        container.Padding(10).Border(1).BorderColor(Colors.Grey.Lighten2).Column(col =>
        {
            col.Item().Text(titulo).Bold().FontSize(10).FontColor(Colors.Blue.Darken2);
            col.Item().PaddingTop(6).Column(rows =>
            {
                foreach (var (etiqueta, valor) in campos)
                {
                    rows.Item().PaddingBottom(3).Row(r =>
                    {
                        r.ConstantItem(72).Text(etiqueta + ":").FontSize(9).FontColor(Colors.Grey.Darken1);
                        r.RelativeItem().Text(string.IsNullOrWhiteSpace(valor) ? "—" : valor).FontSize(9);
                    });
                }
            });
        });
    }

    private static void TablaLineas(IContainer container, FacturaPdfModelo m)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(3);
                columns.RelativeColumn(4);
                columns.ConstantColumn(40);
                columns.ConstantColumn(72);
                columns.ConstantColumn(72);
            });

            table.Header(header =>
            {
                foreach (var titulo in new[] { "Concepto", "Detalle", "Cant.", "V. unit.", "Total" })
                {
                    header.Cell().Background(Colors.Blue.Darken2).Padding(6)
                        .Text(titulo).FontSize(9).Bold().FontColor(Colors.White);
                }
            });

            foreach (var linea in m.Lineas)
            {
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(linea.Concepto);
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(linea.Detalle).FontSize(9);
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignCenter().Text(linea.Cantidad.ToString());
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text(FormatearPeso(linea.ValorUnitario));
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text(FormatearPeso(linea.Total)).Bold();
            }
        });
    }

    private static void Totales(IContainer container, FacturaPdfModelo m)
    {
        container.Column(col =>
        {
            col.Item().Row(r =>
            {
                r.RelativeItem().Text("Subtotal:").FontSize(10);
                r.ConstantItem(90).AlignRight().Text(FormatearPeso(m.Subtotal));
            });
            col.Item().PaddingTop(4).Row(r =>
            {
                r.RelativeItem().Text("IVA (0%):").FontSize(10);
                r.ConstantItem(90).AlignRight().Text("$0");
            });
            col.Item().PaddingTop(6).Background(Colors.Blue.Lighten5).Padding(8).Row(r =>
            {
                r.RelativeItem().Text("TOTAL PAGADO:").Bold().FontSize(12);
                r.ConstantItem(90).AlignRight().Text(FormatearPeso(m.Total)).Bold().FontSize(12).FontColor(Colors.Blue.Darken2);
            });
        });
    }

    private static string FormatearPeso(decimal valor) => $"${valor:N0}";

    private sealed record FacturaPdfModelo(
        string Numero,
        string FechaEmision,
        string TipoServicio,
        string ClienteNombre,
        string ClienteDocumento,
        string ClienteEmail,
        string ClienteTelefono,
        string PlanInicialNombre,
        int PlanInicialMeses,
        string Referencia,
        string FechaPago,
        string MetodoPago,
        string EstadoPago,
        string DescripcionPago,
        string PagoId,
        List<FacturaPdfLinea> Lineas,
        decimal Subtotal,
        decimal Total,
        string NotasPie);

    private sealed record FacturaPdfLinea(
        string Concepto,
        string Detalle,
        int Cantidad,
        decimal ValorUnitario,
        decimal Total);
}

using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.ViewModels;

namespace ParqueaderoInteligente.Web.Helpers;

public static class FlashMessageHelper
{
    public const string KindKey = "FlashKind";
    public const string PlacaKey = "FlashPlaca";
    public const string DetalleKey = "FlashDetalle";

    public static void VehiculoAgregado(this ITempDataDictionary tempData, VehiculoRapidoFormViewModel vehiculo)
    {
        tempData[KindKey] = "vehiculo-agregado";
        tempData[PlacaKey] = vehiculo.Placa.Trim().ToUpperInvariant();
        var detalle = FormatearDetalleVehiculo(vehiculo);
        if (!string.IsNullOrWhiteSpace(detalle))
            tempData[DetalleKey] = detalle;
    }

    private static string? FormatearDetalleVehiculo(VehiculoRapidoFormViewModel v)
    {
        var marca = VehiculoCatalogo.ResolverMarca(v.Marca, v.MarcaPersonalizada);
        var modelo = VehiculoCatalogo.ResolverModelo(v.Marca, v.MarcaPersonalizada, v.Modelo, v.ModeloPersonalizado);
        string? color = null;
        try
        {
            color = VehiculoCatalogo.ResolverColor(v.Color, v.ColorPersonalizado);
        }
        catch (ArgumentException)
        {
            // Color ya validado antes de llamar a VehiculoAgregado
        }

        var partes = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(marca)) partes.Add(marca);
        if (!string.IsNullOrWhiteSpace(modelo)) partes.Add(modelo);
        if (!string.IsNullOrWhiteSpace(color)) partes.Add(color);
        return partes.Count == 0 ? null : string.Join(" · ", partes);
    }
}

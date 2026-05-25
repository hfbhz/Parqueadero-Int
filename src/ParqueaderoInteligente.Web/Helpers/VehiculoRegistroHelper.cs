using Microsoft.AspNetCore.Mvc.ModelBinding;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.ViewModels;

namespace ParqueaderoInteligente.Web.Helpers;

public static class VehiculoRegistroHelper
{
    public static bool ValidarModelo(
        VehiculoRapidoFormViewModel vehiculo,
        ModelStateDictionary modelState,
        string? fieldPrefix = null)
    {
        string Key(string name) => string.IsNullOrEmpty(fieldPrefix) ? name : $"{fieldPrefix}.{name}";

        var placaNormalizada = PlacaNormalizer.Normalizar(vehiculo.Placa.Trim());
        if (placaNormalizada == null)
            modelState.AddModelError(Key(nameof(vehiculo.Placa)), "La placa debe tener 3 letras y 3 números (ej. ABC123).");
        else
            vehiculo.Placa = placaNormalizada;

        if (!VehiculoCatalogo.EsMarcaValida(vehiculo.Marca, vehiculo.MarcaPersonalizada))
        {
            if (VehiculoCatalogo.EsOtraMarca(vehiculo.Marca))
                modelState.AddModelError(Key(nameof(vehiculo.MarcaPersonalizada)), "Escriba el nombre de la marca del vehículo.");
            else
                modelState.AddModelError(Key(nameof(vehiculo.Marca)), "Seleccione una marca válida.");
        }

        if (!VehiculoCatalogo.EsModeloValido(vehiculo.Marca, vehiculo.MarcaPersonalizada, vehiculo.Modelo, vehiculo.ModeloPersonalizado))
        {
            if (VehiculoCatalogo.EsModeloOtro(vehiculo.Modelo))
                modelState.AddModelError(Key(nameof(vehiculo.ModeloPersonalizado)), "Escriba el nombre del modelo del vehículo.");
            else
                modelState.AddModelError(Key(nameof(vehiculo.Modelo)), "Seleccione un modelo válido.");
        }

        if (!VehiculoCatalogo.EsColorValido(vehiculo.Color, vehiculo.ColorPersonalizado))
        {
            if (VehiculoCatalogo.EsColorOtro(vehiculo.Color))
                modelState.AddModelError(Key(nameof(vehiculo.ColorPersonalizado)), "Escriba el nombre del color del vehículo.");
            else
                modelState.AddModelError(Key(nameof(vehiculo.Color)), "Seleccione un color válido.");
        }

        return modelState.IsValid;
    }

    public static VehiculoRapidoFormViewModel DesdeVehiculoDto(VehiculoDto vehiculo)
    {
        var vm = new VehiculoRapidoFormViewModel
        {
            Placa = vehiculo.Placa,
            Tipo = vehiculo.Tipo,
            Marca = vehiculo.Marca,
            Modelo = vehiculo.Modelo is "—" or "" ? null : vehiculo.Modelo,
            Color = vehiculo.Color
        };
        VehiculoCatalogo.PrepararFormularioVehiculo(vm);
        return vm;
    }

    public static VehiculoFormViewModel ToFormViewModel(
        VehiculoRapidoFormViewModel vehiculo,
        string usuarioId,
        string? fotoUrl,
        int id = 0)
    {
        var marca = VehiculoCatalogo.ResolverMarca(vehiculo.Marca, vehiculo.MarcaPersonalizada)!;
        var color = VehiculoCatalogo.ResolverColor(vehiculo.Color, vehiculo.ColorPersonalizado);
        var modelo = VehiculoCatalogo.ResolverModelo(vehiculo.Marca, vehiculo.MarcaPersonalizada, vehiculo.Modelo, vehiculo.ModeloPersonalizado);

        return new VehiculoFormViewModel
        {
            Id = id,
            Placa = vehiculo.Placa,
            Marca = marca,
            Modelo = modelo ?? "—",
            Color = color,
            Tipo = vehiculo.Tipo,
            FotoUrl = fotoUrl,
            UsuarioId = usuarioId
        };
    }
}

using ParqueaderoInteligente.Application.ViewModels;

namespace ParqueaderoInteligente.Application.Helpers;

/// <summary>Catálogo de marcas, modelos y colores para registro de vehículos.</summary>
public static class VehiculoCatalogo
{
    public const string MarcaOtra = "Otra marca";
    public const string ModeloOtro = "Otro";
    public const string ColorOtro = "Otro";

    public static readonly IReadOnlyList<string> Colores =
    [
        "Blanco", "Negro", "Gris", "Plata", "Rojo", "Azul", "Verde",
        "Amarillo", "Café", "Beige", "Naranja", "Morado", "Dorado", "Otro"
    ];

    private static readonly Dictionary<string, string[]> ModelosPorMarca = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Chevrolet"] = ["Spark", "Onix", "Sail", "Aveo", "Tracker", "Captiva", "Equinox", "D-Max", "N300", "Otro"],
        ["Renault"] = ["Logan", "Sandero", "Stepway", "Duster", "Koleos", "Oroch", "Kangoo", "Otro"],
        ["Mazda"] = ["2", "3", "CX-3", "CX-5", "CX-30", "CX-50", "BT-50", "Otro"],
        ["Toyota"] = ["Yaris", "Corolla", "Hilux", "Prado", "RAV4", "Fortuner", "Camry", "Otro"],
        ["Kia"] = ["Picanto", "Rio", "Soluto", "Cerato", "Sportage", "Seltos", "Niro", "Otro"],
        ["Hyundai"] = ["i10", "Accent", "Elantra", "Tucson", "Creta", "Santa Fe", "Staria", "Otro"],
        ["Nissan"] = ["March", "Versa", "Sentra", "Kicks", "X-Trail", "Frontier", "NP300", "Otro"],
        ["Ford"] = ["Fiesta", "Focus", "EcoSport", "Escape", "Explorer", "Ranger", "F-150", "Otro"],
        ["Volkswagen"] = ["Polo", "Gol", "Jetta", "Tiguan", "Amarok", "Nivus", "Taos", "Otro"],
        ["Suzuki"] = ["Swift", "Vitara", "S-Cross", "Jimny", "Ertiga", "Otro"],
        ["Mitsubishi"] = ["Mirage", "Lancer", "ASX", "Outlander", "Montero", "L200", "Otro"],
        ["Honda"] = ["City", "Civic", "HR-V", "CR-V", "Pilot", "Otro"],
        ["Mercedes-Benz"] = ["Clase A", "Clase C", "GLA", "GLC", "Sprinter", "Otro"],
        ["BMW"] = ["Serie 1", "Serie 3", "Serie 5", "X1", "X3", "X5", "Otro"],
        ["Audi"] = ["A1", "A3", "A4", "Q3", "Q5", "Q7", "Otro"],
        ["Jeep"] = ["Renegade", "Compass", "Cherokee", "Wrangler", "Gladiator", "Otro"],
        ["Chery"] = ["QQ", "Tiggo 2", "Tiggo 4", "Tiggo 7", "Tiggo 8", "Otro"],
        ["Great Wall"] = ["Wingle", "Poer", "Haval H6", "Otro"],
        ["BYD"] = ["Dolphin", "Yuan Plus", "Song Plus", "Tang", "Otro"]
    };

    public static IReadOnlyList<string> Marcas =>
        ModelosPorMarca.Keys
            .Append(MarcaOtra)
            .OrderBy(m => m.Equals(MarcaOtra, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .ThenBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static IReadOnlyDictionary<string, string[]> ObtenerModelosPorMarca() => ModelosPorMarca;

    public static bool EsMarcaCatalogo(string? marca) =>
        !string.IsNullOrWhiteSpace(marca) && ModelosPorMarca.ContainsKey(marca.Trim());

    public static bool EsOtraMarca(string? marcaSeleccionada) =>
        string.Equals(marcaSeleccionada?.Trim(), MarcaOtra, StringComparison.OrdinalIgnoreCase);

    public static string? ResolverMarca(string? marcaSeleccionada, string? marcaPersonalizada)
    {
        if (string.IsNullOrWhiteSpace(marcaSeleccionada)) return null;
        if (EsOtraMarca(marcaSeleccionada))
        {
            var custom = marcaPersonalizada?.Trim();
            return string.IsNullOrWhiteSpace(custom) || custom.Length < 2 ? null : custom;
        }
        return EsMarcaCatalogo(marcaSeleccionada) ? marcaSeleccionada.Trim() : null;
    }

    public static bool EsMarcaValida(string? marcaSeleccionada, string? marcaPersonalizada) =>
        ResolverMarca(marcaSeleccionada, marcaPersonalizada) != null;

    public static bool EsModeloOtro(string? modeloSeleccionado) =>
        string.Equals(modeloSeleccionado?.Trim(), ModeloOtro, StringComparison.OrdinalIgnoreCase);

    public static bool EsModeloCatalogo(string? marcaSeleccionada, string? modelo) =>
        !string.IsNullOrWhiteSpace(marcaSeleccionada)
        && !string.IsNullOrWhiteSpace(modelo)
        && EsMarcaCatalogo(marcaSeleccionada)
        && ModelosPorMarca[marcaSeleccionada.Trim()].Contains(modelo.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool EsModeloValido(
        string? marcaSeleccionada,
        string? marcaPersonalizada,
        string? modeloSeleccionado,
        string? modeloPersonalizado)
    {
        if (EsOtraMarca(marcaSeleccionada))
        {
            if (string.IsNullOrWhiteSpace(modeloPersonalizado)) return true;
            var libre = modeloPersonalizado.Trim();
            return libre.Length >= 2 && libre.Length <= 50;
        }

        if (string.IsNullOrWhiteSpace(modeloSeleccionado)) return true;

        if (EsModeloOtro(modeloSeleccionado))
        {
            var custom = modeloPersonalizado?.Trim();
            return !string.IsNullOrWhiteSpace(custom) && custom.Length >= 2 && custom.Length <= 50;
        }

        return EsModeloCatalogo(marcaSeleccionada, modeloSeleccionado);
    }

    public static bool EsColorOtro(string? colorSeleccionado) =>
        string.Equals(colorSeleccionado?.Trim(), ColorOtro, StringComparison.OrdinalIgnoreCase);

    public static bool EsColorCatalogo(string? colorSeleccionado) =>
        !string.IsNullOrWhiteSpace(colorSeleccionado)
        && !EsColorOtro(colorSeleccionado)
        && Colores.Contains(colorSeleccionado.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool EsColorValido(string? colorSeleccionado, string? colorPersonalizado)
    {
        if (string.IsNullOrWhiteSpace(colorSeleccionado)) return false;
        if (EsColorOtro(colorSeleccionado))
        {
            var custom = colorPersonalizado?.Trim();
            return !string.IsNullOrWhiteSpace(custom) && custom.Length >= 2 && custom.Length <= 30;
        }
        return EsColorCatalogo(colorSeleccionado);
    }

    public static string ResolverColor(string? colorSeleccionado, string? colorPersonalizado)
    {
        if (string.IsNullOrWhiteSpace(colorSeleccionado))
            throw new ArgumentException("Color requerido");
        if (EsColorOtro(colorSeleccionado))
            return colorPersonalizado!.Trim();
        return Colores.First(c => c.Equals(colorSeleccionado.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static string? ResolverModelo(
        string? marcaSeleccionada,
        string? marcaPersonalizada,
        string? modeloSeleccionado,
        string? modeloPersonalizado)
    {
        if (EsOtraMarca(marcaSeleccionada))
        {
            var libre = modeloPersonalizado?.Trim();
            return string.IsNullOrWhiteSpace(libre) ? null : libre;
        }

        if (string.IsNullOrWhiteSpace(modeloSeleccionado)) return null;

        if (EsModeloOtro(modeloSeleccionado))
            return modeloPersonalizado?.Trim();

        return EsModeloCatalogo(marcaSeleccionada, modeloSeleccionado)
            ? modeloSeleccionado.Trim()
            : null;
    }

    public static void PrepararFormularioMarca(VehiculoRapidoFormViewModel vm)
    {
        if (EsOtraMarca(vm.Marca) || string.IsNullOrWhiteSpace(vm.Marca)) return;
        if (EsMarcaCatalogo(vm.Marca)) return;
        vm.MarcaPersonalizada = vm.Marca;
        vm.Marca = MarcaOtra;
    }

    public static void PrepararFormularioModelo(VehiculoRapidoFormViewModel vm)
    {
        PrepararFormularioMarca(vm);

        if (EsOtraMarca(vm.Marca))
        {
            if (!string.IsNullOrWhiteSpace(vm.Modelo) && !EsModeloOtro(vm.Modelo) && !EsModeloCatalogo(vm.Marca, vm.Modelo))
            {
                vm.ModeloPersonalizado ??= vm.Modelo;
                vm.Modelo = null;
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(vm.Modelo) || EsModeloOtro(vm.Modelo)) return;
        if (EsModeloCatalogo(vm.Marca, vm.Modelo)) return;

        vm.ModeloPersonalizado = vm.Modelo;
        vm.Modelo = ModeloOtro;
    }

    public static void PrepararFormularioColor(VehiculoRapidoFormViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Color) || EsColorOtro(vm.Color)) return;
        if (EsColorCatalogo(vm.Color)) return;
        vm.ColorPersonalizado = vm.Color;
        vm.Color = ColorOtro;
    }

    public static void PrepararFormularioVehiculo(VehiculoRapidoFormViewModel vm)
    {
        PrepararFormularioModelo(vm);
        PrepararFormularioColor(vm);
    }
}

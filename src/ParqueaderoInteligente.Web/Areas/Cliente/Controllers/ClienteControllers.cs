using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Web.Helpers;
using System.Security.Claims;

namespace ParqueaderoInteligente.Web.Areas.Cliente.Controllers;

[Area("Cliente")]
[Authorize(Policy = "ClienteOnly")]
public class HomeController : Controller
{
    private readonly IDashboardService _dashboard;
    private readonly IParqueoService _parqueos;
    private readonly IEspacioService _espacios;
    private readonly IMapaLayoutService _mapa;
    private readonly IUsuarioService _usuarios;
    private readonly IMembresiaService _membresias;
    private readonly IVehiculoService _vehiculos;

    public HomeController(
        IDashboardService dashboard,
        IParqueoService parqueos,
        IEspacioService espacios,
        IMapaLayoutService mapa,
        IUsuarioService usuarios,
        IMembresiaService membresias,
        IVehiculoService vehiculos)
    {
        _dashboard = dashboard;
        _parqueos = parqueos;
        _espacios = espacios;
        _mapa = mapa;
        _usuarios = usuarios;
        _membresias = membresias;
        _vehiculos = vehiculos;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["ClientMainFluid"] = true;
        ViewBag.Public = await _dashboard.GetPublicDisplayAsync(ct);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        ViewBag.Usuario = await _usuarios.GetByIdAsync(userId, ct);
        var membresia = await _membresias.GetActivaByUsuarioAsync(userId, ct);
        var vehiculos = await _vehiculos.GetByUsuarioAsync(userId, ct);
        ViewBag.RequiereRegistrarPlaca = membresia != null && vehiculos.Count == 0;
        ViewBag.Parqueos = await _parqueos.GetByUsuarioAsync(userId, ct);
        ViewBag.EspaciosMapa = await _espacios.GetAllAsync(ct);
        ViewBag.ElementosMapa = await _mapa.GetElementosAsync(ct);
        return View();
    }
}

[Area("Cliente")]
[Authorize(Policy = "ClienteOnly")]
public class LavadoController : Controller
{
    private readonly ILavadoService _lavados;
    private readonly IVehiculoService _vehiculos;
    private readonly IMembresiaService _membresias;
    private readonly ParqueaderoInteligente.Domain.Interfaces.IUnitOfWork _uow;

    public LavadoController(
        ILavadoService lavados,
        IVehiculoService vehiculos,
        IMembresiaService membresias,
        ParqueaderoInteligente.Domain.Interfaces.IUnitOfWork uow)
    {
        _lavados = lavados;
        _vehiculos = vehiculos;
        _membresias = membresias;
        _uow = uow;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        ViewBag.Vehiculos = await _vehiculos.GetByUsuarioAsync(userId, ct);
        var todosServicios = await _uow.ServiciosLavado.GetAllAsync(ct);
        ViewBag.Servicios = todosServicios
            .Where(s => s.Activo)
            .OrderBy(s => ServicioLavadoCatalogo.OrdenDe(s.Nombre))
            .ToList();
        ViewBag.Lavados = await _lavados.GetByUsuarioAsync(userId, ct);
        ViewBag.LavadoGratis = await _membresias.TieneLavadoGratisAsync(userId, ct);
        return View(new Application.ViewModels.LavadoFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(Application.ViewModels.LavadoFormViewModel model, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _lavados.SolicitarAsync(model, userId, ct);
        return RedirectToAction(nameof(Index));
    }
}

[Area("Cliente")]
[Authorize(Policy = "ClienteOnly")]
public class PerfilController : Controller
{
    private readonly IUsuarioService _usuarios;
    private readonly IVehiculoService _vehiculos;
    private readonly IPagoService _pagos;
    private readonly IMembresiaService _membresias;
    private readonly IWebHostEnvironment _env;

    public PerfilController(
        IUsuarioService usuarios,
        IVehiculoService vehiculos,
        IPagoService pagos,
        IMembresiaService membresias,
        IWebHostEnvironment env)
    {
        _usuarios = usuarios;
        _vehiculos = vehiculos;
        _pagos = pagos;
        _membresias = membresias;
        _env = env;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await BuildPerfilAsync(userId, ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarVehiculo(
        [Bind(Prefix = "NuevoVehiculo")] Application.ViewModels.VehiculoRapidoFormViewModel vehiculo,
        IFormFile? foto,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        VehiculoRegistroHelper.ValidarModelo(vehiculo, ModelState, "NuevoVehiculo");

        var (fotoUrl, fotoError) = await VehiculoFotoHelper.GuardarFotoAsync(_env.WebRootPath, foto, ct);
        if (fotoError != null)
            ModelState.AddModelError("foto", fotoError);

        if (!ModelState.IsValid)
        {
            VehiculoCatalogo.PrepararFormularioVehiculo(vehiculo);
            return View(nameof(Index), await BuildPerfilAsync(userId, ct, vehiculo));
        }

        var existente = await _vehiculos.GetByPlacaAsync(vehiculo.Placa, ct);
        if (existente != null)
        {
            ModelState.AddModelError("NuevoVehiculo.Placa", "Ya existe un vehículo con esa placa.");
            VehiculoCatalogo.PrepararFormularioVehiculo(vehiculo);
            return View(nameof(Index), await BuildPerfilAsync(userId, ct, vehiculo));
        }

        await _vehiculos.CreateAsync(VehiculoRegistroHelper.ToFormViewModel(vehiculo, userId, fotoUrl), ct);

        TempData.VehiculoAgregado(vehiculo);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarVehiculo(int vehiculoId, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vehiculos = await _vehiculos.GetByUsuarioAsync(userId, ct);
        if (!vehiculos.Any(v => v.Id == vehiculoId))
            return Forbid();

        try
        {
            await _vehiculos.DeleteAsync(vehiculoId, ct);
            TempData["Success"] = "Vehículo eliminado.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<Application.ViewModels.ClientePerfilViewModel> BuildPerfilAsync(
        string userId,
        CancellationToken ct,
        Application.ViewModels.VehiculoRapidoFormViewModel? nuevoVehiculo = null)
    {
        if (nuevoVehiculo != null)
            VehiculoCatalogo.PrepararFormularioVehiculo(nuevoVehiculo);

        var vehiculos = await _vehiculos.GetByUsuarioAsync(userId, ct);
        var pagos = await _pagos.GetByUsuarioAsync(userId, ct);
        return new Application.ViewModels.ClientePerfilViewModel
        {
            Usuario = await _usuarios.GetByIdAsync(userId, ct),
            MembresiaActiva = await _membresias.GetActivaByUsuarioAsync(userId, ct),
            Vehiculos = vehiculos,
            PagosRecientes = pagos.Take(5).ToList(),
            NuevoVehiculo = nuevoVehiculo ?? new Application.ViewModels.VehiculoRapidoFormViewModel()
        };
    }
}

[Area("Cliente")]
[Authorize(Policy = "ClienteOnly")]
public class MembresiaController : Controller
{
    private readonly IMembresiaService _membresias;
    private readonly IVehiculoService _vehiculos;
    private readonly IPagoService _pagos;

    public MembresiaController(IMembresiaService membresias, IVehiculoService vehiculos, IPagoService pagos)
    {
        _membresias = membresias;
        _vehiculos = vehiculos;
        _pagos = pagos;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var membresia = await _membresias.GetActivaByUsuarioAsync(userId, ct);
        var vehiculos = await _vehiculos.GetByUsuarioAsync(userId, ct);
        var planes = await _membresias.ListarTiposActivosAsync(ct);
        var pagoPendiente = await _membresias.GetRenovacionPendientePorUsuarioAsync(userId, ct);
        var historial = membresia != null
            ? await _membresias.ListarHistorialRenovacionesAsync(membresia.Id, ct)
            : [];
        return View(ClienteMembresiaHelper.Construir(membresia, vehiculos, planes, pagoPendiente, historial));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Renovar(int meses, MetodoPago metodoPago, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            var resultado = await _membresias.RenovarConPagoAsync(userId, meses, metodoPago, ct);
            TempData[resultado.Completada ? "Success" : "Info"] = resultado.MensajeCliente;
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RenovacionAutomatica(bool activa, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            await _membresias.EstablecerRenovacionAutomaticaAsync(userId, activa, ct);
            TempData["Success"] = activa
                ? "Renovación automática activada."
                : "Renovación automática desactivada.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Factura(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            var pdfUrl = await _pagos.GetFacturaPdfUrlParaUsuarioAsync(id, userId, ct);
            if (string.IsNullOrEmpty(pdfUrl))
                return NotFound();

            return Redirect(pdfUrl);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Qr(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var activa = await _membresias.GetActivaByUsuarioAsync(userId, ct);
        if (activa == null || activa.Id != id)
            return NotFound();

        var bytes = await _membresias.GenerarQrAsync(id, ct);
        return File(bytes, "image/png");
    }
}

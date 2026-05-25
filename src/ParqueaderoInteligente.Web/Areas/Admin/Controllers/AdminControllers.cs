using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Web.Helpers;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.Dashboard = await _dashboard.GetDashboardAsync(ct);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Data(CancellationToken ct) =>
        Json(await _dashboard.GetDashboardAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Ingresos([FromQuery] string periodo = "hoy", CancellationToken ct = default) =>
        Json(await _dashboard.GetIngresosSerieAsync(periodo, ct));

    [HttpGet]
    public async Task<IActionResult> Ocupacion([FromQuery] DateOnly? fecha, CancellationToken ct)
    {
        var dia = fecha ?? DateOnly.FromDateTime(AppTime.LocalToday);
        var serie = await _dashboard.GetOcupacionPorHoraAsync(dia, ct);
        return Json(new
        {
            fecha = dia.ToString("yyyy-MM-dd"),
            esHoy = dia == DateOnly.FromDateTime(AppTime.LocalToday),
            ocupacionPorHora = serie
        });
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class MapaController : Controller
{
    private readonly IEspacioService _espacios;
    private readonly IMapaLayoutService _mapa;

    public MapaController(IEspacioService espacios, IMapaLayoutService mapa)
    {
        _espacios = espacios;
        _mapa = mapa;
    }

    public async Task<IActionResult> Index(int? espacioId, CancellationToken ct)
    {
        ViewBag.Espacios = await _espacios.GetAllAsync(ct);
        ViewBag.Elementos = await _mapa.GetElementosAsync(ct);
        ViewBag.EspacioIdFocus = espacioId;
        return View();
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class EspaciosController : Controller
{
    private readonly IEspacioService _service;

    public EspaciosController(IEspacioService service) => _service = service;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _service.GetAllAsync(ct));

    public IActionResult Create() => View(new Application.ViewModels.EspacioFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Application.ViewModels.EspacioFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        await _service.CreateAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var e = await _service.GetByIdAsync(id, ct);
        if (e == null) return NotFound();
        return View(new Application.ViewModels.EspacioFormViewModel
        {
            Id = e.Id, Numero = e.Numero, PosicionX = e.PosicionX, PosicionY = e.PosicionY,
            Ancho = e.Ancho, Alto = e.Alto, Estado = e.Estado, Activo = e.Activo
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Application.ViewModels.EspacioFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        await _service.UpdateAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class VehiculosController : Controller
{
    private readonly IVehiculoService _service;
    private readonly IUsuarioService _usuarios;

    public VehiculosController(IVehiculoService service, IUsuarioService usuarios)
    {
        _service = service;
        _usuarios = usuarios;
    }

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _service.GetAllAsync(ct));

    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.Usuarios = await _usuarios.GetAllAsync(ct);
        return View(new Application.ViewModels.VehiculoFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Application.ViewModels.VehiculoFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Usuarios = await _usuarios.GetAllAsync(ct);
            return View(model);
        }
        await _service.CreateAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var list = await _service.GetAllAsync(ct);
        var v = list.FirstOrDefault(x => x.Id == id);
        if (v == null) return NotFound();
        ViewBag.Usuarios = await _usuarios.GetAllAsync(ct);
        return View(new Application.ViewModels.VehiculoFormViewModel
        {
            Id = v.Id, Placa = v.Placa, Marca = v.Marca, Modelo = v.Modelo, Color = v.Color, Tipo = v.Tipo, UsuarioId = v.UsuarioId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Application.ViewModels.VehiculoFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Usuarios = await _usuarios.GetAllAsync(ct);
            return View(model);
        }
        await _service.UpdateAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class ParqueosController : Controller
{
    private readonly IParqueoService _service;

    public ParqueosController(IParqueoService service) => _service = service;

    public async Task<IActionResult> Index(string? placa, CancellationToken ct)
    {
        ViewBag.PlacaBusqueda = placa?.Trim().ToUpperInvariant() ?? "";
        var list = string.IsNullOrWhiteSpace(placa)
            ? await _service.GetAllAsync(ct)
            : await _service.BuscarPorPlacaAsync(placa, ct);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> ValoresActivos([FromQuery] int[]? ids, CancellationToken ct) =>
        Json(await _service.GetValoresActivosAsync(ids, ct));

    public IActionResult Entrada() => View(new Application.ViewModels.EntradaParqueoViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Entrada(Application.ViewModels.EntradaParqueoViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _service.RegistrarEntradaAsync(model, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, ct);
            TempData["Success"] = "Entrada registrada.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    public async Task<IActionResult> Salida(int id, CancellationToken ct)
    {
        var detalle = await _service.GetSalidaDetalleAsync(id, ct);
        if (detalle == null) return NotFound();
        return View(new Application.ViewModels.SalidaParqueoPageViewModel
        {
            Form = new Application.ViewModels.SalidaParqueoViewModel
            {
                ParqueoId = id,
                MetodoPago = Domain.Enums.MetodoPago.Efectivo
            },
            Detalle = detalle
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Salida(
        [Bind(Prefix = "Form")] Application.ViewModels.SalidaParqueoViewModel model,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var detalle = await _service.GetSalidaDetalleAsync(model.ParqueoId, ct);
            if (detalle == null) return NotFound();
            return View(new Application.ViewModels.SalidaParqueoPageViewModel { Form = model, Detalle = detalle });
        }
        await _service.RegistrarSalidaAsync(model, ct);
        TempData["Success"] = "Salida registrada.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Resumen(int id, CancellationToken ct)
    {
        var detalle = await _service.GetParqueoResumenAsync(id, ct);
        if (detalle == null) return NotFound();
        return View(detalle);
    }

    public async Task<IActionResult> Factura(int parqueoId, CancellationToken ct)
    {
        var pdfUrl = await _service.GetFacturaPdfUrlPorParqueoAsync(parqueoId, ct);
        if (string.IsNullOrEmpty(pdfUrl))
        {
            TempData["Error"] = "Este parqueo no tiene factura (sin cobro o membresía).";
            return RedirectToAction(nameof(Index));
        }

        return Redirect(pdfUrl);
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class UsuariosController : Controller
{
    private readonly IUsuarioService _service;
    private readonly IVehiculoService _vehiculos;
    private readonly IMembresiaService _membresias;
    private readonly IWebHostEnvironment _env;

    public UsuariosController(
        IUsuarioService service,
        IVehiculoService vehiculos,
        IMembresiaService membresias,
        IWebHostEnvironment env)
    {
        _service = service;
        _vehiculos = vehiculos;
        _membresias = membresias;
        _env = env;
    }

    public async Task<IActionResult> Index(string? busqueda, bool descendente = false, CancellationToken ct = default)
    {
        ViewBag.Busqueda = busqueda?.Trim() ?? "";
        ViewBag.Descendente = descendente;
        ViewBag.MembresiaUsuarioIds = (await _membresias.GetUsuarioIdsConMembresiaActivaAsync(ct)).ToHashSet();
        return View(await _service.ListarPorLlegadaAsync(busqueda, descendente, ct));
    }

    public IActionResult Create() => View(new Application.ViewModels.UsuarioFormViewModel { Roles = [AppRoles.Cliente] });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Application.ViewModels.UsuarioFormViewModel model, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "La contraseña es obligatoria.");
        if (model.Roles == null || model.Roles.Count == 0)
            ModelState.AddModelError(string.Empty, "Debe seleccionar al menos un rol.");
        if (!ModelState.IsValid) return View(model);
        await _service.CreateAsync(model, ct);
        TempData["Success"] = "Usuario creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string id, int? editarVehiculoId, CancellationToken ct)
    {
        var page = await BuildEditPageAsync(id, ct, editarVehiculoId: editarVehiculoId);
        return page == null ? NotFound() : View(page);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Application.ViewModels.UsuarioFormViewModel model, CancellationToken ct)
    {
        if (model.Roles == null || model.Roles.Count == 0)
            ModelState.AddModelError(string.Empty, "Debe seleccionar al menos un rol.");
        if (!ModelState.IsValid)
            return View(await BuildEditPageAsync(model.Id!, ct, model) ?? new Application.ViewModels.UsuarioEditPageViewModel { Usuario = model });

        await _service.UpdateAsync(model, ct);
        TempData["Success"] = "Usuario actualizado correctamente.";
        return RedirectToAction(nameof(Edit), new { id = model.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarVehiculo(
        string id,
        [Bind(Prefix = "NuevoVehiculo")] Application.ViewModels.VehiculoRapidoFormViewModel vehiculo,
        IFormFile? foto,
        CancellationToken ct)
    {
        VehiculoRegistroHelper.ValidarModelo(vehiculo, ModelState, "NuevoVehiculo");

        var (fotoUrl, fotoError) = await VehiculoFotoHelper.GuardarFotoAsync(_env.WebRootPath, foto, ct);
        if (fotoError != null)
            ModelState.AddModelError("foto", fotoError);

        if (!ModelState.IsValid)
        {
            VehiculoCatalogo.PrepararFormularioVehiculo(vehiculo);
            return View(await BuildEditPageAsync(id, ct, null, vehiculo) ?? new Application.ViewModels.UsuarioEditPageViewModel());
        }

        var existente = await _vehiculos.GetByPlacaAsync(vehiculo.Placa, ct);
        if (existente != null)
        {
            ModelState.AddModelError("NuevoVehiculo.Placa", "Ya existe un vehículo con esa placa.");
            VehiculoCatalogo.PrepararFormularioVehiculo(vehiculo);
            return View(await BuildEditPageAsync(id, ct, null, vehiculo) ?? new Application.ViewModels.UsuarioEditPageViewModel());
        }

        await _vehiculos.CreateAsync(VehiculoRegistroHelper.ToFormViewModel(vehiculo, id, fotoUrl), ct);

        TempData.VehiculoAgregado(vehiculo);
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarVehiculo(
        string id,
        int vehiculoId,
        [Bind(Prefix = "VehiculoEditar")] Application.ViewModels.VehiculoRapidoFormViewModel vehiculo,
        IFormFile? foto,
        CancellationToken ct)
    {
        var actual = await _vehiculos.GetByIdAsync(vehiculoId, ct);
        if (actual == null || actual.UsuarioId != id)
            return NotFound();

        VehiculoRegistroHelper.ValidarModelo(vehiculo, ModelState, "VehiculoEditar");

        var (fotoUrl, fotoError) = await VehiculoFotoHelper.GuardarFotoAsync(_env.WebRootPath, foto, ct);
        if (fotoError != null)
            ModelState.AddModelError("foto", fotoError);

        if (!ModelState.IsValid)
        {
            VehiculoCatalogo.PrepararFormularioVehiculo(vehiculo);
            var pageInvalid = await BuildEditPageAsync(id, ct, vehiculoEditar: vehiculo, editarVehiculoId: vehiculoId);
            if (pageInvalid != null)
                pageInvalid.VehiculoEditarFotoUrl = fotoUrl ?? actual.FotoUrl;
            return View(pageInvalid ?? new Application.ViewModels.UsuarioEditPageViewModel());
        }

        var existente = await _vehiculos.GetByPlacaAsync(vehiculo.Placa, ct);
        if (existente != null && existente.Id != vehiculoId)
        {
            ModelState.AddModelError("VehiculoEditar.Placa", "Ya existe un vehículo con esa placa.");
            VehiculoCatalogo.PrepararFormularioVehiculo(vehiculo);
            var pageDuplicado = await BuildEditPageAsync(id, ct, vehiculoEditar: vehiculo, editarVehiculoId: vehiculoId);
            if (pageDuplicado != null)
                pageDuplicado.VehiculoEditarFotoUrl = actual.FotoUrl;
            return View(pageDuplicado ?? new Application.ViewModels.UsuarioEditPageViewModel());
        }

        if (fotoUrl != null && !string.IsNullOrEmpty(actual.FotoUrl))
            VehiculoFotoHelper.EliminarFotoSiExiste(_env.WebRootPath, actual.FotoUrl);

        await _vehiculos.UpdateAsync(
            VehiculoRegistroHelper.ToFormViewModel(vehiculo, id, fotoUrl ?? actual.FotoUrl, vehiculoId), ct);

        TempData["Success"] = $"Vehículo {vehiculo.Placa} actualizado correctamente.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarVehiculo(string id, int vehiculoId, CancellationToken ct)
    {
        try
        {
            await _vehiculos.DeleteAsync(vehiculoId, ct);
            TempData["Success"] = "Vehículo eliminado.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    private async Task<Application.ViewModels.UsuarioEditPageViewModel?> BuildEditPageAsync(
        string id,
        CancellationToken ct,
        Application.ViewModels.UsuarioFormViewModel? usuarioOverride = null,
        Application.ViewModels.VehiculoRapidoFormViewModel? nuevoVehiculo = null,
        int? editarVehiculoId = null,
        Application.ViewModels.VehiculoRapidoFormViewModel? vehiculoEditar = null)
    {
        var u = await _service.GetByIdAsync(id, ct);
        if (u == null) return null;

        var usuario = usuarioOverride ?? new Application.ViewModels.UsuarioFormViewModel
        {
            Id = u.Id,
            Nombre = u.Nombre,
            Documento = u.Documento,
            Email = u.Email,
            Telefono = u.Telefono ?? "",
            Activo = u.Activo,
            Roles = u.Roles.ToList()
        };

        var vehiculos = await _vehiculos.GetByUsuarioAsync(id, ct);
        var page = new Application.ViewModels.UsuarioEditPageViewModel
        {
            Usuario = usuario,
            MembresiaActiva = await _membresias.GetActivaByUsuarioAsync(id, ct),
            Vehiculos = vehiculos,
            NuevoVehiculo = nuevoVehiculo ?? new Application.ViewModels.VehiculoRapidoFormViewModel()
        };

        if (nuevoVehiculo != null)
            VehiculoCatalogo.PrepararFormularioVehiculo(page.NuevoVehiculo);

        if (vehiculoEditar != null)
        {
            page.VehiculoEditarId = editarVehiculoId;
            page.VehiculoEditar = vehiculoEditar;
            page.VehiculoEditarFotoUrl = vehiculos.FirstOrDefault(v => v.Id == editarVehiculoId)?.FotoUrl;
            VehiculoCatalogo.PrepararFormularioVehiculo(page.VehiculoEditar);
        }
        else if (editarVehiculoId is int vid)
        {
            var vehiculo = vehiculos.FirstOrDefault(v => v.Id == vid);
            if (vehiculo != null)
            {
                page.VehiculoEditarId = vid;
                page.VehiculoEditar = VehiculoRegistroHelper.DesdeVehiculoDto(vehiculo);
                page.VehiculoEditarFotoUrl = vehiculo.FotoUrl;
            }
        }

        return page;
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class MembresiasController : Controller
{
    private readonly IMembresiaService _service;
    private readonly IUsuarioService _usuarios;
    private readonly ParqueaderoInteligente.Domain.Interfaces.IUnitOfWork _uow;

    public MembresiasController(IMembresiaService service, IUsuarioService usuarios, ParqueaderoInteligente.Domain.Interfaces.IUnitOfWork uow)
    {
        _service = service;
        _usuarios = usuarios;
        _uow = uow;
    }

    public async Task<IActionResult> Index(string? busqueda, CancellationToken ct)
    {
        ViewBag.Busqueda = busqueda?.Trim() ?? "";
        ViewBag.RenovacionesPendientes = await _service.ListarRenovacionesPendientesEfectivoAsync(ct);
        return View(await _service.GetAllAsync(busqueda, ct));
    }

    [HttpGet]
    public async Task<IActionResult> HistorialRenovaciones(int id, CancellationToken ct)
    {
        var historial = await _service.ListarHistorialRenovacionesAsync(id, ct);
        return Json(historial);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarRenovacionEfectivo(int pagoId, CancellationToken ct)
    {
        try
        {
            var membresia = await _service.ConfirmarRenovacionEfectivoAsync(pagoId, ct);
            var finLocal = AppTime.FromUtc(membresia.Fin);
            TempData["Success"] = $"Pago confirmado. Membresía de {membresia.UsuarioNombre} vigente hasta el {finLocal:dd/MM/yyyy}.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Create(string? usuarioId, CancellationToken ct)
    {
        ViewBag.Usuarios = await _usuarios.GetAllAsync(ct);
        ViewBag.TiposMembresia = await ObtenerTiposMembresiaActivosAsync(ct);
        return View(new Application.ViewModels.MembresiaFormViewModel
        {
            UsuarioId = usuarioId ?? ""
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Application.ViewModels.MembresiaFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Usuarios = await _usuarios.GetAllAsync(ct);
            ViewBag.TiposMembresia = await ObtenerTiposMembresiaActivosAsync(ct);
            return View(model);
        }
        await _service.CrearAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<ParqueaderoInteligente.Domain.Entities.TipoMembresia>> ObtenerTiposMembresiaActivosAsync(CancellationToken ct) =>
        (await _uow.TiposMembresia.GetAllAsync(ct))
            .Where(t => t.Activa && t.DuracionMeses > 0)
            .OrderBy(t => t.DuracionMeses)
            .ToList();
}

[Area("Admin")]
[Authorize(Policy = "LavadorOrAdmin")]
public class LavadosController : Controller
{
    private readonly ILavadoService _service;

    public LavadosController(ILavadoService service) => _service = service;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _service.GetAllAsync(ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, EstadoLavado estado, CancellationToken ct)
    {
        await _service.CambiarEstadoAsync(id, estado, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, ct);
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class PagosController : Controller
{
    private readonly IPagoService _service;
    private readonly IMembresiaService _membresias;

    public PagosController(IPagoService service, IMembresiaService membresias)
    {
        _service = service;
        _membresias = membresias;
    }

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _service.GetAllAsync(ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarRenovacionEfectivo(int pagoId, CancellationToken ct)
    {
        try
        {
            var membresia = await _membresias.ConfirmarRenovacionEfectivoAsync(pagoId, ct);
            var finLocal = AppTime.FromUtc(membresia.Fin);
            TempData["Success"] = $"Pago en efectivo confirmado. Membresía vigente hasta el {finLocal:dd/MM/yyyy}.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var pago = await _service.GetByIdAsync(id, ct);
        if (pago == null) return NotFound();
        return View(pago);
    }

    public async Task<IActionResult> Factura(int id, CancellationToken ct)
    {
        var pdfUrl = await _service.GetFacturaPdfUrlAsync(id, ct);
        if (string.IsNullOrEmpty(pdfUrl))
        {
            TempData["Error"] = "Este pago no tiene factura asociada.";
            return RedirectToAction(nameof(Index));
        }

        return Redirect(pdfUrl);
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class TarifasController : Controller
{
    private readonly ITarifaService _service;

    public TarifasController(ITarifaService service) => _service = service;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _service.GetAllAsync(ct));

    public IActionResult Create() => View(new Application.ViewModels.TarifaFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Application.ViewModels.TarifaFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        await _service.CreateAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var t = (await _service.GetAllAsync(ct)).FirstOrDefault(x => x.Id == id);
        if (t == null) return NotFound();
        return View(new Application.ViewModels.TarifaFormViewModel
        {
            Id = t.Id, TipoVehiculo = t.TipoVehiculo, PrecioHora = t.PrecioHora, PrecioMinimo = t.PrecioMinimo, Activa = t.Activa
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Application.ViewModels.TarifaFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        await _service.UpdateAsync(model, ct);
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class CapturasPlacaController : Controller
{
    private readonly ICapturaPlacaService _service;

    public CapturasPlacaController(ICapturaPlacaService service) => _service = service;

    public IActionResult Scan() => RedirectToAction("Index", "LprScan");

    public IActionResult Index(CancellationToken ct) => RedirectToAction("Index", "LprHistory");

    public IActionResult Create() => RedirectToAction(nameof(Scan));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Application.ViewModels.CapturaPlacaFormViewModel model, IFormFile? imagen, CancellationToken ct)
    {
        Stream? stream = imagen?.OpenReadStream();
        var operadorId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var result = await _service.ProcesarCapturaYAccesoAsync(model, stream, operadorId, ct);
        TempData[result.Exito ? "Success" : "Error"] = result.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _service.DeleteAsync(id, ct);
            TempData["Success"] = "Captura eliminada correctamente.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}

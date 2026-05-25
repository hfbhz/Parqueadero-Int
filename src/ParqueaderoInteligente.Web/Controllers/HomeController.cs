using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Enums;
using System.Security.Claims;

namespace ParqueaderoInteligente.Web.Controllers;

public class HomeController : Controller
{
  public IActionResult Index()
    {
        if (User.IsInRole("Administrador") || User.IsInRole("Empleado") || User.IsInRole("Lavador"))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (User.IsInRole("Cliente"))
            return RedirectToAction("Index", "Home", new { area = "Cliente" });
        return RedirectToAction("Login", "Account");
    }

    public IActionResult Error() => View();
}

public class PublicDisplayController : Controller
{
    private readonly IDashboardService _dashboard;

    public PublicDisplayController(IDashboardService dashboard) => _dashboard = dashboard;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.Data = await _dashboard.GetPublicDisplayAsync(ct);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Data(CancellationToken ct) =>
        Json(await _dashboard.GetPublicDisplayAsync(ct));
}

[Route("api/parking")]
[ApiController]
public class ParkingApiController : ControllerBase
{
    private readonly IDashboardService _dashboard;
    private readonly IEspacioService _espacios;
    private readonly IMapaLayoutService _mapa;

    public ParkingApiController(IDashboardService dashboard, IEspacioService espacios, IMapaLayoutService mapa)
    {
        _dashboard = dashboard;
        _espacios = espacios;
        _mapa = mapa;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct) =>
        Ok(await _dashboard.GetDashboardAsync(ct));

    [HttpGet("espacios/{id:int}/detalle")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> GetEspacioDetalle(int id, CancellationToken ct)
    {
        var detalle = await _espacios.GetDetalleMapaAsync(id, ct);
        return detalle == null ? NotFound() : Ok(detalle);
    }

    [HttpGet("espacios/libres")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> GetCuposLibres([FromQuery] int? excluir, CancellationToken ct) =>
        Ok(await _espacios.GetCuposLibresAsync(excluir, ct));

    [HttpPost("espacios/trasladar")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> TrasladarVehiculo([FromBody] EspacioTrasladoDto dto, CancellationToken ct)
    {
        try
        {
            return Ok(await _espacios.TrasladarVehiculoAsync(dto, ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("espacios")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> CreateEspacio([FromBody] EspacioMapaCreateDto dto, CancellationToken ct)
    {
        try
        {
            return Ok(await _espacios.CreateFromMapaAsync(dto, ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = "No se pudo crear el cupo. " + ex.Message });
        }
    }

    [HttpPost("espacios/mapa/guardar")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> GuardarEspacioMapa([FromBody] EspacioMapaSalvarDto dto, CancellationToken ct)
    {
        try
        {
            return Ok(await _espacios.UpdateFromMapaAsync(dto, ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("espacios/renumerar")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> RenumerarEspacios(CancellationToken ct) =>
        Ok(await _espacios.RenumerarActivosAsync(ct));

    [HttpDelete("espacios/{id:int}")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> DeleteEspacio(int id, CancellationToken ct)
    {
        try
        {
            return Ok(await _espacios.DeleteAsync(id, ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = "No se pudo eliminar el cupo. " + ex.Message });
        }
    }

    [HttpPost("espacios/posicion")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> UpdatePosicion([FromBody] EspacioUpdateDto dto, CancellationToken ct)
    {
        await _espacios.UpdatePosicionAsync(dto, ct);
        return Ok();
    }

    [HttpPost("espacios/estado")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> UpdateEstado([FromBody] EspacioEstadoDto dto, CancellationToken ct)
    {
        await _espacios.UpdateEstadoAsync(dto, ct);
        return Ok();
    }

    [HttpGet("mapa/elementos")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> GetElementos(CancellationToken ct) =>
        Ok(await _mapa.GetElementosAsync(ct));

    [HttpPost("mapa/elementos")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> CreateElemento([FromBody] ElementoMapaCreateDto dto, CancellationToken ct) =>
        Ok(await _mapa.CreateElementoAsync(dto, ct));

    [HttpPost("mapa/elementos/posicion")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> UpdateElementoPosicion([FromBody] ElementoMapaUpdateDto dto, CancellationToken ct)
    {
        await _mapa.UpdateElementoAsync(dto, ct);
        return Ok();
    }

    [HttpDelete("mapa/elementos/{id:int}")]
    [Authorize(Policy = "EmpleadoOrAdmin")]
    public async Task<IActionResult> DeleteElemento(int id, CancellationToken ct)
    {
        await _mapa.DeleteElementoAsync(id, ct);
        return Ok();
    }
}

[Route("api/parking/plates")]
[ApiController]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class PlateApiController : ControllerBase
{
    private readonly ICapturaPlacaService _capturas;

    public PlateApiController(ICapturaPlacaService capturas) => _capturas = capturas;

    [HttpGet("consultar")]
    public async Task<IActionResult> Consultar([FromQuery] string placa, CancellationToken ct)
    {
        var result = await _capturas.ConsultarPlacaAsync(placa, ct);
        if (result == null)
            return BadRequest(new { mensaje = "Placa inválida." });
        return Ok(result);
    }

    [HttpPost("scan")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Scan(
        [FromForm] TipoCaptura tipoCaptura,
        [FromForm] string? placaManual,
        [FromForm] decimal? confianzaOcr,
        [FromForm] MetodoPago metodoPagoSalida,
        IFormFile? imagen,
        CancellationToken ct)
    {
        Stream? stream = imagen?.OpenReadStream();
        var model = new CapturaPlacaFormViewModel
        {
            TipoCaptura = tipoCaptura,
            PlacaManual = placaManual,
            ConfianzaOcr = confianzaOcr,
            MetodoPagoSalida = metodoPagoSalida
        };
        var operadorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _capturas.ProcesarCapturaYAccesoAsync(model, stream, operadorId, ct);
        return Ok(result);
    }
}

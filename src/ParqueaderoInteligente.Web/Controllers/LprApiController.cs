using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Application.LPR.DTOs;
using ParqueaderoInteligente.Application.LPR.Interfaces;
using ParqueaderoInteligente.Domain.Enums;
using System.Security.Claims;

namespace ParqueaderoInteligente.Web.Controllers;

[Route("api/lpr")]
[ApiController]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class LprApiController : ControllerBase
{
    private readonly ILprAccessService _access;
    private readonly ILprDetectionService _detections;
    private readonly ILprDashboardService _dashboard;
    private readonly ILprRecognitionEngine _engine;
    private readonly ICapturaPlacaService _capturas;

    public LprApiController(
        ILprAccessService access,
        ILprDetectionService detections,
        ILprDashboardService dashboard,
        ILprRecognitionEngine engine,
        ICapturaPlacaService capturas)
    {
        _access = access;
        _detections = detections;
        _dashboard = dashboard;
        _engine = engine;
        _capturas = capturas;
    }

    [HttpGet("health")]
    public async Task<IActionResult> Health(CancellationToken ct) =>
        Ok(await _engine.GetHealthAsync(ct));

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct) =>
        Ok(await _dashboard.GetDashboardAsync(ct));

    [HttpGet("consultar")]
    public async Task<IActionResult> Consultar([FromQuery] string placa, CancellationToken ct)
    {
        var result = await _capturas.ConsultarPlacaAsync(placa, ct);
        if (result == null) return BadRequest(new { mensaje = "Placa inválida." });
        return Ok(result);
    }

    [HttpGet("historial")]
    public async Task<IActionResult> Historial([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken ct) =>
        Ok(await _detections.GetHistoryAsync(desde, hasta, ct));

    [HttpPost("scan")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Scan(
        [FromForm] int cameraId,
        [FromForm] TipoCaptura? tipoOperacion,
        [FromForm] string? placaManual,
        [FromForm] decimal? confianzaOcr,
        [FromForm] MetodoPago metodoPagoSalida,
        [FromForm] bool confirmarPago,
        IFormFile? imagen,
        IFormFile? recorte,
        CancellationToken ct)
    {
        var request = new LprScanRequestDto(cameraId, tipoOperacion, placaManual, confianzaOcr, metodoPagoSalida, confirmarPago);
        var operadorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _access.ProcessScanAsync(
            request,
            imagen?.OpenReadStream(),
            recorte?.OpenReadStream(),
            operadorId,
            ct);
        return Ok(result);
    }

    [HttpDelete("detecciones/{id:int}")]
    public async Task<IActionResult> DeleteDeteccion(int id, CancellationToken ct)
    {
        await _detections.DeleteAsync(id, ct);
        return Ok(new { mensaje = "Detección eliminada." });
    }
}

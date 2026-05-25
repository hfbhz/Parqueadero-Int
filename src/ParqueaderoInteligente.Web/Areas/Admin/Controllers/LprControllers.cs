using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoInteligente.Application.LPR.Interfaces;
using ParqueaderoInteligente.Application.LPR.ViewModels;

namespace ParqueaderoInteligente.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class LprDashboardController : Controller
{
    private readonly ILprDashboardService _dashboard;

    public LprDashboardController(ILprDashboardService dashboard) => _dashboard = dashboard;

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _dashboard.GetDashboardAsync(ct));
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class LprCamerasController : Controller
{
    private readonly ILprCameraService _service;

    public LprCamerasController(ILprCameraService service) => _service = service;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await _service.GetAllAsync(ct));

    public IActionResult Create() => View(new LprCameraFormViewModel { Activa = true, EsPredeterminada = true });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LprCameraFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        await _service.CreateAsync(model, ct);
        TempData["Success"] = "Cámara creada.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var cam = await _service.GetByIdAsync(id, ct) ?? throw new InvalidOperationException("Cámara no encontrada");
        return View("Create", new LprCameraFormViewModel
        {
            Id = cam.Id,
            Nombre = cam.Nombre,
            Tipo = cam.Tipo,
            Url = cam.Url,
            RtspUrl = cam.RtspUrl,
            Ubicacion = cam.Ubicacion,
            Activa = cam.Activa,
            EsPredeterminada = cam.EsPredeterminada,
            ModoOperacion = cam.ModoOperacion
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(LprCameraFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Create", model);
        await _service.UpdateAsync(model, ct);
        TempData["Success"] = "Cámara actualizada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _service.DeleteAsync(id, ct);
            TempData["Success"] = "Cámara eliminada.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class LprScanController : Controller
{
    private readonly ILprCameraService _cameras;
    private readonly ILprDashboardService _dashboard;

    public LprScanController(ILprCameraService cameras, ILprDashboardService dashboard)
    {
        _cameras = cameras;
        _dashboard = dashboard;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var camaras = await _cameras.GetAllAsync(ct);
        var defaultCam = camaras.FirstOrDefault(c => c.EsPredeterminada) ?? camaras.FirstOrDefault();
        ViewBag.Dashboard = await _dashboard.GetDashboardAsync(ct);
        return View(new LprScanViewModel
        {
            CameraId = defaultCam?.Id ?? 0,
            Camaras = camaras
        });
    }
}

[Area("Admin")]
[Authorize(Policy = "EmpleadoOrAdmin")]
public class LprHistoryController : Controller
{
    private readonly ILprDetectionService _detections;

    public LprHistoryController(ILprDetectionService detections) => _detections = detections;

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _detections.GetRecentAsync(100, ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _detections.DeleteAsync(id, ct);
            TempData["Success"] = "Detección eliminada.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Domain.Entities;

namespace ParqueaderoInteligente.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IHistorialAccesoService _historial;
    private readonly IEmailService _email;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IHistorialAccesoService historial,
        IEmailService email)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _historial = historial;
        _email = email;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers.UserAgent.ToString();

        if (user == null || !user.Activo)
        {
            await _historial.RegistrarAsync(null, ip, ua, false, "Usuario no encontrado o inactivo");
            ModelState.AddModelError(string.Empty, "Credenciales inválidas.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, isPersistent: false, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            await _historial.RegistrarAsync(user.Id, ip, ua, true, "Login exitoso");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        await _historial.RegistrarAsync(user.Id, ip, ua, false, "Contraseña incorrecta");
        ModelState.AddModelError(string.Empty, "Credenciales inválidas.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            Nombre = model.Nombre,
            Documento = model.Documento,
            Telefono = model.Telefono,
            PhoneNumber = model.Telefono,
            Direccion = null,
            FechaRegistro = DateTime.UtcNow,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
            {
                var key = e.Code.Contains("Password", StringComparison.OrdinalIgnoreCase)
                    ? nameof(model.Password)
                    : string.Empty;
                ModelState.AddModelError(key, e.Description);
            }
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Cliente);
        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home", new { area = "Cliente" });
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action("ResetPassword", "Account", new { email = user.Email, token }, Request.Scheme)!;
            await _email.SendAsync(user.Email!, "Recuperar contraseña", $"Use este enlace: {link}");
        }
        ViewBag.Message = "Si el correo existe, recibirá instrucciones.";
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    public IActionResult ResetPassword(string email, string token) =>
        View(new ResetPasswordViewModel { Email = email, Token = token });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null) return RedirectToAction("Login");
        var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
        if (result.Succeeded) return RedirectToAction("Login");
        foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Action("ExternalLoginCallback", new { returnUrl });
        var props = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(props, provider);
    }

    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        if (remoteError != null) return RedirectToAction("Login");
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null) return RedirectToAction("Login");

        var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, false);
        if (result.Succeeded) return RedirectToLocal(returnUrl);

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (email == null) return RedirectToAction("Login");

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Nombre = info.Principal.Identity?.Name ?? email,
                Documento = "EXT-" + Guid.NewGuid().ToString("N")[..8],
                FechaRegistro = DateTime.UtcNow
            };
            await _userManager.CreateAsync(user);
            await _userManager.AddToRoleAsync(user, AppRoles.Cliente);
            await _userManager.AddLoginAsync(user, info);
        }

        await _signInManager.SignInAsync(user, false);
        await _historial.RegistrarAsync(user.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent, true, "Login Google");
        return RedirectToLocal(returnUrl);
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }
}

public class ForgotPasswordConfirmationController : Controller
{
    public IActionResult Index() => View();
}

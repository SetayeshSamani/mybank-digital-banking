using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers;

[Route("auth")]
public sealed class AuthController(AuthService authService) : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginRequest());
    }

    [AllowAnonymous, HttpPost("login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginRequest request,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(request);
        }

        ServiceResult<UserSummary> result =
            await authService.LoginAsync(request, cancellationToken);

        if (!result.Succeeded || result.Data == null)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(request);
        }

        await SignInAsync(result.Data, request.RememberMe);
        return LocalRedirect(
            Url.IsLocalUrl(returnUrl) ? returnUrl : "/dashboard");
    }

    [AllowAnonymous, HttpGet("register")]
    public IActionResult Register() => View(new RegisterRequest());

    [AllowAnonymous, HttpPost("register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        ServiceResult<UserSummary> result =
            await authService.RegisterAsync(request, cancellationToken);

        if (!result.Succeeded || result.Data == null)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(request);
        }

        await SignInAsync(result.Data, false);
        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize, HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInAsync(UserSummary user, bool persistent)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new(ClaimTypes.Email, user.Email)
        ];
        ClaimsIdentity identity = new(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = persistent });
    }
}

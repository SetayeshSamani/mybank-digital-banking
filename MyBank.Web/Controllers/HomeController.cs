using Microsoft.AspNetCore.Mvc;

namespace MyBank.Web.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet("/")]
    public IActionResult Index() =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Dashboard")
            : View();

    [HttpGet("/home/error")]
    public IActionResult Error() => View();
}

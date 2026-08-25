using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MyBank.Web.Controllers;

[Authorize]
public sealed class DashboardController : Controller
{
    [HttpGet("/dashboard")]
    public IActionResult Index() => View();
}

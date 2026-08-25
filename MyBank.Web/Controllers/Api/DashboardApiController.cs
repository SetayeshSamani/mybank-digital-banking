using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers.Api;

[Route("api/dashboard")]
public sealed class DashboardApiController(BankingService bankingService)
    : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        DashboardDto? dashboard = await bankingService.GetDashboardAsync(
            UserId,
            cancellationToken);

        return dashboard == null
            ? NotFound(new { success = false, message = "کاربر پیدا نشد." })
            : Ok(new { success = true, data = dashboard });
    }
}

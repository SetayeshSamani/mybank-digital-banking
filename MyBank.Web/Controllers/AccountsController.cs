using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers;

[Authorize]
[Route("accounts")]
public sealed class AccountsController(BankingService bankingService) : Controller
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        AccountDetailsDto? account = await bankingService.GetAccountDetailsAsync(
            User.GetUserId(),
            id,
            cancellationToken);

        return account == null ? NotFound() : View(account);
    }
}

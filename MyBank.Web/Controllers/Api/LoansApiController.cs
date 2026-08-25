using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers.Api;

[Route("api/loans")]
public sealed class LoansApiController(LoanService loanService)
    : ApiControllerBase
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        LoanRequest request,
        CancellationToken cancellationToken) =>
        Handle(await loanService.RequestAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("pay"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(
        PayLoanRequest request,
        CancellationToken cancellationToken) =>
        Handle(await loanService.PayInstallmentAsync(
            UserId,
            request.LoanId,
            cancellationToken));
}

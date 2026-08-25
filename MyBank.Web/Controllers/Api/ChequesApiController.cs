using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers.Api;

[Route("api/cheques")]
public sealed class ChequesApiController(ChequeService chequeService)
    : ApiControllerBase
{
    [HttpPost("book"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestBook(
        ChequeBookRequest request,
        CancellationToken cancellationToken) =>
        Handle(await chequeService.RequestBookAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("write"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Write(
        WriteChequeRequest request,
        CancellationToken cancellationToken) =>
        Handle(await chequeService.WriteAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("clear"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(
        ClearChequeRequest request,
        CancellationToken cancellationToken) =>
        Handle(await chequeService.ClearAsync(
            UserId,
            request.ChequeId,
            cancellationToken));
}

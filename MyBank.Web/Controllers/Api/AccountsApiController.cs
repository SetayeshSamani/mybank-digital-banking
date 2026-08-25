using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers.Api;

[Route("api/accounts")]
public sealed class AccountsApiController(BankingService bankingService)
    : ApiControllerBase
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateAccountRequest request,
        CancellationToken cancellationToken) =>
        Handle(await bankingService.CreateAccountAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("deposit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Deposit(
        MoneyRequest request,
        CancellationToken cancellationToken) =>
        Handle(await bankingService.DepositAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("withdraw"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(
        MoneyRequest request,
        CancellationToken cancellationToken) =>
        Handle(await bankingService.WithdrawAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("transfer"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(
        TransferRequest request,
        CancellationToken cancellationToken) =>
        Handle(await bankingService.TransferAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("card-transfer"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CardTransfer(
        CardTransferRequest request,
        CancellationToken cancellationToken) =>
        Handle(await bankingService.CardTransferAsync(
            UserId,
            request,
            cancellationToken));

    [HttpPost("card"), ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueCard(
        AccountActionRequest request,
        CancellationToken cancellationToken) =>
        Handle(await bankingService.IssueCardAsync(
            UserId,
            request.AccountId,
            cancellationToken));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;

namespace MyBank.Web.Controllers;

[Authorize]
[Route("banking")]
public sealed class BankingController : Controller
{
    [HttpGet("transfers")]
    public IActionResult Transfers() => ServicePage(new(
        "transfers",
        "انتقال وجه",
        "انتقال حسابی یا کارت‌به‌کارت را در یک فضای متمرکز و امن انجام دهید.",
        "انتقال سریع و قابل پیگیری",
        "transfer"));

    [HttpGet("cheques")]
    public IActionResult Cheques() => ServicePage(new(
        "cheques",
        "مدیریت چک‌ها",
        "دسته‌چک بگیرید، چک صادر کنید و وضعیت همه برگه‌ها را یکجا ببینید.",
        "کنترل کامل دسته‌چک",
        "cheque-book"));

    [HttpGet("loans")]
    public IActionResult Loans() => ServicePage(new(
        "loans",
        "وام و اقساط",
        "درخواست وام، مبلغ اقساط و روند بازپرداخت را از همین صفحه مدیریت کنید.",
        "تأمین مالی شفاف",
        "loan"));

    [HttpGet("transactions")]
    public IActionResult Transactions() => ServicePage(new(
        "transactions",
        "گزارش تراکنش‌ها",
        "ورودی و خروجی حساب‌های خود را با شماره پیگیری و زمان دقیق مرور کنید.",
        "گزارش مالی یکپارچه",
        null));

    private ViewResult ServicePage(BankingPageViewModel model) =>
        View("Service", model);
}

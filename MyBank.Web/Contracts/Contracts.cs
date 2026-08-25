using System.ComponentModel.DataAnnotations;
using MyBank.Web.Domain;

namespace MyBank.Web.Contracts;

public sealed record ServiceResult<T>(bool Succeeded, string Message, T? Data)
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "CA1000:Do not declare static members on generic types",
        Justification = "The factory keeps call sites strongly typed and concise.")]
    public static ServiceResult<T> Success(T data, string message) =>
        new(true, message, data);

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "CA1000:Do not declare static members on generic types",
        Justification = "The factory keeps call sites strongly typed and concise.")]
    public static ServiceResult<T> Failure(string message) =>
        new(false, message, default);
}

public sealed class RegisterRequest
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{10}$")]
    public string NationalId { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public sealed record UserSummary(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string NationalId);

public sealed class CreateAccountRequest
{
    [Required]
    public AccountType Type { get; set; }

    [Range(0, 1_000_000_000_000d)]
    public decimal InitialDeposit { get; set; }
}

public class MoneyRequest
{
    [Required]
    public Guid AccountId { get; set; }

    [Range(1, 1_000_000_000_000d)]
    public decimal Amount { get; set; }
}

public sealed class TransferRequest : MoneyRequest
{
    [Required, RegularExpression(@"^\d{14}$")]
    public string DestinationAccountNumber { get; set; } = string.Empty;
}

public sealed class CardTransferRequest
{
    [Required, RegularExpression(@"^\d{16}$")]
    public string SourceCardNumber { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{16}$")]
    public string DestinationCardNumber { get; set; } = string.Empty;

    [Range(1, 1_000_000_000_000d)]
    public decimal Amount { get; set; }
}

public class AccountActionRequest
{
    [Required]
    public Guid AccountId { get; set; }
}

public sealed class ChequeBookRequest : AccountActionRequest
{
    [Range(1, 10)]
    public int Count { get; set; }
}

public sealed class WriteChequeRequest : AccountActionRequest
{
    [Required, RegularExpression(@"^\d{14}$")]
    public string RecipientAccountNumber { get; set; } = string.Empty;

    [Range(1, 1_000_000_000_000d)]
    public decimal Amount { get; set; }
}

public sealed class ClearChequeRequest
{
    [Required]
    public Guid ChequeId { get; set; }
}

public sealed class LoanRequest : AccountActionRequest
{
    [Range(1, 1_000_000_000_000d)]
    public decimal Amount { get; set; }

    [Range(3, 36)]
    public int InstallmentCount { get; set; }
}

public sealed class PayLoanRequest
{
    [Required]
    public Guid LoanId { get; set; }
}

public sealed record CardDto(
    Guid Id,
    string CardNumber,
    DateTime ExpiresAt);

public sealed record AccountDto(
    Guid Id,
    string AccountNumber,
    AccountType Type,
    string TypeTitle,
    decimal Balance,
    decimal InterestRate,
    DateTime CreatedAt,
    CardDto? Card);

public sealed record TransactionDto(
    Guid Id,
    TransactionType Type,
    string TypeTitle,
    decimal Amount,
    string Description,
    string ReferenceNumber,
    bool IsIncoming,
    DateTime CreatedAt);

public sealed record ChequeDto(
    Guid Id,
    string SerialNumber,
    string AccountNumber,
    decimal Amount,
    ChequeStatus Status,
    string StatusTitle,
    DateTime IssuedAt);

public sealed record LoanDto(
    Guid Id,
    string AccountNumber,
    decimal PrincipalAmount,
    decimal RemainingAmount,
    decimal InstallmentAmount,
    int InstallmentCount,
    int PaidInstallments,
    LoanStatus Status,
    DateTime IssuedAt);

public sealed record DashboardDto(
    UserSummary User,
    decimal TotalBalance,
    int ActiveLoanCount,
    int AvailableChequeCount,
    IReadOnlyList<AccountDto> Accounts,
    IReadOnlyList<TransactionDto> Transactions,
    IReadOnlyList<LoanDto> Loans,
    IReadOnlyList<ChequeDto> Cheques);

public sealed record AccountDetailsDto(
    AccountDto Account,
    IReadOnlyList<TransactionDto> Transactions,
    IReadOnlyList<LoanDto> Loans,
    IReadOnlyList<ChequeDto> Cheques,
    decimal TotalIncoming,
    decimal TotalOutgoing);

public sealed record BankingPageViewModel(
    string Key,
    string Title,
    string Description,
    string Eyebrow,
    string? InitialAction);

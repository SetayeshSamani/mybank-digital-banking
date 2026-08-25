namespace MyBank.Web.Domain;

public enum AccountType
{
    Current = 1,
    QarzAlHasanah = 2,
    ShortTermDeposit = 3,
    LongTermDeposit = 4
}

public enum TransactionType
{
    InitialDeposit = 1,
    Deposit = 2,
    Withdrawal = 3,
    Transfer = 4,
    CardTransfer = 5,
    Cheque = 6,
    LoanDisbursement = 7,
    LoanPayment = 8
}

public enum ChequeStatus
{
    Available = 1,
    Written = 2,
    Cleared = 3
}

public enum LoanStatus
{
    Active = 1,
    Paid = 2
}

public sealed class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<BankAccount> Accounts { get; set; } = [];
}

public sealed class BankAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public AppUser Owner { get; set; } = null!;
    public string AccountNumber { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public decimal Balance { get; set; }
    public decimal InterestRate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public BankCard? Card { get; set; }
    public List<Cheque> Cheques { get; set; } = [];
    public List<Loan> Loans { get; set; } = [];
}

public sealed class BankCard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public BankAccount Account { get; set; } = null!;
    public string CardNumber { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class BankTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? SourceAccountId { get; set; }
    public Guid? DestinationAccountId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Cheque
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public BankAccount Account { get; set; } = null!;
    public string SerialNumber { get; set; } = string.Empty;
    public Guid? RecipientAccountId { get; set; }
    public decimal Amount { get; set; }
    public ChequeStatus Status { get; set; } = ChequeStatus.Available;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? WrittenAt { get; set; }
    public DateTime? ClearedAt { get; set; }
}

public sealed class Loan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public BankAccount Account { get; set; } = null!;
    public decimal PrincipalAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public decimal InstallmentAmount { get; set; }
    public int InstallmentCount { get; set; }
    public int PaidInstallments { get; set; }
    public LoanStatus Status { get; set; } = LoanStatus.Active;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
}

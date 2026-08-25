using Microsoft.EntityFrameworkCore;
using MyBank.Web.Contracts;
using MyBank.Web.Data;
using MyBank.Web.Domain;

namespace MyBank.Web.Services;

public sealed class BankingService(BankDbContext db)
{
    public async Task<DashboardDto?> GetDashboardAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        AppUser? user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);

        if (user == null)
        {
            return null;
        }

        List<BankAccount> accounts = await db.Accounts.AsNoTracking()
            .Include(account => account.Card)
            .Where(account => account.OwnerId == userId)
            .OrderBy(account => account.CreatedAt)
            .ToListAsync(cancellationToken);

        Guid[] accountIds = accounts.Select(account => account.Id).ToArray();
        List<BankTransaction> transactions = await db.Transactions.AsNoTracking()
            .Where(transaction =>
                (transaction.SourceAccountId.HasValue &&
                 accountIds.Contains(transaction.SourceAccountId.Value)) ||
                (transaction.DestinationAccountId.HasValue &&
                 accountIds.Contains(transaction.DestinationAccountId.Value)))
            .OrderByDescending(transaction => transaction.CreatedAt)
            .Take(12)
            .ToListAsync(cancellationToken);

        List<Loan> loans = await db.Loans.AsNoTracking()
            .Include(loan => loan.Account)
            .Where(loan => accountIds.Contains(loan.AccountId))
            .OrderByDescending(loan => loan.IssuedAt)
            .ToListAsync(cancellationToken);

        List<Cheque> cheques = await db.Cheques.AsNoTracking()
            .Include(cheque => cheque.Account)
            .Where(cheque => accountIds.Contains(cheque.AccountId))
            .OrderByDescending(cheque => cheque.IssuedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        return new DashboardDto(
            new UserSummary(
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                user.NationalId),
            accounts.Sum(account => account.Balance),
            loans.Count(loan => loan.Status == LoanStatus.Active),
            cheques.Count(cheque => cheque.Status == ChequeStatus.Available),
            accounts.Select(ToAccountDto).ToList(),
            transactions.Select(transaction =>
                ToTransactionDto(transaction, accountIds)).ToList(),
            loans.Select(ToLoanDto).ToList(),
            cheques.Select(ToChequeDto).ToList());
    }

    public async Task<AccountDetailsDto?> GetAccountDetailsAsync(
        Guid userId,
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await db.Accounts.AsNoTracking()
            .Include(item => item.Card)
            .SingleOrDefaultAsync(
                item => item.Id == accountId && item.OwnerId == userId,
                cancellationToken);

        if (account == null)
        {
            return null;
        }

        List<BankTransaction> transactions = await db.Transactions.AsNoTracking()
            .Where(item =>
                item.SourceAccountId == accountId ||
                item.DestinationAccountId == accountId)
            .OrderByDescending(item => item.CreatedAt)
            .Take(30)
            .ToListAsync(cancellationToken);

        List<Loan> loans = await db.Loans.AsNoTracking()
            .Include(item => item.Account)
            .Where(item => item.AccountId == accountId)
            .OrderByDescending(item => item.IssuedAt)
            .ToListAsync(cancellationToken);

        List<Cheque> cheques = await db.Cheques.AsNoTracking()
            .Include(item => item.Account)
            .Where(item => item.AccountId == accountId)
            .OrderByDescending(item => item.IssuedAt)
            .Take(30)
            .ToListAsync(cancellationToken);

        return new AccountDetailsDto(
            ToAccountDto(account),
            transactions.Select(item =>
                ToTransactionDto(item, [accountId])).ToList(),
            loans.Select(ToLoanDto).ToList(),
            cheques.Select(ToChequeDto).ToList(),
            transactions
                .Where(item => item.DestinationAccountId == accountId)
                .Sum(item => item.Amount),
            transactions
                .Where(item => item.SourceAccountId == accountId)
                .Sum(item => item.Amount));
    }

    public async Task<ServiceResult<AccountDto>> CreateAccountAsync(
        Guid userId,
        CreateAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Type))
        {
            return ServiceResult<AccountDto>.Failure("نوع حساب معتبر نیست.");
        }

        if (request.InitialDeposit < 0)
        {
            return ServiceResult<AccountDto>.Failure("موجودی اولیه نمی‌تواند منفی باشد.");
        }

        bool userExists = await db.Users.AnyAsync(
            user => user.Id == userId,
            cancellationToken);

        if (!userExists)
        {
            return ServiceResult<AccountDto>.Failure("کاربر پیدا نشد.");
        }

        if (request.Type == AccountType.Current &&
            await db.Accounts.AnyAsync(
                account => account.OwnerId == userId &&
                           account.Type == AccountType.Current,
                cancellationToken))
        {
            return ServiceResult<AccountDto>.Failure(
                "برای هر کاربر فقط یک حساب جاری مجاز است.");
        }

        BankAccount account = new()
        {
            OwnerId = userId,
            Type = request.Type,
            AccountNumber = await GenerateAccountNumberAsync(cancellationToken),
            Balance = request.InitialDeposit,
            InterestRate = request.Type switch
            {
                AccountType.ShortTermDeposit => 10,
                AccountType.LongTermDeposit => 18,
                _ => 0
            }
        };

        db.Accounts.Add(account);

        if (request.InitialDeposit > 0)
        {
            db.Transactions.Add(NewTransaction(
                null,
                account.Id,
                TransactionType.InitialDeposit,
                request.InitialDeposit,
                "واریز اولیه افتتاح حساب"));
        }

        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<AccountDto>.Success(
            ToAccountDto(account),
            "حساب بانکی با موفقیت افتتاح شد.");
    }

    public async Task<ServiceResult<TransactionDto>> DepositAsync(
        Guid userId,
        MoneyRequest request,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await FindOwnedAccountAsync(
            userId,
            request.AccountId,
            cancellationToken);

        if (account == null)
        {
            return ServiceResult<TransactionDto>.Failure("حساب موردنظر پیدا نشد.");
        }

        if (request.Amount <= 0)
        {
            return ServiceResult<TransactionDto>.Failure("مبلغ واریز باید بیشتر از صفر باشد.");
        }

        account.Balance += request.Amount;
        BankTransaction transaction = NewTransaction(
            null,
            account.Id,
            TransactionType.Deposit,
            request.Amount,
            "واریز نقدی به حساب");
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<TransactionDto>.Success(
            ToTransactionDto(transaction, [account.Id]),
            "واریز با موفقیت انجام شد.");
    }

    public async Task<ServiceResult<TransactionDto>> WithdrawAsync(
        Guid userId,
        MoneyRequest request,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await FindOwnedAccountAsync(
            userId,
            request.AccountId,
            cancellationToken);

        if (account == null)
        {
            return ServiceResult<TransactionDto>.Failure("حساب موردنظر پیدا نشد.");
        }

        if (request.Amount <= 0)
        {
            return ServiceResult<TransactionDto>.Failure("مبلغ برداشت باید بیشتر از صفر باشد.");
        }

        if (account.Balance < request.Amount)
        {
            return ServiceResult<TransactionDto>.Failure("موجودی حساب کافی نیست.");
        }

        account.Balance -= request.Amount;
        BankTransaction transaction = NewTransaction(
            account.Id,
            null,
            TransactionType.Withdrawal,
            request.Amount,
            "برداشت از حساب");
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<TransactionDto>.Success(
            ToTransactionDto(transaction, [account.Id]),
            "برداشت با موفقیت انجام شد.");
    }

    public async Task<ServiceResult<TransactionDto>> TransferAsync(
        Guid userId,
        TransferRequest request,
        CancellationToken cancellationToken = default)
    {
        BankAccount? source = await FindOwnedAccountAsync(
            userId,
            request.AccountId,
            cancellationToken);

        if (source == null)
        {
            return ServiceResult<TransactionDto>.Failure("حساب مبدأ پیدا نشد.");
        }

        BankAccount? destination = await db.Accounts.SingleOrDefaultAsync(
            account => account.AccountNumber == request.DestinationAccountNumber,
            cancellationToken);

        if (destination == null)
        {
            return ServiceResult<TransactionDto>.Failure("حساب مقصد پیدا نشد.");
        }

        return await TransferBetweenAccountsAsync(
            source,
            destination,
            request.Amount,
            TransactionType.Transfer,
            "انتقال حساب به حساب",
            cancellationToken);
    }

    public async Task<ServiceResult<TransactionDto>> CardTransferAsync(
        Guid userId,
        CardTransferRequest request,
        CancellationToken cancellationToken = default)
    {
        BankCard? sourceCard = await db.Cards
            .Include(card => card.Account)
            .SingleOrDefaultAsync(
                card => card.CardNumber == request.SourceCardNumber,
                cancellationToken);

        if (sourceCard?.Account.OwnerId != userId)
        {
            return ServiceResult<TransactionDto>.Failure("کارت مبدأ پیدا نشد.");
        }

        BankCard? destinationCard = await db.Cards
            .Include(card => card.Account)
            .SingleOrDefaultAsync(
                card => card.CardNumber == request.DestinationCardNumber,
                cancellationToken);

        if (destinationCard == null)
        {
            return ServiceResult<TransactionDto>.Failure("کارت مقصد پیدا نشد.");
        }

        return await TransferBetweenAccountsAsync(
            sourceCard.Account,
            destinationCard.Account,
            request.Amount,
            TransactionType.CardTransfer,
            "انتقال کارت به کارت",
            cancellationToken);
    }

    public async Task<ServiceResult<CardDto>> IssueCardAsync(
        Guid userId,
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await db.Accounts
            .Include(item => item.Card)
            .SingleOrDefaultAsync(
                item => item.Id == accountId && item.OwnerId == userId,
                cancellationToken);

        if (account == null)
        {
            return ServiceResult<CardDto>.Failure("حساب موردنظر پیدا نشد.");
        }

        if (account.Type is not AccountType.Current and not AccountType.QarzAlHasanah)
        {
            return ServiceResult<CardDto>.Failure(
                "کارت فقط برای حساب جاری یا قرض‌الحسنه صادر می‌شود.");
        }

        if (account.Card != null)
        {
            return ServiceResult<CardDto>.Failure("این حساب قبلاً کارت بانکی دارد.");
        }

        BankCard card = new()
        {
            AccountId = account.Id,
            CardNumber = await GenerateCardNumberAsync(cancellationToken),
            ExpiresAt = DateTime.UtcNow.AddYears(5)
        };

        db.Cards.Add(card);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<CardDto>.Success(
            new CardDto(card.Id, card.CardNumber, card.ExpiresAt),
            "کارت بانکی با موفقیت صادر شد.");
    }

    private async Task<ServiceResult<TransactionDto>> TransferBetweenAccountsAsync(
        BankAccount source,
        BankAccount destination,
        decimal amount,
        TransactionType type,
        string description,
        CancellationToken cancellationToken)
    {
        if (source.Id == destination.Id)
        {
            return ServiceResult<TransactionDto>.Failure(
                "حساب مبدأ و مقصد نمی‌توانند یکسان باشند.");
        }

        if (amount <= 0)
        {
            return ServiceResult<TransactionDto>.Failure(
                "مبلغ انتقال باید بیشتر از صفر باشد.");
        }

        if (source.Balance < amount)
        {
            return ServiceResult<TransactionDto>.Failure("موجودی حساب کافی نیست.");
        }

        await using var transactionScope =
            await db.Database.BeginTransactionAsync(cancellationToken);

        source.Balance -= amount;
        destination.Balance += amount;
        BankTransaction transaction = NewTransaction(
            source.Id,
            destination.Id,
            type,
            amount,
            description);
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(cancellationToken);
        await transactionScope.CommitAsync(cancellationToken);

        return ServiceResult<TransactionDto>.Success(
            ToTransactionDto(transaction, [source.Id]),
            "انتقال وجه با موفقیت انجام شد.");
    }

    private Task<BankAccount?> FindOwnedAccountAsync(
        Guid userId,
        Guid accountId,
        CancellationToken cancellationToken) =>
        db.Accounts.SingleOrDefaultAsync(
            account => account.Id == accountId && account.OwnerId == userId,
            cancellationToken);

    private async Task<string> GenerateAccountNumberAsync(
        CancellationToken cancellationToken)
    {
        string number;
        do
        {
            number = NumberGenerator.Numeric(14, "10");
        }
        while (await db.Accounts.AnyAsync(
            account => account.AccountNumber == number,
            cancellationToken));

        return number;
    }

    private async Task<string> GenerateCardNumberAsync(
        CancellationToken cancellationToken)
    {
        string number;
        do
        {
            number = NumberGenerator.Numeric(16, "621986");
        }
        while (await db.Cards.AnyAsync(
            card => card.CardNumber == number,
            cancellationToken));

        return number;
    }

    internal static BankTransaction NewTransaction(
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        TransactionType type,
        decimal amount,
        string description) =>
        new()
        {
            SourceAccountId = sourceAccountId,
            DestinationAccountId = destinationAccountId,
            Type = type,
            Amount = amount,
            Description = description,
            ReferenceNumber = NumberGenerator.Reference()
        };

    internal static AccountDto ToAccountDto(BankAccount account) =>
        new(
            account.Id,
            account.AccountNumber,
            account.Type,
            AccountTypeTitle(account.Type),
            account.Balance,
            account.InterestRate,
            account.CreatedAt,
            account.Card == null
                ? null
                : new CardDto(
                    account.Card.Id,
                    account.Card.CardNumber,
                    account.Card.ExpiresAt));

    internal static TransactionDto ToTransactionDto(
        BankTransaction transaction,
        IReadOnlyCollection<Guid> ownedAccountIds) =>
        new(
            transaction.Id,
            transaction.Type,
            TransactionTypeTitle(transaction.Type),
            transaction.Amount,
            transaction.Description,
            transaction.ReferenceNumber,
            transaction.DestinationAccountId.HasValue &&
                ownedAccountIds.Contains(transaction.DestinationAccountId.Value),
            transaction.CreatedAt);

    internal static LoanDto ToLoanDto(Loan loan) =>
        new(
            loan.Id,
            loan.Account.AccountNumber,
            loan.PrincipalAmount,
            loan.RemainingAmount,
            loan.InstallmentAmount,
            loan.InstallmentCount,
            loan.PaidInstallments,
            loan.Status,
            loan.IssuedAt);

    internal static ChequeDto ToChequeDto(Cheque cheque) =>
        new(
            cheque.Id,
            cheque.SerialNumber,
            cheque.Account.AccountNumber,
            cheque.Amount,
            cheque.Status,
            ChequeStatusTitle(cheque.Status),
            cheque.IssuedAt);

    private static string AccountTypeTitle(AccountType type) => type switch
    {
        AccountType.Current => "حساب جاری",
        AccountType.QarzAlHasanah => "حساب قرض‌الحسنه",
        AccountType.ShortTermDeposit => "سپرده کوتاه‌مدت",
        AccountType.LongTermDeposit => "سپرده بلندمدت",
        _ => "نامشخص"
    };

    private static string TransactionTypeTitle(TransactionType type) => type switch
    {
        TransactionType.InitialDeposit => "واریز اولیه",
        TransactionType.Deposit => "واریز",
        TransactionType.Withdrawal => "برداشت",
        TransactionType.Transfer => "انتقال وجه",
        TransactionType.CardTransfer => "کارت‌به‌کارت",
        TransactionType.Cheque => "تسویه چک",
        TransactionType.LoanDisbursement => "پرداخت وام",
        TransactionType.LoanPayment => "قسط وام",
        _ => "تراکنش"
    };

    private static string ChequeStatusTitle(ChequeStatus status) => status switch
    {
        ChequeStatus.Available => "آماده استفاده",
        ChequeStatus.Written => "صادرشده",
        ChequeStatus.Cleared => "پاس‌شده",
        _ => "نامشخص"
    };
}

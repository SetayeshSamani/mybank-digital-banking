using Microsoft.EntityFrameworkCore;
using MyBank.Web.Contracts;
using MyBank.Web.Data;
using MyBank.Web.Domain;

namespace MyBank.Web.Services;

public sealed class LoanService(BankDbContext db)
{
    private const decimal BaseLoanLimit = 50_000_000m;

    public async Task<ServiceResult<LoanDto>> RequestAsync(
        Guid userId,
        LoanRequest request,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await db.Accounts.SingleOrDefaultAsync(
            item => item.Id == request.AccountId && item.OwnerId == userId,
            cancellationToken);

        if (account == null)
        {
            return ServiceResult<LoanDto>.Failure("حساب موردنظر پیدا نشد.");
        }

        if (account.Type != AccountType.QarzAlHasanah)
        {
            return ServiceResult<LoanDto>.Failure(
                "وام در این نسخه فقط به حساب قرض‌الحسنه پرداخت می‌شود.");
        }

        if (request.Amount <= 0)
        {
            return ServiceResult<LoanDto>.Failure("مبلغ وام باید بیشتر از صفر باشد.");
        }

        if (request.InstallmentCount is < 3 or > 36)
        {
            return ServiceResult<LoanDto>.Failure(
                "تعداد اقساط باید بین 3 تا 36 ماه باشد.");
        }

        bool hasActiveLoan = await db.Loans.AnyAsync(
            loan => loan.AccountId == account.Id && loan.Status == LoanStatus.Active,
            cancellationToken);

        if (hasActiveLoan)
        {
            return ServiceResult<LoanDto>.Failure(
                "این حساب یک وام فعال دارد؛ ابتدا آن را تسویه کنید.");
        }

        decimal loanLimit = Math.Max(BaseLoanLimit, account.Balance * 3);
        if (request.Amount > loanLimit)
        {
            return ServiceResult<LoanDto>.Failure(
                $"سقف وام قابل پرداخت برای این حساب {loanLimit:N0} تومان است.");
        }

        decimal installmentAmount = decimal.Round(
            request.Amount / request.InstallmentCount,
            0,
            MidpointRounding.AwayFromZero);

        await using var transactionScope =
            await db.Database.BeginTransactionAsync(cancellationToken);

        Loan loan = new()
        {
            AccountId = account.Id,
            Account = account,
            PrincipalAmount = request.Amount,
            RemainingAmount = request.Amount,
            InstallmentAmount = installmentAmount,
            InstallmentCount = request.InstallmentCount
        };
        account.Balance += request.Amount;
        db.Loans.Add(loan);
        db.Transactions.Add(BankingService.NewTransaction(
            null,
            account.Id,
            TransactionType.LoanDisbursement,
            request.Amount,
            $"پرداخت وام {request.InstallmentCount} ماهه"));
        await db.SaveChangesAsync(cancellationToken);
        await transactionScope.CommitAsync(cancellationToken);

        return ServiceResult<LoanDto>.Success(
            BankingService.ToLoanDto(loan),
            "وام با موفقیت به حساب واریز شد.");
    }

    public async Task<ServiceResult<LoanDto>> PayInstallmentAsync(
        Guid userId,
        Guid loanId,
        CancellationToken cancellationToken = default)
    {
        Loan? loan = await db.Loans
            .Include(item => item.Account)
            .SingleOrDefaultAsync(
                item => item.Id == loanId && item.Account.OwnerId == userId,
                cancellationToken);

        if (loan == null)
        {
            return ServiceResult<LoanDto>.Failure("وام موردنظر پیدا نشد.");
        }

        if (loan.Status == LoanStatus.Paid || loan.RemainingAmount <= 0)
        {
            return ServiceResult<LoanDto>.Failure("این وام قبلاً تسویه شده است.");
        }

        decimal payment = Math.Min(loan.InstallmentAmount, loan.RemainingAmount);
        if (loan.Account.Balance < payment)
        {
            return ServiceResult<LoanDto>.Failure("موجودی حساب برای پرداخت قسط کافی نیست.");
        }

        await using var transactionScope =
            await db.Database.BeginTransactionAsync(cancellationToken);

        loan.Account.Balance -= payment;
        loan.RemainingAmount -= payment;
        loan.PaidInstallments++;

        if (loan.RemainingAmount <= 0)
        {
            loan.RemainingAmount = 0;
            loan.Status = LoanStatus.Paid;
        }

        db.Transactions.Add(BankingService.NewTransaction(
            loan.AccountId,
            null,
            TransactionType.LoanPayment,
            payment,
            $"پرداخت قسط وام {loan.Id.ToString()[..8]}"));
        await db.SaveChangesAsync(cancellationToken);
        await transactionScope.CommitAsync(cancellationToken);

        return ServiceResult<LoanDto>.Success(
            BankingService.ToLoanDto(loan),
            loan.Status == LoanStatus.Paid
                ? "وام به‌طور کامل تسویه شد."
                : "قسط با موفقیت پرداخت شد.");
    }
}

using Microsoft.EntityFrameworkCore;
using MyBank.Web.Contracts;
using MyBank.Web.Data;
using MyBank.Web.Domain;

namespace MyBank.Web.Services;

public sealed class ChequeService(BankDbContext db)
{
    public async Task<ServiceResult<IReadOnlyList<ChequeDto>>> RequestBookAsync(
        Guid userId,
        ChequeBookRequest request,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await db.Accounts.SingleOrDefaultAsync(
            item => item.Id == request.AccountId && item.OwnerId == userId,
            cancellationToken);

        if (account == null)
        {
            return ServiceResult<IReadOnlyList<ChequeDto>>.Failure(
                "حساب موردنظر پیدا نشد.");
        }

        if (account.Type != AccountType.Current)
        {
            return ServiceResult<IReadOnlyList<ChequeDto>>.Failure(
                "دسته‌چک فقط برای حساب جاری صادر می‌شود.");
        }

        if (request.Count is < 1 or > 10)
        {
            return ServiceResult<IReadOnlyList<ChequeDto>>.Failure(
                "تعداد برگه‌های درخواستی باید بین 1 تا 10 باشد.");
        }

        int availableCount = await db.Cheques.CountAsync(
            cheque => cheque.AccountId == account.Id &&
                       cheque.Status == ChequeStatus.Available,
            cancellationToken);

        if (availableCount + request.Count > 10)
        {
            return ServiceResult<IReadOnlyList<ChequeDto>>.Failure(
                $"حداکثر 10 برگه استفاده‌نشده مجاز است؛ اکنون {availableCount} برگه دارید.");
        }

        List<Cheque> cheques = [];
        for (int index = 0; index < request.Count; index++)
        {
            cheques.Add(new Cheque
            {
                AccountId = account.Id,
                Account = account,
                SerialNumber = await GenerateSerialAsync(cancellationToken)
            });
        }

        db.Cheques.AddRange(cheques);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<ChequeDto>>.Success(
            cheques.Select(BankingService.ToChequeDto).ToList(),
            $"دسته‌چک {request.Count} برگی صادر شد.");
    }

    public async Task<ServiceResult<ChequeDto>> WriteAsync(
        Guid userId,
        WriteChequeRequest request,
        CancellationToken cancellationToken = default)
    {
        BankAccount? account = await db.Accounts.SingleOrDefaultAsync(
            item => item.Id == request.AccountId && item.OwnerId == userId,
            cancellationToken);

        if (account == null)
        {
            return ServiceResult<ChequeDto>.Failure("حساب مبدأ پیدا نشد.");
        }

        if (account.Type != AccountType.Current)
        {
            return ServiceResult<ChequeDto>.Failure(
                "صدور چک فقط از حساب جاری امکان‌پذیر است.");
        }

        if (request.Amount <= 0)
        {
            return ServiceResult<ChequeDto>.Failure("مبلغ چک باید بیشتر از صفر باشد.");
        }

        BankAccount? recipient = await db.Accounts.SingleOrDefaultAsync(
            item => item.AccountNumber == request.RecipientAccountNumber,
            cancellationToken);

        if (recipient == null)
        {
            return ServiceResult<ChequeDto>.Failure("حساب گیرنده پیدا نشد.");
        }

        if (recipient.Id == account.Id)
        {
            return ServiceResult<ChequeDto>.Failure(
                "حساب صادرکننده و گیرنده نمی‌توانند یکسان باشند.");
        }

        Cheque? cheque = await db.Cheques
            .Where(item => item.AccountId == account.Id &&
                           item.Status == ChequeStatus.Available)
            .OrderBy(item => item.IssuedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (cheque == null)
        {
            return ServiceResult<ChequeDto>.Failure(
                "برگه چک استفاده‌نشده‌ای برای این حساب وجود ندارد.");
        }

        cheque.Account = account;
        cheque.RecipientAccountId = recipient.Id;
        cheque.Amount = request.Amount;
        cheque.Status = ChequeStatus.Written;
        cheque.WrittenAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ChequeDto>.Success(
            BankingService.ToChequeDto(cheque),
            $"چک شماره {cheque.SerialNumber} صادر شد.");
    }

    public async Task<ServiceResult<ChequeDto>> ClearAsync(
        Guid userId,
        Guid chequeId,
        CancellationToken cancellationToken = default)
    {
        Cheque? cheque = await db.Cheques
            .Include(item => item.Account)
            .SingleOrDefaultAsync(
                item => item.Id == chequeId && item.Account.OwnerId == userId,
                cancellationToken);

        if (cheque == null)
        {
            return ServiceResult<ChequeDto>.Failure("چک موردنظر پیدا نشد.");
        }

        if (cheque.Status == ChequeStatus.Available)
        {
            return ServiceResult<ChequeDto>.Failure("این برگه هنوز صادر نشده است.");
        }

        if (cheque.Status == ChequeStatus.Cleared)
        {
            return ServiceResult<ChequeDto>.Failure("این چک قبلاً پاس شده است.");
        }

        BankAccount? recipient = cheque.RecipientAccountId.HasValue
            ? await db.Accounts.SingleOrDefaultAsync(
                account => account.Id == cheque.RecipientAccountId.Value,
                cancellationToken)
            : null;

        if (recipient == null)
        {
            return ServiceResult<ChequeDto>.Failure("حساب گیرنده چک پیدا نشد.");
        }

        if (cheque.Account.Balance < cheque.Amount)
        {
            return ServiceResult<ChequeDto>.Failure("موجودی حساب برای پاس‌کردن چک کافی نیست.");
        }

        await using var transactionScope =
            await db.Database.BeginTransactionAsync(cancellationToken);

        cheque.Account.Balance -= cheque.Amount;
        recipient.Balance += cheque.Amount;
        cheque.Status = ChequeStatus.Cleared;
        cheque.ClearedAt = DateTime.UtcNow;
        db.Transactions.Add(BankingService.NewTransaction(
            cheque.AccountId,
            recipient.Id,
            TransactionType.Cheque,
            cheque.Amount,
            $"تسویه چک {cheque.SerialNumber}"));
        await db.SaveChangesAsync(cancellationToken);
        await transactionScope.CommitAsync(cancellationToken);

        return ServiceResult<ChequeDto>.Success(
            BankingService.ToChequeDto(cheque),
            "چک با موفقیت پاس شد.");
    }

    private async Task<string> GenerateSerialAsync(
        CancellationToken cancellationToken)
    {
        string serial;
        do
        {
            serial = $"CH{NumberGenerator.Numeric(10)}";
        }
        while (await db.Cheques.AnyAsync(
            cheque => cheque.SerialNumber == serial,
            cancellationToken));

        return serial;
    }
}

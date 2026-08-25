using Microsoft.EntityFrameworkCore;
using MyBank.Web.Domain;
using MyBank.Web.Services;

namespace MyBank.Web.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        BankDbContext db = scope.ServiceProvider.GetRequiredService<BankDbContext>();
        PasswordHasher passwordHasher =
            scope.ServiceProvider.GetRequiredService<PasswordHasher>();

        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync())
        {
            return;
        }

        (string hash, string salt) = passwordHasher.Hash("Demo1234");
        AppUser user = new()
        {
            FirstName = "کاربر",
            LastName = "آزمایشی",
            NationalId = "0012345678",
            Email = "demo@mybank.local",
            PasswordHash = hash,
            PasswordSalt = salt
        };

        BankAccount current = new()
        {
            Owner = user,
            AccountNumber = "10000000000001",
            Type = AccountType.Current,
            Balance = 82_450_000m
        };
        BankAccount qarz = new()
        {
            Owner = user,
            AccountNumber = "10000000000002",
            Type = AccountType.QarzAlHasanah,
            Balance = 34_200_000m
        };
        BankCard currentCard = new()
        {
            Account = current,
            CardNumber = "6219861012345678",
            ExpiresAt = DateTime.UtcNow.AddYears(4)
        };
        BankCard qarzCard = new()
        {
            Account = qarz,
            CardNumber = "6219861098765432",
            ExpiresAt = DateTime.UtcNow.AddYears(4)
        };

        db.AddRange(user, current, qarz, currentCard, qarzCard);
        db.Transactions.AddRange(
            BankingService.NewTransaction(
                null, current.Id, TransactionType.InitialDeposit,
                80_000_000m, "واریز اولیه افتتاح حساب"),
            BankingService.NewTransaction(
                null, current.Id, TransactionType.Deposit,
                5_000_000m, "واریز نقدی به حساب"),
            BankingService.NewTransaction(
                current.Id, qarz.Id, TransactionType.Transfer,
                2_550_000m, "انتقال حساب به حساب"),
            BankingService.NewTransaction(
                null, qarz.Id, TransactionType.InitialDeposit,
                31_650_000m, "واریز اولیه افتتاح حساب"));

        for (int index = 0; index < 3; index++)
        {
            db.Cheques.Add(new Cheque
            {
                Account = current,
                SerialNumber = $"CH14050100{index + 1:00}"
            });
        }

        await db.SaveChangesAsync();
    }
}

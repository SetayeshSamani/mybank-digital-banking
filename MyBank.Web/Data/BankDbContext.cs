using Microsoft.EntityFrameworkCore;
using MyBank.Web.Domain;

namespace MyBank.Web.Data;

public sealed class BankDbContext(DbContextOptions<BankDbContext> options)
    : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<BankAccount> Accounts => Set<BankAccount>();
    public DbSet<BankCard> Cards => Set<BankCard>();
    public DbSet<BankTransaction> Transactions => Set<BankTransaction>();
    public DbSet<Cheque> Cheques => Set<Cheque>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasIndex(user => user.Email).IsUnique();
            entity.HasIndex(user => user.NationalId).IsUnique();
            entity.Property(user => user.Email).HasMaxLength(180);
            entity.Property(user => user.NationalId).HasMaxLength(10);
        });

        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.HasIndex(account => account.AccountNumber).IsUnique();
            entity.Property(account => account.AccountNumber).HasMaxLength(14);
            entity.Property(account => account.Balance).HasPrecision(18, 2);
            entity.Property(account => account.InterestRate).HasPrecision(5, 2);
            entity.HasOne(account => account.Owner)
                .WithMany(user => user.Accounts)
                .HasForeignKey(account => account.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BankCard>(entity =>
        {
            entity.HasIndex(card => card.CardNumber).IsUnique();
            entity.HasIndex(card => card.AccountId).IsUnique();
            entity.Property(card => card.CardNumber).HasMaxLength(16);
            entity.HasOne(card => card.Account)
                .WithOne(account => account.Card)
                .HasForeignKey<BankCard>(card => card.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BankTransaction>(entity =>
        {
            entity.HasIndex(transaction => transaction.ReferenceNumber).IsUnique();
            entity.HasIndex(transaction => transaction.CreatedAt);
            entity.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            entity.Property(transaction => transaction.ReferenceNumber).HasMaxLength(32);
        });

        modelBuilder.Entity<Cheque>(entity =>
        {
            entity.HasIndex(cheque => cheque.SerialNumber).IsUnique();
            entity.Property(cheque => cheque.Amount).HasPrecision(18, 2);
            entity.HasOne(cheque => cheque.Account)
                .WithMany(account => account.Cheques)
                .HasForeignKey(cheque => cheque.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.Property(loan => loan.PrincipalAmount).HasPrecision(18, 2);
            entity.Property(loan => loan.RemainingAmount).HasPrecision(18, 2);
            entity.Property(loan => loan.InstallmentAmount).HasPrecision(18, 2);
            entity.HasOne(loan => loan.Account)
                .WithMany(account => account.Loans)
                .HasForeignKey(loan => loan.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

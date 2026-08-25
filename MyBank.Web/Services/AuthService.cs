using Microsoft.EntityFrameworkCore;
using MyBank.Web.Contracts;
using MyBank.Web.Data;
using MyBank.Web.Domain;

namespace MyBank.Web.Services;

public sealed class AuthService(BankDbContext db, PasswordHasher passwordHasher)
{
    public async Task<ServiceResult<UserSummary>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        string email = request.Email.Trim().ToLowerInvariant();
        string nationalId = request.NationalId.Trim();

        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return ServiceResult<UserSummary>.Failure("این ایمیل قبلاً ثبت شده است.");
        }

        if (await db.Users.AnyAsync(user => user.NationalId == nationalId, cancellationToken))
        {
            return ServiceResult<UserSummary>.Failure("این کد ملی قبلاً ثبت شده است.");
        }

        (string hash, string salt) = passwordHasher.Hash(request.Password);
        AppUser user = new()
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            NationalId = nationalId,
            Email = email,
            PasswordHash = hash,
            PasswordSalt = salt
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserSummary>.Success(
            ToSummary(user),
            "حساب کاربری با موفقیت ساخته شد.");
    }

    public async Task<ServiceResult<UserSummary>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        string email = request.Email.Trim().ToLowerInvariant();
        AppUser? user = await db.Users.SingleOrDefaultAsync(
            item => item.Email == email,
            cancellationToken);

        if (user == null ||
            !passwordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            return ServiceResult<UserSummary>.Failure("ایمیل یا رمز عبور صحیح نیست.");
        }

        return ServiceResult<UserSummary>.Success(ToSummary(user), "ورود موفق بود.");
    }

    private static UserSummary ToSummary(AppUser user) =>
        new(user.Id, user.FirstName, user.LastName, user.Email, user.NationalId);
}

using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManagerApi.Data;
using TaskManagerApi.Dtos;
using TaskManagerApi.Models;

namespace TaskManagerApi.Services;

public interface IAuthService
{
    /// <summary>Returns null when the email is already registered.</summary>
    Task<AuthResponse?> RegisterAsync(RegisterRequest request, CancellationToken ct);

    /// <summary>Returns null when the email or password is wrong.</summary>
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct);
}

public class AuthService(AppDbContext db, IPasswordHasher<User> hasher, ITokenService tokens) : IAuthService
{
    private const int SqliteConstraintError = 19;

    public async Task<AuthResponse?> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var user = new User { Email = Normalize(request.Email) };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // The unique index decides, so two sign-ups at the same moment cannot both succeed.
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintError })
        {
            return null;
        }

        return tokens.CreateToken(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        string email = Normalize(request.Email);
        User? user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            return null;
        }

        PasswordVerificationResult result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        return result == PasswordVerificationResult.Failed ? null : tokens.CreateToken(user);
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}

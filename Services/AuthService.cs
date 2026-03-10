using Microsoft.EntityFrameworkCore;
using Samadhan.API.Data;
using Samadhan.API.DTOs;
using Samadhan.API.Models;

namespace Samadhan.API.Services;

/// <summary>
/// Service for user authentication including registration, email verification, and login.
/// </summary>
public class AuthService
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;
    private readonly AuditService _audit;

    public AuthService(AppDbContext db, JwtService jwt, AuditService audit)
    {
        _db = db;
        _jwt = jwt;
        _audit = audit;
    }

    /// <summary>
    /// Registers a new user with email verification token.
    /// </summary>
    /// <param name="r">Registration request containing user details</param>
    /// <returns>ApiResult with success or failure message</returns>
    public async Task<ApiResult> RegisterAsync(RegisterRequest r)
    {
        var emailClean = r.Email.Trim().ToLower();

        if (await _db.Users.AnyAsync(u => u.Email == emailClean))
            return ApiResult.Fail("Email already registered.");

        var token = Guid.NewGuid().ToString("N")[..8].ToUpper();

        var user = new User
        {
            Name = r.Name.Trim(),
            Email = emailClean,
            GstNo = r.GstNo?.Trim(),
            MobileNo = r.MobileNo?.Trim(),
            PasswordHash = "",
            VerificationToken = token,
            TokenExpiry = DateTime.UtcNow.AddHours(24),
            Role = "ExternalUser",
            IsEmailVerified = false,
            IsActive = false
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        Console.WriteLine("");
        Console.WriteLine("╔══════════════════════════════════════╗");
        Console.WriteLine($"  EMAIL : {user.Email}");
        Console.WriteLine($"  TOKEN : {token}");
        Console.WriteLine("╚══════════════════════════════════════╝");
        Console.WriteLine("");

        return ApiResult.Ok($"Registration successful! Your verification token is: {token}  (check email in production)");
    }

    /// <summary>
    /// Verifies user email with the provided token and activates the account.
    /// </summary>
    /// <param name="r">Verification request with email, token, and password</param>
    /// <returns>ApiResult indicating success or failure</returns>
    public async Task<ApiResult> VerifyAsync(VerifyRequest r)
    {
        var emailClean = r.Email.Trim().ToLower();
        var tokenClean = r.Token.Trim().ToUpper();

        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email == emailClean &&
            u.VerificationToken == tokenClean);

        if (user == null)
        {
            var dbUser = await _db.Users
                .FirstOrDefaultAsync(u => u.Email == emailClean);

            if (dbUser != null)
                Console.WriteLine($"❌ Token mismatch! DB='{dbUser.VerificationToken}' | Got='{tokenClean}'");
            else
                Console.WriteLine($"❌ Email not found in DB: {emailClean}");

            return ApiResult.Fail("Invalid email or token. Please check and try again.");
        }

        if (user.TokenExpiry.HasValue && user.TokenExpiry < DateTime.UtcNow)
        {
            Console.WriteLine($"❌ Token expired for {emailClean}");
            return ApiResult.Fail("Token expired. Please register again.");
        }

        user.IsEmailVerified = true;
        user.IsActive = true;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password);
        user.VerificationToken = null;
        user.TokenExpiry = null;

        await _db.SaveChangesAsync();
        await _audit.LogAsync(user.Id, "EmailVerified", user.Email);

        Console.WriteLine($"✅ Verified OK: {user.Email}");
        return ApiResult.Ok("Email verified. You can now login.");
    }

    /// <summary>
    /// Authenticates user and returns JWT token if credentials are valid.
    /// </summary>
    /// <param name="r">Login request with email and password</param>
    /// <returns>ApiResult with authentication response including JWT token</returns>
    public async Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest r)
    {
        var emailClean = r.Email.Trim().ToLower();

        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email == emailClean && u.IsActive);

        if (user == null || !BCrypt.Net.BCrypt.Verify(r.Password, user.PasswordHash))
        {
            if (user != null)
                await _audit.LogAsync(user.Id, "Login", r.Email, "Failed", "Bad password");
            return ApiResult<AuthResponse>.Fail("Invalid email or password.");
        }

        if (!user.IsEmailVerified)
            return ApiResult<AuthResponse>.Fail("Please verify your email first.");

        var (token, expiry) = _jwt.Generate(user);
        await _audit.LogAsync(user.Id, "Login", r.Email, "Success");

        return ApiResult<AuthResponse>.Ok(
            new AuthResponse(token, user.Email, user.Name, user.Role, user.Id, expiry));
    }
}
using EventBookingPlatform.Api.Common;
using EventBookingPlatform.Api.Common.Auth;
using EventBookingPlatform.Api.Data;
using EventBookingPlatform.Api.DTOs.Auth;
using EventBookingPlatform.Api.Models;
using EventBookingPlatform.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPlatform.Api.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IJwtTokenService _jwt;

    public AuthService(AppDbContext db, IJwtTokenService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var emailNormalized = request.Email.Trim().ToLowerInvariant();

        var exists = await _db.Users.AnyAsync(u => u.Email == emailNormalized);
        if (exists)
            throw new ValidationAppException("A user with this email already exists.");

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = emailNormalized,
            PasswordHash = PasswordHasher.Hash(request.Password),
            Role = request.Role
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var emailNormalized = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == emailNormalized);

        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            throw new ValidationAppException("Invalid email or password.");

        return BuildAuthResponse(user);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var (token, expiresAtUtc) = _jwt.GenerateToken(user);
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id,
            Name = user.Name,
            Role = user.Role
        };
    }
}

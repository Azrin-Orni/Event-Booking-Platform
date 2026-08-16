using EventBookingPlatform.Api.DTOs.Auth;

namespace EventBookingPlatform.Api.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}

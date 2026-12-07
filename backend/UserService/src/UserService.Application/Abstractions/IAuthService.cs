using UserService.Application.DTOs;
using UserService.Application.DTOs.Responses;
using UserService.Domain.Entities;

namespace UserService.Application.Abstractions
{
    /// <summary>
    /// Defines authentication and registration service contracts.
    /// </summary>
    public interface IAuthService
    {
        Task<User?> ValidateUserAsync(string email, string password);
        Task<UserAuthResponse> RegisterUserAsync(RegisterUserDto request);
        Task<AuthResponse> LoginAsync(LoginUserDto request, string? ipAddress);   
        Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress);  
        Task RevokeTokenAsync(string refreshToken);
    }
}
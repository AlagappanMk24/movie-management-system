using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using UserService.Application.Abstractions;
using UserService.Application.DTOs;

namespace UserService.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(IAuthService authService) : ControllerBase
{
    private readonly IAuthService _authService = authService;
    private string? IpAddress => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Login([FromBody] LoginUserDto request)
    {
        var result = await _authService.LoginAsync(request, IpAddress);

        return Ok(new
        {
            success = true,
            message = "Login successful.",
            data = new
            {
                accessToken = result.AccessToken,
                refreshToken = result.RefreshToken,
                expiresAt = result.AccessTokenExpiresAt,
                refreshTokenExpiresAt = result.RefreshTokenExpiresAt,
                user = new
                {
                    result.User.UserId,
                    result.User.UserName,
                    result.User.Email,
                    result.User.Role
                }
            }
        });
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Register([FromBody] RegisterUserDto request)
    {
        var user = await _authService.RegisterUserAsync(request);

        return StatusCode(StatusCodes.Status201Created, new
        {
            success = true,
            message = "User registered successfully.",
            data = new
            {
                user = new
                {
                    user.UserId,
                    user.UserName,
                    user.Email,
                    user.Role
                }
            }
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken, IpAddress);

        return Ok(new
        {
            success = true,
            message = "Token refreshed successfully.",
            data = new
            {
                accessToken = result.AccessToken,
                refreshToken = result.RefreshToken,
                expiresAt = result.AccessTokenExpiresAt,
                refreshTokenExpiresAt = result.RefreshTokenExpiresAt,
                user = new
                {
                    result.User.UserId,
                    result.User.UserName,
                    result.User.Email,
                    result.User.Role
                }
            }
        });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        await _authService.RevokeTokenAsync(request.RefreshToken);
        return Ok(new { success = true, message = "Logged out successfully." });
    }
}
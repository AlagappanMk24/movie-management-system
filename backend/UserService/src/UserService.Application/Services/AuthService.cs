using Microsoft.AspNetCore.Identity;
using Shared.Contracts.DTOs;
using Shared.Contracts.Exceptions;
using UserService.Application.Abstractions;
using UserService.Application.Abstractions.Persistence;
using UserService.Application.DTOs;
using UserService.Application.DTOs.Requests;
using UserService.Application.DTOs.Responses;
using UserService.Domain.Entities;

namespace UserService.Application.Services
{
    /// <summary>
    /// Provides authentication services for user login and registration.
    /// </summary>
    public class AuthService(
     IUserRepository userRepository,
     IUserService userService,
     IRefreshTokenRepository refreshTokenRepo,
     ITokenService tokenService) : IAuthService
    {
        private readonly IUserRepository _userRepository = userRepository;
        private readonly IUserService _userService = userService;
        private readonly IRefreshTokenRepository _refreshTokenRepo = refreshTokenRepo;
        private readonly ITokenService _tokenService = tokenService;
        private readonly PasswordHasher<User> _passwordHasher = new();

        /// <summary>
        /// Validates user credentials by email and password.
        /// </summary>
        /// <param name="email">The user email address.</param>
        /// <param name="password">The user password.</param>
        /// <returns>The user entity if validation succeeds; otherwise, null.</returns>
        #region ValidateUserAsync
        public async Task<User?> ValidateUserAsync(string email, string password)
        {
            var user = await _userRepository.GetByEmailAsync(email);

            if (user == null)
            {
                return null;
            }

            // Verify the entered password against the stored secure hash
            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.Password, password);

            if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.Password = _passwordHasher.HashPassword(user, password);

                await _userRepository.UpdateUserAsync(user);
            }

            return verificationResult is PasswordVerificationResult.Success
                   or PasswordVerificationResult.SuccessRehashNeeded
                       ? user
                       : null;
        }
        #endregion

        /// <summary>
        /// Registers a new user account and creates the associated authentication response.
        /// </summary>
        /// <param name="request">The user registration details.</param>
        /// <returns>
        /// The authentication response containing the newly created user's information.
        /// </returns>
        /// <exception cref="ConflictException">
        /// Thrown when an account with the supplied email address already exists.
        /// </exception>
        #region RegisterUserAsync
        public async Task<UserAuthResponse> RegisterUserAsync(RegisterUserDto request)
        {
            ArgumentNullException.ThrowIfNull(request);

            // Step 1: Check whether the email address is already registered.
            var existingUser = await _userRepository.GetByEmailAsync(request.Email);
            if (existingUser is not null)
            {
                throw new ConflictException(
                    "An account with this email address already exists.");
            }

            // Step 2: Create the user using the user-management service.
            var newUser = new CreateUserRequest
            {
                UserName = request.UserName,
                Email = request.Email,
                Password = request.Password, // Will be hashed securely inside UserService
                PhoneNumber = request.PhoneNumber,
                Role = "User"
            };

            var createdUser = await _userService.CreateUserAsync(newUser);

            // Step 3: Return only safe user information.
            return new UserAuthResponse
            {
                UserId = createdUser.UserId,
                UserName = createdUser.UserName,
                Email = createdUser.Email,
                Role = createdUser.Role
            };
        }
        #endregion

        public async Task<AuthResponse> LoginAsync(LoginUserDto request, string? ipAddress)
        {
            var user = await ValidateUserAsync(request.Email, request.Password);
            if (user == null)
                throw new AuthenticationException("Invalid email or password.");

            return await IssueTokensAsync(user, ipAddress);
        }

        public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress)
        {
            var existing = await _refreshTokenRepo.GetByTokenAsync(refreshToken)
                   ?? throw new AuthenticationException("Invalid refresh token.");

            if (!existing.IsActive)
                throw new AuthenticationException("Refresh token is expired or revoked.");

            var user = await _userRepository.GetUserByIdAsync(existing.UserId)
                   ?? throw new AuthenticationException("Invalid refresh token.");

            // Rotate: revoke old, create new
            var newRefreshToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Token = _tokenService.GenerateRefreshToken(),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedByIp = ipAddress,
                Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow
            };

            existing.RevokedAt = DateTime.UtcNow;
            existing.ReplacedByToken = newRefreshToken.Token;
            existing.Modified = DateTime.UtcNow;

            await _refreshTokenRepo.UpdateAsync(existing);
            await _refreshTokenRepo.CreateAsync(newRefreshToken);

            var accessToken = _tokenService.GenerateJwtToken(user);

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = newRefreshToken.Token,
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(60),
                RefreshTokenExpiresAt = newRefreshToken.ExpiresAt,
                User = new UserDto
                {
                    UserId = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = user.Role
                }
            };
        }

        public async Task RevokeTokenAsync(string refreshToken)
        {
            var token = await _refreshTokenRepo.GetByTokenAsync(refreshToken);
            if (token == null || !token.IsActive) return;

            token.RevokedAt = DateTime.UtcNow;
            token.Modified = DateTime.UtcNow;
            await _refreshTokenRepo.UpdateAsync(token);
        }

        private async Task<AuthResponse> IssueTokensAsync(User user, string? ipAddress)
        {
            var accessToken = _tokenService.GenerateJwtToken(user);
            var refreshToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Token = _tokenService.GenerateRefreshToken(),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedByIp = ipAddress,
                Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow
            };

            await _refreshTokenRepo.CreateAsync(refreshToken);

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken.Token,
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(60),
                RefreshTokenExpiresAt = refreshToken.ExpiresAt,
                User = new UserDto
                {
                    UserId = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = user.Role
                }
            };
        }
    }
}
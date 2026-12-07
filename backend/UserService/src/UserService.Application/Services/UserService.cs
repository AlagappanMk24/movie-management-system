using Microsoft.AspNetCore.Identity;
using Shared.Contracts.Exceptions;
using UserService.Application.Abstractions;
using UserService.Application.Abstractions.Persistence;
using UserService.Application.DTOs.Mapping;
using UserService.Application.DTOs.Requests;
using UserService.Application.DTOs.Responses;
using UserService.Domain.Entities;

namespace UserService.Application.Services
{
    /// <summary>
    /// Provides business logic operations for user management.
    /// </summary>
    public class UserService(IUserRepository userRepository, IMicroServiceGateway gateway) : IUserService
    {
        #region Configuration
        private readonly IUserRepository _userRepository = userRepository;
        private readonly IMicroServiceGateway _gateway = gateway;
        private readonly PasswordHasher<User> _passwordHasher = new();
        #endregion

        #region GetAllUsers
        public async Task<IEnumerable<UserResponse>> GetUsersAsync()
        {
            var users = await _userRepository.GetUsersAsync();
            return users.ToResponses();
        }
        #endregion


        #region GetUserById
        public async Task<UserResponse> GetUserByIdAsync(Guid id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user is null)
            {
                throw new NotFoundException(
                    $"User with ID '{id}' was not found.");
            }
            return user.ToResponse();
        }
        #endregion

        #region CreateUser
        public async Task<UserResponse> CreateUserAsync(CreateUserRequest request)
        {
            var existing = await _userRepository.GetByEmailAsync(request.Email);
            if (existing != null)
                throw new ConflictException("A user with this email already exists.");

            var user = new User
            {
                Id = Guid.NewGuid(),
                UserName = request.UserName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Role = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role,
                Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow,
                IsDeleted = false
            };

            user.Password = _passwordHasher.HashPassword(user, request.Password);

            await _userRepository.CreateUserAsync(user);
            return user.ToResponse();
        }
        #endregion

        #region UpdateUser
        public async Task<UserResponse> UpdateUserAsync(Guid id, UpdateUserRequest request)
        {
            var existingUser = await _userRepository.GetUserByIdAsync(id);
            if (existingUser == null)
                throw new KeyNotFoundException("User not found");

            existingUser.UserName = request.UserName;
            existingUser.Email = request.Email;
            existingUser.PhoneNumber = request.PhoneNumber;

            if (!string.IsNullOrEmpty(request.Password))
                existingUser.Password = _passwordHasher.HashPassword(existingUser, request.Password);

            existingUser.Modified = DateTime.UtcNow;

            var previousEmail = existingUser.Email;

            var updated = await _userRepository.UpdateUserAsync(existingUser, previousEmail);

            if (!updated)
            {
                throw new ConflictException(
                    "The user could not be updated. Please refresh and try again.");
            }

            return existingUser.ToResponse();
        }
        #endregion

        #region DeleteUser
        public async Task<bool> DeleteUserAsync(Guid id)
        {
            var existingUser = await _userRepository.GetUserByIdAsync(id);
            if (existingUser is null)
            {
                throw new NotFoundException($"User with ID '{id}' was not found.");
            }

            var hasBookings = await _gateway.HasBooking(id);
            if (hasBookings)
                throw new ConflictException("Cannot delete this user because existing bookings are associated with the account.");

            var deleted = await _userRepository.DeleteUserAsync(id, existingUser.Email);
            if (!deleted)
                throw new NotFoundException($"User with ID '{id}' was not found.");
            return true;
        }
        #endregion
    }
}
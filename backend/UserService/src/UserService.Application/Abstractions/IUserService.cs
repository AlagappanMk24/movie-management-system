using UserService.Application.DTOs.Requests;
using UserService.Application.DTOs.Responses;
using UserService.Domain.Entities;

namespace UserService.Application.Abstractions
{
    /// <summary>
    /// Defines user management service contracts.
    /// </summary>
    public interface IUserService
    {
        /// <summary>Retrieves all users.</summary>
        Task<IEnumerable<UserResponse>> GetUsersAsync();

        /// <summary>Retrieves a user by ID.</summary>
        Task<UserResponse> GetUserByIdAsync(Guid id);

        /// <summary>Creates a new user.</summary>
        Task<UserResponse> CreateUserAsync(CreateUserRequest request);

        /// <summary>Updates an existing user.</summary>
        Task<UserResponse> UpdateUserAsync(Guid id, UpdateUserRequest request);

        /// <summary>Deletes a user by ID.</summary>
        Task<bool> DeleteUserAsync(Guid id);
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Data;
using UserService.Application.Abstractions.Persistence;
using UserService.Domain.Entities;
using UserService.Infrastructure.Persistence.Context;
using Dapper;

namespace UserService.Infrastructure.Persistence.Repositories
{
    /// <summary>
    /// Implements repository operations for user data access using Dapper and stored procedures.
    /// </summary>
    public class UserRepository(DapperContext context, IMemoryCache cache) : IUserRepository
    {
        #region Configuration
        private readonly DapperContext _context = context;
        private readonly IMemoryCache _cache = cache;
        #endregion

        /// <summary>
        /// Retrieves all users from the database.
        /// </summary>
        #region GetUsersAsync
        public async Task<IEnumerable<User>> GetUsersAsync()
        {
            using var connection = _context.CreateConnection();

            var users = await connection.QueryAsync<User>(
                "SP_GetUsers",
                commandType: CommandType.StoredProcedure
            );

            return users;
        }
        #endregion

        /// <summary>
        /// Retrieves a user by their unique identifier, using caching.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        #region GetUserByIdAsync
        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            string cacheKey = $"user_{userId}";

            if (_cache.TryGetValue(cacheKey, out User? cachedUser) && cachedUser is { IsDeleted: false })
            {
                return cachedUser;
            }

            using var connection = _context.CreateConnection();

            var user = await connection.QueryFirstOrDefaultAsync<User>(
                "SP_GetUserById",
                new { Id = userId },
                commandType: CommandType.StoredProcedure
            );

            if (user is { IsDeleted: false })
            {
                _cache.Set(cacheKey, user, TimeSpan.FromMinutes(5));
                return user;
            }

            _cache.Remove(cacheKey);
            return null;
        }
        #endregion

        /// <summary>
        /// Creates a new user in the database.
        /// </summary>
        /// <param name="user">The user entity.</param>
        #region CreateUserAsync
        public async Task<User> CreateUserAsync(User user)
        {
            using var connection = _context.CreateConnection();

            // Use ExecuteAsync since SP_CreateUser performs an INSERT and returns no result set
            await connection.ExecuteAsync(
                "SP_CreateUser",
                new
                {
                    user.Id,
                    user.UserName,
                    user.Email,
                    user.Password,
                    user.PhoneNumber,
                    user.Role,
                    user.IsDeleted
                },
                commandType: CommandType.StoredProcedure
            );
            _cache.Remove($"user_{user.Id}");
            _cache.Remove($"user_email_{user.Email}");
            return user;
        }
        #endregion

        /// <summary>
        /// Updates an existing user in the database.
        /// </summary>
        /// <param name="user">The user entity with updated values.</param>
        #region UpdateUserAsync
        public async Task<bool> UpdateUserAsync(User user, string? previousEmail = null)
        {
            using var connection = _context.CreateConnection();

            var rowsAffected = await connection.ExecuteScalarAsync<int>(
                "SP_UpdateUser",
                new
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Role = user.Role,
                    Password = user.Password
                },
                commandType: CommandType.StoredProcedure
            );

            if (rowsAffected > 0)
            {
                // Remove the cached user profile.
                _cache.Remove($"user_{user.Id}");

                // Remove the previous email cache when the email changes.
                if (!string.IsNullOrWhiteSpace(previousEmail))
                {
                    _cache.Remove($"user_email_{previousEmail}");
                }

                // Remove the current email cache.
                if (!string.IsNullOrWhiteSpace(user.Email))
                {
                    _cache.Remove($"user_email_{user.Email}");
                }

                return true;
            }
            return false;
        }
        #endregion

        /// <summary>
        /// Deletes a user by their identifier.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        #region DeleteUserAsync
        public async Task<bool> DeleteUserAsync(Guid id, string? email = null)
        {
            using var connection = _context.CreateConnection();

            var affectedRows = await connection.ExecuteScalarAsync<int>(
                 "SP_DeleteUser",
                 new { Id = id },
                 commandType: CommandType.StoredProcedure
             );

            if (affectedRows > 0)
            {
                _cache.Remove($"user_{id}");

                if (!string.IsNullOrWhiteSpace(email))
                {
                    _cache.Remove($"user_email_{email}");
                }

                return true;
            }

            return false;
        }

        #endregion

        /// <summary>
        /// Retrieves a user by email address, using caching.
        /// </summary>
        /// <param name="email">The user email address.</param>
        #region GetByEmailAsync
        public async Task<User?> GetByEmailAsync(string email)
        {
            string cacheKey = $"user_email_{email}";

            if (_cache.TryGetValue(cacheKey, out User? cachedUser) && cachedUser is { IsDeleted: false })
                return cachedUser;

            using var connection = _context.CreateConnection();

            var user = await connection.QueryFirstOrDefaultAsync<User>(
                "SP_GetUserByEmail",
                new { Email = email },
                commandType: CommandType.StoredProcedure
            );

            if (user is { IsDeleted: false })
            {
                _cache.Set(cacheKey, user, TimeSpan.FromMinutes(5));
                return user;
            }

            _cache.Remove(cacheKey);
            return null;
        }
        #endregion
    }
}
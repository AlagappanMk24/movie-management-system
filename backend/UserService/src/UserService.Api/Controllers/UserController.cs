using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Contracts.Exceptions;
using System.Security.Claims;
using UserService.Application.Abstractions;
using UserService.Application.DTOs.Requests;
using UserService.Application.DTOs.Responses;

namespace UserService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UserController(IUserService service) : ControllerBase
    {
        private readonly IUserService _service = service;

        [Authorize(Roles = "Admin")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<UserResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _service.GetUsersAsync();
            return Ok(users);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetUserById(Guid id)
        {
            if (!CanAccessUser(id))
            {
                throw new ForbiddenException(
                    "You do not have permission to view this user.");
            }

            var user = await _service.GetUserByIdAsync(id);
            return Ok(user);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            var created = await _service.CreateUserAsync(request);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request)
        {
            if (!CanAccessUser(id))
            {
                throw new ForbiddenException(
                    "You do not have permission to update this user.");
            }

            var updated = await _service.UpdateUserAsync(id, request);
            return Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            if (!CanAccessUser(id))
            {
                throw new ForbiddenException(
                    "You do not have permission to delete this user.");
            }

            var deleted = await _service.DeleteUserAsync(id);

            return Ok(new { success = true, message = "User deleted successfully." });
        }

        /// <summary>
        /// Determines whether the currently authenticated user owns the requested resource.
        /// Administrators are also allowed to access other users' resources.
        /// </summary>
        /// <param name="userId">The user identifier to validate.</param>
        /// <returns>True when the current user is the owner or an administrator.</returns>
        private bool CanAccessUser(Guid userId)
        {
            var userIdClaim =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            var isOwner =
                Guid.TryParse(userIdClaim, out var currentUserId)
                && currentUserId == userId;

            return isOwner || User.IsInRole("Admin");
        }
    }
}
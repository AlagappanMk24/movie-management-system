using System.ComponentModel.DataAnnotations;

namespace UserService.Application.DTOs.Requests
{
    public class CreateUserRequest
    {
        [Required, StringLength(150, MinimumLength = 3)]
        public string UserName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 8)]
        public string Password { get; set; } = string.Empty;

        [Required, StringLength(15, MinimumLength = 10)]
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Optional: role for admin-created users. Defaults to "User".</summary>
        [StringLength(50)]
        public string? Role { get; set; }
    }
}
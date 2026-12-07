using System.ComponentModel.DataAnnotations;

namespace UserService.Application.DTOs.Requests
{
    public class UpdateUserRequest
    {
        [Required, StringLength(150, MinimumLength = 3)]
        public string UserName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(15, MinimumLength = 10)]
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Optional: only updated if provided and non-empty.</summary>
        [StringLength(100, MinimumLength = 8)]
        public string? Password { get; set; }
    }
}
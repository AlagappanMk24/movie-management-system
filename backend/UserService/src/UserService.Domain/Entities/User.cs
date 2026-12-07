using Shared.Contracts.Common;
using System.ComponentModel.DataAnnotations;

namespace UserService.Domain.Entities
{
    /// <summary>
    /// Represents a user entity.
    /// </summary>
    public class User : BaseEntity
    {
        public string UserName { get; set; }

        [EmailAddress]
        [Required]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        [Required]
        public string PhoneNumber { get; set; }
        public string? Role { get; set; }
    }
}
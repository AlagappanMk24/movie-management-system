using Shared.Contracts.Common;

namespace UserService.Domain.Entities
{
    /// <summary>
    /// Represents a long-lived refresh token issued to a user.
    /// </summary>
    public class RefreshToken : BaseEntity
    {
        public Guid UserId { get; set; }
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public string? ReplacedByToken { get; set; }
        public string? CreatedByIp { get; set; }

        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
        public bool IsRevoked => RevokedAt != null;
        public bool IsActive => !IsDeleted && !IsRevoked && !IsExpired;

        public User? User { get; set; }
    }
}
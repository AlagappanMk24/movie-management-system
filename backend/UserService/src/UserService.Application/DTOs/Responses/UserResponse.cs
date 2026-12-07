namespace UserService.Application.DTOs.Responses
{
    public class UserResponse
    {
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Role { get; set; }
        public DateTime Created { get; set; }
        public DateTime Modified { get; set; }
    }
}
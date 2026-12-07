using UserService.Application.DTOs.Responses;
using UserService.Domain.Entities;

namespace UserService.Application.DTOs.Mapping
{
    public static class UserMappingExtensions
    {
        public static UserResponse ToResponse(this User u) => new()
        {
            UserId = u.Id,
            UserName = u.UserName,
            Email = u.Email,
            PhoneNumber = u.PhoneNumber,
            Role = u.Role,
            Created = u.Created,
            Modified = u.Modified
        };

        public static IEnumerable<UserResponse> ToResponses(this IEnumerable<User> users)
            => users.Select(ToResponse);

        public static UserAuthResponse ToAuthResponse(this User u) => new()
        {
            UserId = u.Id,
            UserName = u.UserName,
            Email = u.Email,
            Role = u.Role
        };
    }
}
namespace UserService.Application.Abstractions;
public interface ITokenService
{
    /// <summary>
    /// Generates a JSON Web Token (JWT) for the authenticated user.
    /// </summary>
    /// <param name="user">The user entity containing claims information.</param>
    /// <returns>A signed JWT string.</returns>
    string GenerateJwtToken(Domain.Entities.User user);
    string GenerateRefreshToken();      
}
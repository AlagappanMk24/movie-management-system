namespace Shared.Contracts.Exceptions;

/// <summary>
/// Thrown when authentication fails (invalid credentials, invalid/expired tokens).
/// Maps to HTTP 401 Unauthorized.
/// </summary>
public sealed class AuthenticationException : Exception
{
    public AuthenticationException(string message) : base(message) { }
    public AuthenticationException(string message, Exception inner) : base(message, inner) { }
}
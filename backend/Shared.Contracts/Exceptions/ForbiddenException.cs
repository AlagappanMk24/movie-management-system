namespace Shared.Contracts.Exceptions;

/// <summary>
/// Thrown when the authenticated user is not permitted to perform the operation.
/// Maps to HTTP 403 Forbidden.
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
    public ForbiddenException(string message, Exception inner) : base(message, inner) { }
}
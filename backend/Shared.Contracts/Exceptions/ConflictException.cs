namespace Shared.Contracts.Exceptions;

/// <summary>
/// Thrown when an operation conflicts with the current state (duplicate email, conflicting transition).
/// Maps to HTTP 409 Conflict.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
    public ConflictException(string message, Exception inner) : base(message, inner) { }
}
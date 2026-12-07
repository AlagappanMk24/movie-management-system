namespace Shared.Contracts.Exceptions;

/// <summary>
/// Thrown when a requested resource is not found. Maps to HTTP 404 Not Found.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
    public NotFoundException(string message, Exception inner) : base(message, inner) { }
}
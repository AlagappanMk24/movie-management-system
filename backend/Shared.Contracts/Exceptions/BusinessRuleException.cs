namespace Shared.Contracts.Exceptions;

/// <summary>
/// Thrown when a business rule is violated (e.g., cannot cancel a completed booking).
/// Maps to HTTP 422 Unprocessable Entity.
/// </summary>
public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
    public BusinessRuleException(string message, Exception inner) : base(message, inner) { }
}
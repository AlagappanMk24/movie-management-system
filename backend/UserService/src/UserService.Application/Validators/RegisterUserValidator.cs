using FluentValidation;
using UserService.Application.DTOs;

namespace UserService.Application.Validators;

/// <summary>
/// Validates user registration requests before an account is created.
/// </summary>
public sealed class RegisterUserValidator : AbstractValidator<RegisterUserDto>
{
    /// <summary>
    /// Initializes validation rules for username, email, password and phone number.
    /// </summary>
    public RegisterUserValidator()
    {
        RuleFor(x => x.UserName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
                .WithMessage("Username is required.")
            .MinimumLength(3)
                .WithMessage("Username must contain at least 3 characters.")
            .MaximumLength(50)
                .WithMessage("Username cannot exceed 50 characters.");

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
                .WithMessage("Email address is required.")
            .EmailAddress()
                .WithMessage("Please enter a valid email address.")
            .MaximumLength(256)
                .WithMessage("Email address cannot exceed 256 characters.");

        RuleFor(x => x.Password)
            .SetValidator(new PasswordValidator());

        RuleFor(x => x.PhoneNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
                .WithMessage("Phone number is required.")
            .Matches(@"^\d{10,15}$")
                .WithMessage("Phone number must contain 10 to 15 digits.");
    }
}
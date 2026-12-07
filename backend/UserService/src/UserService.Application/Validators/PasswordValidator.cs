using FluentValidation;

namespace UserService.Application.Validators
{
    public class PasswordValidator : AbstractValidator<string>
    {
        public PasswordValidator()
        {
            RuleFor(password => password)
               .Cascade(CascadeMode.Stop)
               .NotEmpty()
                   .WithMessage("Password is required.")
               .MinimumLength(8)
                   .WithMessage("Password must be at least 8 characters.")
               .Matches("[A-Z]")
                   .WithMessage("Password must contain an uppercase letter.")
               .Matches("[a-z]")
                   .WithMessage("Password must contain a lowercase letter.")
               .Matches("[0-9]")
                   .WithMessage("Password must contain a digit.")
               .Matches("[^a-zA-Z0-9]")
                   .WithMessage("Password must contain a special character.");
        }
    }
}
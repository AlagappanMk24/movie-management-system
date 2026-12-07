using FluentValidation;
using UserService.Application.DTOs.Requests;

namespace UserService.Application.Validators
{
    public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
    {
        public UpdateUserRequestValidator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.UserName).NotEmpty().MinimumLength(3).MaximumLength(150);
            RuleFor(x => x.PhoneNumber).NotEmpty().Length(10, 15);
            RuleFor(x => x.Password)
                .MinimumLength(8).When(x => !string.IsNullOrWhiteSpace(x.Password))
                .Matches("[A-Z]").When(x => !string.IsNullOrWhiteSpace(x.Password))
                .Matches("[a-z]").When(x => !string.IsNullOrWhiteSpace(x.Password))
                .Matches("[0-9]").When(x => !string.IsNullOrWhiteSpace(x.Password))
                .Matches("[^a-zA-Z0-9]").When(x => !string.IsNullOrWhiteSpace(x.Password));
        }
    }
}
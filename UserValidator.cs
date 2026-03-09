#nullable enable
using FluentValidation;

class UserValidator : AbstractValidator<User>
{
    public UserValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(AppConstants.MaxNameLength);
}

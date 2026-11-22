using FluentValidation;
using SiteTrack.Core.Dtos.UserDtos;

public class CreateUserRequestValidator
    : AbstractValidator<CreateUserRequestDto>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(150);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.JobTitle)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.RoleId)
            .GreaterThan(0);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8);
    }
}
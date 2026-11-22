using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class ChangeUserRoleRequestValidator
        : AbstractValidator<ChangeUserRoleRequestDto>
    {
        public ChangeUserRoleRequestValidator()
        {
            // Role ID must be greater than zero.
            RuleFor(x => x.RoleId)
                .GreaterThan(0);
        }
    }
}
using FluentValidation;
using SiteTrack.Core.Common;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class AssignSnagDtoValidator : AbstractValidator<AssignSnagDto>
    {
        public AssignSnagDtoValidator()
        {
            RuleFor(x => x.AssignedToId)
                .GreaterThan(0).WithMessage("A valid assignee must be specified.");

            RuleFor(x => x.DueDate)
                .NotEmpty().WithMessage("Due date is required.")
                .Must(d => DateOnly.FromDateTime(d) >= SiteTime.Today()).WithMessage("Due date cannot be in the past.");
        }
    }
}

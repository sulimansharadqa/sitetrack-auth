using FluentValidation;
using SiteTrack.Core.DTOs;
using System;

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
                .Must(d => d.Date >= DateTime.UtcNow.Date.AddDays(-1)).WithMessage("Due date cannot be in the past.");
        }
    }
}

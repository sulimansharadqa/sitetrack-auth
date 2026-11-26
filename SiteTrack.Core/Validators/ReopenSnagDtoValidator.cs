using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class ReopenSnagDtoValidator : AbstractValidator<ReopenSnagDto>
    {
        public ReopenSnagDtoValidator()
        {
            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("Reason is required to reopen a snag.")
                .Must(s => !string.IsNullOrWhiteSpace(s) && s.Trim().Length >= 3).WithMessage("Reason must be at least 3 characters.")
                .MaximumLength(1000).WithMessage("Reason cannot exceed 1000 characters.");
        }
    }
}

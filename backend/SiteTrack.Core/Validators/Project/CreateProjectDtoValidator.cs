using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class CreateProjectDtoValidator : AbstractValidator<CreateProjectDto>
    {
        public CreateProjectDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Project name is required.")
                .MinimumLength(3).WithMessage("Project name must be at least 3 characters.")
                .MaximumLength(200).WithMessage("Project name cannot exceed 200 characters.");

            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Project code is required.")
                .MaximumLength(50).WithMessage("Project code cannot exceed 50 characters.");

            RuleFor(x => x.ClientName)
                .NotEmpty().WithMessage("Client name is required.")
                .MaximumLength(200).WithMessage("Client name cannot exceed 200 characters.");

            RuleFor(x => x.Location)
                .NotEmpty().WithMessage("Project location is required.")
                .MaximumLength(250).WithMessage("Project location cannot exceed 250 characters.");

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("Start date is required.");

            RuleFor(x => x.PlannedEndDate)
                .NotEmpty().WithMessage("Planned end date is required.")
                .GreaterThanOrEqualTo(x => x.StartDate)
                .WithMessage("Planned end date must be greater than or equal to the start date.");

            RuleFor(x => x.Budget)
                .GreaterThanOrEqualTo(0).WithMessage("Budget must be 0 or more.")
                .LessThanOrEqualTo(999_999_999_999m).WithMessage("Budget is too large.");

            RuleFor(x => x.CoverPhotoUrl)
                .MaximumLength(500).WithMessage("Cover photo URL cannot exceed 500 characters.")
                .When(x => !string.IsNullOrWhiteSpace(x.CoverPhotoUrl));
        }
    }
}

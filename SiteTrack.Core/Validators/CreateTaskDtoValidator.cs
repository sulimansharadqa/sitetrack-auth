using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class CreateTaskDtoValidator : AbstractValidator<CreateTaskDto>
    {
        public CreateTaskDtoValidator()
        {
            RuleFor(x => x.ProjectId)
                .GreaterThan(0).WithMessage("A valid project must be specified.");

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Task title is required.")
                .MinimumLength(3).WithMessage("Task title must be at least 3 characters.")
                .MaximumLength(200).WithMessage("Task title cannot exceed 200 characters.");

            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters.")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));

            RuleFor(x => x.Phase)
                .NotEmpty().WithMessage("Task phase is required.")
                .MaximumLength(100).WithMessage("Phase name cannot exceed 100 characters.");

            RuleFor(x => x.AssigneeId)
                .GreaterThan(0).WithMessage("A valid assignee must be specified.");

            RuleFor(x => x.Priority)
                .IsInEnum().WithMessage("Invalid task priority.");

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("Start date is required.");

            RuleFor(x => x.DueDate)
                .NotEmpty().WithMessage("Due date is required.")
                .GreaterThanOrEqualTo(x => x.StartDate)
                .WithMessage("Due date must be greater than or equal to the start date.");
        }
    }
}
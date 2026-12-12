using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class CreateTaskCommentDtoValidator
        : AbstractValidator<CreateTaskCommentDto>
    {
        public CreateTaskCommentDtoValidator()
        {
            RuleFor(x => x.Text)
                .NotEmpty()
                .WithMessage("Comment text is required.")
                .Must(text => !string.IsNullOrWhiteSpace(text))
                .WithMessage("Comment text cannot contain only whitespace.")
                .MaximumLength(1000)
                .WithMessage("Comment cannot exceed 1000 characters.");
        }
    }
}
using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class UpdateTaskCommentDtoValidator
        : AbstractValidator<UpdateTaskCommentDto>
    {
        public UpdateTaskCommentDtoValidator()
        {
            RuleFor(x => x.Text)
                .NotEmpty().WithMessage("Comment text is required.")
                .Must(text => !string.IsNullOrWhiteSpace(text))
                .WithMessage("Comment text cannot contain only whitespace.")
                .MaximumLength(2000)
                .WithMessage("Comment cannot exceed 2000 characters.");
        }
    }
}
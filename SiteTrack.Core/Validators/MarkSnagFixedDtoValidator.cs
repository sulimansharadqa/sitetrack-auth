using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class MarkSnagFixedDtoValidator : AbstractValidator<MarkSnagFixedDto>
    {
        private static readonly string[] AllowedImageExtensions =
        [
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        ];

        private const long MaxFileSize = 2 * 1024 * 1024; // 2 MB

        public MarkSnagFixedDtoValidator()
        {
            RuleFor(x => x.AfterPhoto)
                .NotNull().WithMessage("After photo is required to mark snag as fixed.")
                .Must(f => f != null && f.Length > 0).WithMessage("After photo file cannot be empty.")
                .Must(f => f != null && f.Length <= MaxFileSize).WithMessage("After photo file size must not exceed 2 MB.")
                .Must(f =>
                {
                    if (f == null) return false;
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    return AllowedImageExtensions.Contains(ext);
                }).WithMessage("Only image files (.jpg, .jpeg, .png, .webp) are allowed.");
        }
    }
}

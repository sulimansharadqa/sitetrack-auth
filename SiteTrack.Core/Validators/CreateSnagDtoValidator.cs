using FluentValidation;
using SiteTrack.Core.DTOs;
using System.IO;
using System.Linq;

namespace SiteTrack.Core.Validators
{
    public class CreateSnagDtoValidator : AbstractValidator<CreateSnagDto>
    {
        private static readonly string[] AllowedImageExtensions =
        [
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        ];

        private const long MaxFileSize = 2 * 1024 * 1024; // 2 MB

        public CreateSnagDtoValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Snag title is required.")
                .Must(s => !string.IsNullOrWhiteSpace(s) && s.Trim().Length >= 3).WithMessage("Snag title must be at least 3 characters.")
                .MaximumLength(200).WithMessage("Snag title cannot exceed 200 characters.");

            RuleFor(x => x.Location)
                .NotEmpty().WithMessage("Location on site is required.")
                .Must(s => !string.IsNullOrWhiteSpace(s) && s.Trim().Length >= 2).WithMessage("Location must be at least 2 characters.")
                .MaximumLength(200).WithMessage("Location cannot exceed 200 characters.");

            RuleFor(x => x.Severity)
                .IsInEnum().WithMessage("Invalid snag severity. Allowed values: Minor, Major, Critical.");

            RuleFor(x => x.Photo)
                .NotNull().WithMessage("Original snag photo is required.")
                .Must(f => f != null && f.Length > 0).WithMessage("Photo file cannot be empty.")
                .Must(f => f != null && f.Length <= MaxFileSize).WithMessage("Photo file size must not exceed 2 MB.")
                .Must(f =>
                {
                    if (f == null) return false;
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    return AllowedImageExtensions.Contains(ext);
                }).WithMessage("Only image files (.jpg, .jpeg, .png, .webp) are allowed.");
        }
    }
}

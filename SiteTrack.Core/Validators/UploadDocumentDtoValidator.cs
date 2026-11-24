using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class UploadDocumentDtoValidator : AbstractValidator<UploadDocumentDto>
    {
        private static readonly string[] AllowedExtensions =
        [
            ".pdf",
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        ];

        private const long MaxFileSize = 2 * 1024 * 1024; // 2MB

        public UploadDocumentDtoValidator()
        {
            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Category is required.")
                .MaximumLength(100).WithMessage("Category cannot exceed 100 characters.");
            RuleFor(x => x.File)
                .NotNull().WithMessage("A file must be provided.")
                .Must(f => f != null && f.Length > 0).WithMessage("File cannot be empty.")
                .Must(f => f != null && f.Length <= MaxFileSize).WithMessage("File size must not exceed 2 MB.")
                .Must(f =>
                {
                    if (f == null) return false;
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    return AllowedExtensions.Contains(ext);
                }).WithMessage("Only PDF and image files (JPG, JPEG, PNG, WEBP) are allowed.");
        }
    }
}


using FluentValidation;
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Validators
{
    public class CreateDailyReportDtoValidator
        : AbstractValidator<CreateDailyReportDto>
    {
        private const long MaxFileSize = 2 * 1024 * 1024;

        private static readonly string[] AllowedImageExtensions =
        [
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        ];

        public CreateDailyReportDtoValidator()
        {
            RuleFor(x => x.ReportDate)
                .Must(date => date != default)
                .WithMessage("Report date is required.")
                .Must(date => date <= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)))
                .WithMessage("Report date cannot be in the far future.");

            RuleFor(x => x.Weather)
                .NotEmpty()
                .WithMessage("Weather is required.")
                .Must(w => !string.IsNullOrWhiteSpace(w))
                .WithMessage("Weather cannot contain only whitespace.")
                .Must(w => w != null && w.Trim().Length <= 50)
                .WithMessage("Weather cannot exceed 50 characters.");

            RuleFor(x => x.WorkDone)
                .NotEmpty()
                .WithMessage("Work done description is required.")
                .Must(text =>
                    !string.IsNullOrWhiteSpace(text) &&
                    text.Trim().Length >= 10)
                .WithMessage(
                    "Work done description must be at least 10 characters.")
                .Must(text => text is null || text.Trim().Length <= 4000)
                .WithMessage(
                    "Work done description cannot exceed 4000 characters.");

            RuleFor(x => x.Problems)
                .Must(text => text is null || text.Trim().Length <= 2000)
                .WithMessage("Problems cannot exceed 2000 characters.");

            RuleFor(x => x.WorkersCount)
                .GreaterThanOrEqualTo(1)
                .WithMessage("Workers count must be at least 1.");

            RuleFor(x => x.Photos)
                .NotNull()
                .WithMessage("Photos are required.")
                .Must(photos =>
                    photos != null &&
                    photos.Count >= 1 &&
                    photos.Count <= 6)
                .WithMessage("You must upload between 1 and 6 photos.");

            RuleForEach(x => x.Photos)
                .Must(file => file != null && file.Length > 0)
                .WithMessage("Photo file cannot be empty.")
                .Must(file =>
                    file != null &&
                    file.Length <= MaxFileSize)
                .WithMessage("Each photo must not exceed 2 MB.")
                .Must(file =>
                {
                    if (file == null)
                        return false;

                    var extension =
                        Path.GetExtension(file.FileName)
                            .ToLowerInvariant();

                    return AllowedImageExtensions.Contains(extension);
                })
                .WithMessage(
                    "Only .jpg, .jpeg, .png, and .webp images are allowed.")
                .When(x => x.Photos != null);
        }
    }
}

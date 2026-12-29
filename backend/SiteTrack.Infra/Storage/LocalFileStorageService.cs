
using Microsoft.AspNetCore.Hosting;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Storage
{
    public class LocalFileStorageService(IWebHostEnvironment environment) : IFileStorageService
    {
        private const long MaxFileSize = 2 * 1024 * 1024;

        // Default allowed extensions for images (profiles, projects, snags, reports)
        private static readonly string[] DefaultImageExtensions =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        // Saves an image and returns its public URL.
        public async Task<string> SaveFileAsync(
            Stream fileStream,
            string fileName,
            long fileLength,
            string folderName,
            string[]? allowedExtensions = null)
        {
            // Validate the image size.
            if (fileLength <= 0 || fileLength > MaxFileSize)
            {
                throw new InvalidFileException("File must be greater than 0 and not exceed 2 MB.");
            }

            // Validate the image extension.
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            // Use custom allowed extensions if provided; otherwise fallback to image-only extensions
            var effectiveAllowed = allowedExtensions is { Length: > 0 }
                ? allowedExtensions
                : DefaultImageExtensions;

            if (!effectiveAllowed.Contains(extension))
            {
                var allowedList = string.Join(", ", effectiveAllowed);
                throw new InvalidFileException($"Invalid file type. Allowed formats: {allowedList}");
            }

            // The first bytes must match the extension, so a renamed file is refused.
            var header = new byte[12];
            var read = await fileStream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
            fileStream.Position = 0;

            if (!HasExpectedSignature(extension, header.AsSpan(0, read)))
            {
                throw new InvalidFileException("The file content does not match its type.");
            }

            // Get the wwwroot directory.
            var webRootPath = environment.WebRootPath
                ?? Path.Combine(environment.ContentRootPath, "wwwroot");

            // Create the upload directory.
            var safeFolderName = Path.GetFileName(folderName);

            var uploadFolder = Path.Combine(
                webRootPath,
                "uploads",
                safeFolderName);

            Directory.CreateDirectory(uploadFolder);

            // Generate a unique file name.
            var uniqueFileName = $"{Guid.NewGuid()}{extension}";

            var filePath = Path.Combine(uploadFolder, uniqueFileName);

            // Save the image.
            await using (var file = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write))
            {
                await fileStream.CopyToAsync(file);
            }

            // Return the public image URL.
            return $"/uploads/{safeFolderName}/{uniqueFileName}";
        }

        private static bool HasExpectedSignature(string extension, ReadOnlySpan<byte> header) => extension switch
        {
            ".jpg" or ".jpeg" => header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".png" => header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 }),
            ".webp" => header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
            ".pdf" => header.StartsWith("%PDF"u8),
            _ => false
        };

        // Deletes an existing uploaded file.
        public void DeleteFile(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
                return;

            // Extract the folder and file name from the URL.
            var uri = new Uri(
                new Uri("https://sitetrack.local"),
                fileUrl);

            var segments = uri.AbsolutePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            // Accept only URLs under uploads/{folder}/{file}.
            if (segments.Length != 3 ||
                segments[0] != "uploads")
            {
                return;
            }

            var webRootPath = environment.WebRootPath
                ?? Path.Combine(environment.ContentRootPath, "wwwroot");

            var filePath = Path.Combine(
                webRootPath,
                segments[0],
                segments[1],
                segments[2]);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

    }
}

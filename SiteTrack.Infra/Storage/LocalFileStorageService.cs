
using Microsoft.AspNetCore.Hosting;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Services;

namespace SiteTrack.Infra.Storage
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 2 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        public LocalFileStorageService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // Saves an image and returns its public URL.
        public async Task<string> SaveFileAsync(
            Stream fileStream,
            string fileName,
            long fileLength,
            string folderName)
        {
            // Validate the image size.
            if (fileLength <= 0 || fileLength > MaxFileSize)
            {
                throw new InvalidFileException(
                    "Image must be greater than 0 and not exceed 2 MB.");
            }

            // Validate the image extension.
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                throw new InvalidFileException(
                    "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }

            // Get the wwwroot directory.
            var webRootPath = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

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

        // Deletes an existing uploaded file.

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

            var webRootPath = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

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

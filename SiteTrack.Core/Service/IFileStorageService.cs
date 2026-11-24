
namespace SiteTrack.Core.Services
{
    public interface IFileStorageService
    {
        // Saves an uploaded file and returns its URL.
        Task<string> SaveFileAsync(
            Stream fileStream,
            string fileName,
            long fileLength,
            string folderName,
            string[]? allowedExtensions = null);

        // Deletes an existing uploaded file.
        void DeleteFile(string? fileUrl);
    }
}

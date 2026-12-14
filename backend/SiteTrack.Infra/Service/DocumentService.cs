using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Service
{
    public class DocumentService(
        IDocumentRepository documentRepository,
        IProjectService projectService,
        IFileStorageService fileStorageService,
        IValidator<UploadDocumentDto> uploadValidator) : IDocumentService
    {
        // Allowed formats for Project Documents per FR-21
        private static readonly string[] AllowedDocumentExtensions =
        [
            ".pdf",
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        ];

        public async Task<List<DocumentResponseDto>> GetByProjectAsync(
            int projectId,
            int currentUserId,
            string currentUserRole)
        {
            // Verify project exists and caller is Admin or assigned member (403 for non-members)
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);

            var documents = await documentRepository.GetByProjectAsync(projectId);
            return documents.Select(d => d.ToResponseDto()).ToList();
        }

        public async Task<DocumentResponseDto> UploadAsync(
            int projectId,
            UploadDocumentDto dto,
            int currentUserId,
            string currentUserRole)
        {
            // 1. Validate DTO (Category required, File <= 2MB, PDF or Images only)
            await uploadValidator.ValidateAndThrowAsync(dto);

            // 2. Verify project exists & caller is Admin or member (403 Forbidden for non-members)
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);

            // 3. Verify Project is not Completed (Completed project is read-only)
            await projectService.EnsureProjectNotCompletedAsync(projectId);

            // 4. Sanitize original filename (used as the document's logical name)
            var originalFileName = Path.GetFileName(dto.File.FileName).Trim();
            if (string.IsNullOrWhiteSpace(originalFileName))
            {
                throw new BadRequestException("Invalid file name.");
            }
            if (originalFileName.Length > 255)
            {
                throw new BadRequestException("The file name cannot exceed 255 characters.");
            }

            // 5. Query maxVersion for (ProjectId, Name) (case-insensitive)
            // If none exists, Version = 1; if exists, Version = maxVersion + 1
            var maxVersion = await documentRepository.GetMaxVersionAsync(projectId, originalFileName);
            var nextVersion = maxVersion + 1;

            // 6. Save physical file to disk using IFileStorageService
            // Pass AllowedDocumentExtensions so PDF and drawings/images are accepted
            await using var stream = dto.File.OpenReadStream();
            var fileUrl = await fileStorageService.SaveFileAsync(
                stream,
                originalFileName,
                dto.File.Length,
                "documents",
                AllowedDocumentExtensions);

            // 7. Persist entity
            var document = new ProjectDocument
            {
                ProjectId = projectId,
                Name = originalFileName,
                Category = dto.Category.Trim(),
                FileUrl = fileUrl,
                Version = nextVersion,
                UploadedById = currentUserId,
                UploadedAt = DateTime.UtcNow
            };

            var created = await documentRepository.CreateAsync(document);
            return created.ToResponseDto();
        }
    }
}
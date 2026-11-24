using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Mappings
{
    public static class DocumentMapping
    {
        // Maps ProjectDocument entity -> DocumentResponseDto
        public static DocumentResponseDto ToResponseDto(this ProjectDocument doc)
        {
            return new DocumentResponseDto(
                Id: doc.Id,
                ProjectId: doc.ProjectId,
                Name: doc.Name,
                Category: doc.Category,
                FileUrl: doc.FileUrl,
                Version: doc.Version,
                UploadedByName: doc.UploadedBy?.FullName ?? string.Empty,
                UploadedAt: doc.UploadedAt
            );
        }
    }
}

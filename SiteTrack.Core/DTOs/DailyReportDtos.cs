
using Microsoft.AspNetCore.Http;

namespace SiteTrack.Core.DTOs
{
    // Data submitted when creating a daily site report.
    public record CreateDailyReportDto(
        DateOnly ReportDate,
        string Weather,
        int WorkersCount,
        string WorkDone,
        string? Problems,
        List<IFormFile> Photos
    );

    // Daily report response with project, author, and photo information.
    public record DailyReportResponseDto(
        int Id,
        int ProjectId,
        string ProjectName,
        int AuthorId,
        string AuthorName,
        string? AuthorPhotoUrl,
        DateOnly ReportDate,
        string Weather,
        int WorkersCount,
        string WorkDone,
        string? Problems,
        List<string> PhotoUrls,
        DateTime CreatedAt
    );
}

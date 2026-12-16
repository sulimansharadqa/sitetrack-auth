
using Microsoft.AspNetCore.Http;

namespace SiteTrack.Core.DTOs
{
    /// <summary>Multipart payload to submit a daily site report (1 per project/author/day).</summary>
    /// <param name="ReportDate">Report date (YYYY-MM-DD).</param>
    /// <param name="Weather">Weather condition (e.g., Sunny, Cloudy, Windy, Rainy; max 50 chars).</param>
    /// <param name="WorkersCount">Number of workers on site (&gt;= 1).</param>
    /// <param name="WorkDone">Summary of work completed (minimum 10 chars).</param>
    /// <param name="Problems">Optional site issues or blockers.</param>
    /// <param name="Photos">1 to 6 site photos (.jpg, .jpeg, .png, .webp; each &lt;= 2 MB).</param>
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

    // Indicates whether the user has submitted today's report for a project.
    public record TodayReportStatusDto(
        int ProjectId,
        string ProjectName,
        bool Submitted,
        int? ReportId
    );
}

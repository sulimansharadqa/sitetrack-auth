using System.Threading.Tasks;

namespace SiteTrack.Core.Service
{
    public record ReportExportResult(byte[] Content, string FileName, string ContentType);

    public interface IReportExportService
    {
        Task<ReportExportResult> ExportProjectPdfAsync(int projectId, int userId, string role);
        Task<ReportExportResult> ExportProjectExcelAsync(int projectId, int userId, string role);
    }
}

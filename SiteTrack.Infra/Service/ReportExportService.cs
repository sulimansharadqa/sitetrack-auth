using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.Service
{
    public class ReportExportService(AppDbContext context) : IReportExportService
    {
        static ReportExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public async Task<ReportExportResult> ExportProjectPdfAsync(int projectId, int userId, string role)
        {
            var data = await LoadAndAuthorizeReportDataAsync(projectId, userId, role);
            var pdfBytes = BuildPdf(data);
            var fileName = $"{SanitizeFileName(data.Project.Code)}-progress-report.pdf";
            return new ReportExportResult(pdfBytes, fileName, "application/pdf");
        }

        public async Task<ReportExportResult> ExportProjectExcelAsync(int projectId, int userId, string role)
        {
            var data = await LoadAndAuthorizeReportDataAsync(projectId, userId, role);
            var excelBytes = BuildExcel(data);
            var fileName = $"{SanitizeFileName(data.Project.Code)}-progress-report.xlsx";
            return new ReportExportResult(
                excelBytes,
                fileName,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        private async Task<ProjectReportData> LoadAndAuthorizeReportDataAsync(int projectId, int userId, string role)
        {
            var project = await context.Projects
                .AsNoTracking()
                .Include(p => p.Manager)
                .Include(p => p.Tasks)
                    .ThenInclude(t => t.Assignee)
                .Include(p => p.Snags)
                    .ThenInclude(s => s.AssignedTo)
                .Include(p => p.DailyReports)
                    .ThenInclude(d => d.Author)
                .FirstOrDefaultAsync(p => p.Id == projectId);

            if (project is null)
                throw new NotFoundException($"Project with id {projectId} was not found.");

            var isAdmin = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
            var isManager = string.Equals(role, "Project Manager", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(role, "ProjectManager", StringComparison.OrdinalIgnoreCase);

            if (isAdmin)
            {
                // Admin can export any project
            }
            else if (isManager)
            {
                if (project.ManagerId != userId)
                    throw new ForbiddenException("You can only export reports for projects you manage.");
            }
            else
            {
                throw new ForbiddenException("Only Admins and Project Managers can export project progress reports.");
            }

            var now = DateTime.UtcNow;
            var totalTasks = project.Tasks.Count;
            var doneTasks = project.Tasks.Count(t => t.Status == TaskStatus.Done);
            var progressPercent = totalTasks == 0
                ? 0.0
                : Math.Round((double)doneTasks / totalTasks * 100.0, 2);

            var tasksByStatus = Enum.GetValues<TaskStatus>()
                .Select(status => new TaskStatusCount(status.ToString(), project.Tasks.Count(t => t.Status == status)))
                .ToList();

            var overdueTasks = project.Tasks
                .Where(t => t.DueDate < now && t.Status != TaskStatus.Done)
                .OrderBy(t => t.DueDate)
                .ToList();

            var openSnags = project.Snags
                .Where(s => s.Status != SnagStatus.Closed)
                .OrderByDescending(s => s.Severity)
                .ThenBy(s => s.CreatedAt)
                .ToList();

            var last7DailyReports = project.DailyReports
                .OrderByDescending(d => d.ReportDate)
                .ThenByDescending(d => d.CreatedAt)
                .ThenByDescending(d => d.Id)
                .Take(7)
                .ToList();

            return new ProjectReportData(
                project,
                totalTasks,
                doneTasks,
                progressPercent,
                tasksByStatus,
                overdueTasks,
                openSnags,
                last7DailyReports,
                now);
        }

        private static byte[] BuildPdf(ProjectReportData data)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(28);
                    page.DefaultTextStyle(x => x.FontSize(9.5f));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("SiteTrack — Project Progress Report")
                            .FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                        col.Item().Text($"{data.Project.Name} ({data.Project.Code}) • Generated {data.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                    });

                    page.Content().PaddingVertical(10).Column(col =>
                    {
                        col.Spacing(14);

                        // 1. Project Details
                        col.Item().Column(section =>
                        {
                            section.Item().Text("1. Project Details").FontSize(12).Bold();
                            section.Item().PaddingTop(4).Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(1);
                                    cols.RelativeColumn(2);
                                    cols.RelativeColumn(1);
                                    cols.RelativeColumn(2);
                                });

                                AddKeyValueCell(table, "Project Name", data.Project.Name);
                                AddKeyValueCell(table, "Code", data.Project.Code);
                                AddKeyValueCell(table, "Client", data.Project.ClientName);
                                AddKeyValueCell(table, "Location", data.Project.Location);
                                AddKeyValueCell(table, "Status", data.Project.Status.ToString());
                                AddKeyValueCell(table, "Project Manager", data.Project.Manager?.FullName ?? "N/A");
                                AddKeyValueCell(table, "Start Date", data.Project.StartDate.ToString("yyyy-MM-dd"));
                                AddKeyValueCell(table, "Planned End", data.Project.PlannedEndDate.ToString("yyyy-MM-dd"));
                                AddKeyValueCell(table, "Budget", data.Project.Budget.ToString("N2"));
                                AddKeyValueCell(table, "Generated (UTC)", data.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm"));
                            });
                        });

                        // 2. Progress Percent
                        col.Item().Column(section =>
                        {
                            section.Item().Text("2. Overall Progress").FontSize(12).Bold();
                            section.Item().PaddingTop(4).Text(
                                $"Completion: {data.ProgressPercent:0.##}% ({data.DoneTasks} of {data.TotalTasks} tasks completed)")
                                .FontSize(10).SemiBold();
                        });

                        // 3. Tasks by Status
                        col.Item().Column(section =>
                        {
                            section.Item().Text("3. Tasks by Status").FontSize(12).Bold();
                            section.Item().PaddingTop(4).Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(2);
                                    cols.RelativeColumn(1);
                                });

                                AddHeaderRow(table, "Status", "Count");
                                foreach (var item in data.TasksByStatus)
                                {
                                    AddDataRow(table, item.Status, item.Count.ToString());
                                }
                            });
                        });

                        // 4. Overdue Tasks
                        col.Item().Column(section =>
                        {
                            section.Item().Text($"4. Overdue Tasks ({data.OverdueTasks.Count})").FontSize(12).Bold();
                            if (data.OverdueTasks.Count == 0)
                            {
                                section.Item().PaddingTop(4).Text("No overdue tasks.").Italic().FontColor(Colors.Grey.Darken1);
                            }
                            else
                            {
                                section.Item().PaddingTop(4).Table(table =>
                                {
                                    table.ColumnsDefinition(cols =>
                                    {
                                        cols.RelativeColumn(3);
                                        cols.RelativeColumn(2);
                                        cols.RelativeColumn(2);
                                        cols.RelativeColumn(1.5f);
                                        cols.RelativeColumn(1.5f);
                                    });

                                    AddHeaderRow(table, "Title", "Phase", "Assignee", "Status", "Due Date");
                                    foreach (var task in data.OverdueTasks)
                                    {
                                        AddDataRow(
                                            table,
                                            task.Title,
                                            task.Phase,
                                            task.Assignee?.FullName ?? "Unassigned",
                                            task.Status.ToString(),
                                            task.DueDate.ToString("yyyy-MM-dd"));
                                    }
                                });
                            }
                        });

                        // 5. Open Snags
                        col.Item().Column(section =>
                        {
                            section.Item().Text($"5. Open Snags ({data.OpenSnags.Count})").FontSize(12).Bold();
                            if (data.OpenSnags.Count == 0)
                            {
                                section.Item().PaddingTop(4).Text("No open snags.").Italic().FontColor(Colors.Grey.Darken1);
                            }
                            else
                            {
                                section.Item().PaddingTop(4).Table(table =>
                                {
                                    table.ColumnsDefinition(cols =>
                                    {
                                        cols.RelativeColumn(3);
                                        cols.RelativeColumn(2);
                                        cols.RelativeColumn(1.5f);
                                        cols.RelativeColumn(1.5f);
                                        cols.RelativeColumn(2);
                                    });

                                    AddHeaderRow(table, "Title", "Location", "Severity", "Status", "Assigned To");
                                    foreach (var snag in data.OpenSnags)
                                    {
                                        AddDataRow(
                                            table,
                                            snag.Title,
                                            snag.Location,
                                            snag.Severity.ToString(),
                                            snag.Status.ToString(),
                                            snag.AssignedTo?.FullName ?? "Unassigned");
                                    }
                                });
                            }
                        });

                        // 6. Last 7 Daily Reports
                        col.Item().Column(section =>
                        {
                            section.Item().Text($"6. Last 7 Daily Reports ({data.Last7DailyReports.Count})").FontSize(12).Bold();
                            if (data.Last7DailyReports.Count == 0)
                            {
                                section.Item().PaddingTop(4).Text("No daily reports recorded.").Italic().FontColor(Colors.Grey.Darken1);
                            }
                            else
                            {
                                section.Item().PaddingTop(4).Table(table =>
                                {
                                    table.ColumnsDefinition(cols =>
                                    {
                                        cols.RelativeColumn(1.5f);
                                        cols.RelativeColumn(2);
                                        cols.RelativeColumn(1.5f);
                                        cols.RelativeColumn(1);
                                        cols.RelativeColumn(3);
                                    });

                                    AddHeaderRow(table, "Date", "Author", "Weather", "Workers", "Work Done");
                                    foreach (var report in data.Last7DailyReports)
                                    {
                                        AddDataRow(
                                            table,
                                            report.ReportDate.ToString("yyyy-MM-dd"),
                                            report.Author?.FullName ?? "N/A",
                                            report.Weather,
                                            report.WorkersCount.ToString(),
                                            report.WorkDone);
                                    }
                                });
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private static byte[] BuildExcel(ProjectReportData data)
        {
            using var workbook = new XLWorkbook();

            // Sheet 1: Summary (Project Details + Progress Percent + Tasks by Status)
            var summarySheet = workbook.Worksheets.Add("Summary");
            summarySheet.Cell(1, 1).Value = "SiteTrack — Project Progress Report";
            summarySheet.Cell(1, 1).Style.Font.Bold = true;
            summarySheet.Cell(1, 1).Style.Font.FontSize = 14;

            summarySheet.Cell(3, 1).Value = "1. Project Details";
            summarySheet.Cell(3, 1).Style.Font.Bold = true;
            var details = new (string Label, object Value)[]
            {
                ("Project Name", data.Project.Name),
                ("Code", data.Project.Code),
                ("Client", data.Project.ClientName),
                ("Location", data.Project.Location),
                ("Status", data.Project.Status.ToString()),
                ("Project Manager", data.Project.Manager?.FullName ?? "N/A"),
                ("Start Date", data.Project.StartDate.ToString("yyyy-MM-dd")),
                ("Planned End Date", data.Project.PlannedEndDate.ToString("yyyy-MM-dd")),
                ("Budget", data.Project.Budget),
                ("Generated (UTC)", data.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm"))
            };

            for (int i = 0; i < details.Length; i++)
            {
                summarySheet.Cell(4 + i, 1).Value = details[i].Label;
                summarySheet.Cell(4 + i, 1).Style.Font.Bold = true;
                summarySheet.Cell(4 + i, 2).Value = XLCellValue.FromObject(details[i].Value);
            }

            var progressRow = 4 + details.Length + 1;
            summarySheet.Cell(progressRow, 1).Value = "2. Overall Progress";
            summarySheet.Cell(progressRow, 1).Style.Font.Bold = true;
            summarySheet.Cell(progressRow + 1, 1).Value = "Progress Percent";
            summarySheet.Cell(progressRow + 1, 2).Value = data.ProgressPercent;
            summarySheet.Cell(progressRow + 2, 1).Value = "Completed Tasks";
            summarySheet.Cell(progressRow + 2, 2).Value = data.DoneTasks;
            summarySheet.Cell(progressRow + 3, 1).Value = "Total Tasks";
            summarySheet.Cell(progressRow + 3, 2).Value = data.TotalTasks;

            var statusStartRow = progressRow + 5;
            summarySheet.Cell(statusStartRow, 1).Value = "3. Tasks by Status";
            summarySheet.Cell(statusStartRow, 1).Style.Font.Bold = true;
            summarySheet.Cell(statusStartRow + 1, 1).Value = "Status";
            summarySheet.Cell(statusStartRow + 1, 2).Value = "Count";
            StyleHeaderRow(summarySheet.Range(statusStartRow + 1, 1, statusStartRow + 1, 2));

            for (int i = 0; i < data.TasksByStatus.Count; i++)
            {
                summarySheet.Cell(statusStartRow + 2 + i, 1).Value = data.TasksByStatus[i].Status;
                summarySheet.Cell(statusStartRow + 2 + i, 2).Value = data.TasksByStatus[i].Count;
            }
            summarySheet.Columns().AdjustToContents();

            // Sheet 2: Overdue Tasks
            var overdueSheet = workbook.Worksheets.Add("Overdue Tasks");
            string[] overdueHeaders = ["Title", "Phase", "Assignee", "Priority", "Status", "Due Date"];
            WriteHeaders(overdueSheet, overdueHeaders);
            for (int i = 0; i < data.OverdueTasks.Count; i++)
            {
                var t = data.OverdueTasks[i];
                var r = i + 2;
                overdueSheet.Cell(r, 1).Value = t.Title;
                overdueSheet.Cell(r, 2).Value = t.Phase;
                overdueSheet.Cell(r, 3).Value = t.Assignee?.FullName ?? "Unassigned";
                overdueSheet.Cell(r, 4).Value = t.Priority.ToString();
                overdueSheet.Cell(r, 5).Value = t.Status.ToString();
                overdueSheet.Cell(r, 6).Value = t.DueDate.ToString("yyyy-MM-dd");
            }
            overdueSheet.Columns().AdjustToContents();

            // Sheet 3: Open Snags
            var snagsSheet = workbook.Worksheets.Add("Open Snags");
            string[] snagHeaders = ["Title", "Location", "Severity", "Status", "Assigned To", "Due Date"];
            WriteHeaders(snagsSheet, snagHeaders);
            for (int i = 0; i < data.OpenSnags.Count; i++)
            {
                var s = data.OpenSnags[i];
                var r = i + 2;
                snagsSheet.Cell(r, 1).Value = s.Title;
                snagsSheet.Cell(r, 2).Value = s.Location;
                snagsSheet.Cell(r, 3).Value = s.Severity.ToString();
                snagsSheet.Cell(r, 4).Value = s.Status.ToString();
                snagsSheet.Cell(r, 5).Value = s.AssignedTo?.FullName ?? "Unassigned";
                snagsSheet.Cell(r, 6).Value = s.DueDate?.ToString("yyyy-MM-dd") ?? "N/A";
            }
            snagsSheet.Columns().AdjustToContents();

            // Sheet 4: Last 7 Daily Reports
            var reportsSheet = workbook.Worksheets.Add("Last 7 Daily Reports");
            string[] reportHeaders = ["Report Date", "Author", "Weather", "Workers Count", "Work Done", "Problems"];
            WriteHeaders(reportsSheet, reportHeaders);
            for (int i = 0; i < data.Last7DailyReports.Count; i++)
            {
                var d = data.Last7DailyReports[i];
                var r = i + 2;
                reportsSheet.Cell(r, 1).Value = d.ReportDate.ToString("yyyy-MM-dd");
                reportsSheet.Cell(r, 2).Value = d.Author?.FullName ?? "N/A";
                reportsSheet.Cell(r, 3).Value = d.Weather;
                reportsSheet.Cell(r, 4).Value = d.WorkersCount;
                reportsSheet.Cell(r, 5).Value = d.WorkDone;
                reportsSheet.Cell(r, 6).Value = d.Problems ?? string.Empty;
            }
            reportsSheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void AddKeyValueCell(TableDescriptor table, string key, string value)
        {
            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Background(Colors.Grey.Lighten4)
                .Padding(4).Text(key).Bold();
            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                .Padding(4).Text(value);
        }

        private static void AddHeaderRow(TableDescriptor table, params string[] headers)
        {
            foreach (var h in headers)
            {
                table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Background(Colors.Blue.Lighten4)
                    .Padding(4).Text(h).Bold();
            }
        }

        private static void AddDataRow(TableDescriptor table, params string[] values)
        {
            foreach (var v in values)
            {
                table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                    .Padding(4).Text(v);
            }
        }

        private static void WriteHeaders(IXLWorksheet sheet, string[] headers)
        {
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cell(1, i + 1).Value = headers[i];
            }
            StyleHeaderRow(sheet.Range(1, 1, 1, headers.Length));
        }

        private static void StyleHeaderRow(IXLRange range)
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.BackgroundColor = XLColor.LightSteelBlue;
        }

        private static string SanitizeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(name.Select(c => invalid.Contains(c) ? '-' : c).ToArray());
            return string.IsNullOrWhiteSpace(cleaned) ? "project" : cleaned;
        }

        private sealed record TaskStatusCount(string Status, int Count);

        private sealed record ProjectReportData(
            Project Project,
            int TotalTasks,
            int DoneTasks,
            double ProgressPercent,
            List<TaskStatusCount> TasksByStatus,
            List<ProjectTask> OverdueTasks,
            List<Snag> OpenSnags,
            List<DailyReport> Last7DailyReports,
            DateTime GeneratedAtUtc);
    }
}

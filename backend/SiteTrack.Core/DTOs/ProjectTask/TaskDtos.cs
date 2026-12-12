using SiteTrack.Core.Enums;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Core.DTOs
{
    /// <summary>Payload to create a project task (initial status is always ToDo).</summary>
    /// <param name="Title">Task title (3-200 chars).</param>
    /// <param name="Description">Optional task description (max 2000 chars).</param>
    /// <param name="Phase">Construction phase (e.g., Foundations, Structure, Finishing; max 100 chars).</param>
    /// <param name="AssigneeId">User ID of an active member of the project.</param>
    /// <param name="Priority">Accepted values: Low, Medium, High, Critical.</param>
    /// <param name="StartDate">Task start date (UTC).</param>
    /// <param name="DueDate">Task due date (UTC, &gt;= StartDate).</param>
    public record CreateTaskDto(
        string Title,
        string? Description,
        string Phase,
        int AssigneeId,
        TaskPriority Priority,
        DateTime StartDate,
        DateTime DueDate
    );

    /// <summary>Payload to update task details (Status cannot be edited directly).</summary>
    /// <param name="Title">Task title (3-200 chars).</param>
    /// <param name="Description">Optional task description (max 2000 chars).</param>
    /// <param name="Phase">Construction phase (e.g., Foundations, Structure, Finishing; max 100 chars).</param>
    /// <param name="AssigneeId">User ID of an active member of the project.</param>
    /// <param name="Priority">Accepted values: Low, Medium, High, Critical.</param>
    /// <param name="StartDate">Task start date (UTC).</param>
    /// <param name="DueDate">Task due date (UTC, &gt;= StartDate).</param>
    public record UpdateTaskDto(
        string Title,
        string? Description,
        string Phase,
        int AssigneeId,
        TaskPriority Priority,
        DateTime StartDate,
        DateTime DueDate
    );

    /// <summary>Request to transition a task along the Table 5.1 lifecycle.</summary>
    /// <param name="Action">Accepted values: Start, SendForReview, Approve, Return, Block, Unblock.</param>
    /// <param name="Reason">Required when Action is Return or Block; optional/ignored otherwise.</param>
    public record TaskTransitionRequestDto(
        string Action,
        string? Reason
    );

    // Complete task details (List, Kanban & Detail views)
    // Includes computed bool IsOverdue => DueDate < DateTime.UtcNow && Status != TaskStatus.Done
    public record TaskResponseDto(
        int Id,
        int ProjectId,
        string ProjectName,
        string Title,
        string? Description,
        string Phase,
        int AssigneeId,
        string AssigneeName,
        string? AssigneePhotoUrl,
        TaskPriority Priority,
        TaskStatus Status,
        DateTime StartDate,
        DateTime DueDate,
        DateTime? CompletedAt,
        string? ReturnReason,
        bool IsOverdue,
        int CommentsCount
    );

    /// <summary>Query filters for project tasks list and Kanban views.</summary>
    /// <param name="AssigneeId">Filter by assigned user ID.</param>
    /// <param name="Phase">Filter by phase name (case-insensitive, e.g., Foundations, Structure, Finishing).</param>
    /// <param name="Status">Filter by status: ToDo, InProgress, InReview, Done, or Blocked.</param>
    /// <param name="OverdueOnly">Set true to return only tasks where DueDate &lt; UtcNow and Status != Done.</param>
    public record TaskFilterDto(
        int? AssigneeId = null,
        string? Phase = null,
        TaskStatus? Status = null,
        bool? OverdueOnly = null
    );
}

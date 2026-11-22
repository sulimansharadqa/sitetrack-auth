using SiteTrack.Core.Enums;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Core.DTOs
{
    // Project Manager creates a task in a project (Initial status will be ToDo)
    public record CreateTaskDto(
        int ProjectId,
        string Title,
        string? Description,
        string Phase,
        int AssigneeId,
        TaskPriority Priority,
        DateTime StartDate,
        DateTime DueDate
    );

    // Update task details
    // Note: NO Status property allowed here
    public record UpdateTaskDto(
        string Title,
        string? Description,
        string Phase,
        int AssigneeId,
        TaskPriority Priority,
        DateTime StartDate,
        DateTime DueDate
    );

    // Task State Machine Transition Request (Start, SubmitForReview, Block, Unblock, Approve, Return)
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

    // Filter parameters for List & Kanban board views
    public record TaskFilterDto(
        int? AssigneeId = null,
        string? Phase = null,
        TaskStatus? Status = null,
        bool? OverdueOnly = null
    );
}

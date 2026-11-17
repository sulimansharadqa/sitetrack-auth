using SiteTrack.Core.Enums;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Core.Entities
{
    public class ProjectTask
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Phase { get; set; } = string.Empty;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public TaskStatus Status { get; set; } = TaskStatus.ToDo;
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? ReturnReason { get; set; }

        // Foreign Keys
        public int ProjectId { get; set; }
        public Project? Project { get; set; }

        public int AssigneeId { get; set; }
        public User? Assignee { get; set; }

        // Navigation Properties
        public List<TaskComment> Comments { get; set; } = [];
    }
}

namespace SiteTrack.Core.Enums
{
    /// <summary>Workflow status of a task (enforced via Table 5.1 transitions).</summary>
    public enum TaskStatus
    {
        /// <summary>Task created and waiting to be started.</summary>
        ToDo = 1,
        /// <summary>Task is actively being worked on.</summary>
        InProgress = 2,
        /// <summary>Task submitted by assignee for manager review.</summary>
        InReview = 3,
        /// <summary>Approved by Project Manager/Admin (final status).</summary>
        Done = 4,
        /// <summary>Task is blocked with a required reason.</summary>
        Blocked = 5
    }
}

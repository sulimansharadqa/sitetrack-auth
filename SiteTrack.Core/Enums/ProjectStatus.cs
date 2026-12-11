namespace SiteTrack.Core.Enums
{
    /// <summary>Lifecycle status of a construction project.</summary>
    public enum ProjectStatus
    {
        /// <summary>Project is in initial planning.</summary>
        Planning = 1,
        /// <summary>Project is actively executing (Hangfire reminders run only for Active projects).</summary>
        Active = 2,
        /// <summary>Project is temporarily paused.</summary>
        OnHold = 3,
        /// <summary>Project is finished and permanently read-only.</summary>
        Completed = 4
    }
}

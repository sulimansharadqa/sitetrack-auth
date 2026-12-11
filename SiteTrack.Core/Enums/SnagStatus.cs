using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Enums
{
    /// <summary>Workflow status of a snag (enforced via Table 5.2 transitions).</summary>
    public enum SnagStatus
    {
        /// <summary>Newly logged snag awaiting assignment.</summary>
        Open = 1,
        /// <summary>Assigned to a project member with a due date.</summary>
        Assigned = 2,
        /// <summary>Marked fixed by assignee with an after-photo.</summary>
        Fixed = 3,
        /// <summary>Verified and closed by Project Manager/Admin (final status).</summary>
        Closed = 4
    }
}

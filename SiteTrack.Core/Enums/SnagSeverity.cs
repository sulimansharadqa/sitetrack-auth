using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Enums
{
    /// <summary>Severity level of a site snag/defect.</summary>
    public enum SnagSeverity
    {
        /// <summary>Minor cosmetic or low-impact defect.</summary>
        Minor = 1,
        /// <summary>Major functional or quality defect.</summary>
        Major = 2,
        /// <summary>Critical safety or structural defect.</summary>
        Critical = 3
    }
}

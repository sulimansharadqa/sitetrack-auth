namespace SiteTrack.Core.Common
{
    /// <summary>The site works in Jordan. Use this when a "calendar day" matters; stored dates stay UTC.</summary>
    public static class SiteTime
    {
        public static readonly TimeZoneInfo Zone =
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

        /// <summary>A task is overdue when its due date is before this moment (the day after it, at the site).</summary>
        public static DateTime OverdueBefore() => Today().ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        /// <summary>Today's calendar date at the site.</summary>
        public static DateOnly Today() =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone));
    }
}

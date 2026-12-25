using System;

namespace RiverLord.Core
{
    /// <summary>
    /// Single UTC source for offline timers, leases, monthly cards, and daily resets.
    /// </summary>
    public static class UtcClock
    {
        public static DateTimeOffset Now => DateTimeOffset.UtcNow;
        public static DateTime UtcDateTime => DateTimeOffset.UtcNow.UtcDateTime;
        public static long UtcTicks => DateTimeOffset.UtcNow.UtcTicks;

        public static DateTime FromTicks(long utcTicks)
        {
            if (utcTicks <= 0) return DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
            return new DateTime(utcTicks, DateTimeKind.Utc);
        }

        public static double SecondsSince(long utcTicks)
        {
            if (utcTicks <= 0) return 0.0;
            return Math.Max(0.0, (Now - new DateTimeOffset(FromTicks(utcTicks), TimeSpan.Zero)).TotalSeconds);
        }

        public static double RemainingSeconds(long endUtcTicks)
        {
            if (endUtcTicks <= 0) return 0.0;
            return Math.Max(0.0, (new DateTimeOffset(FromTicks(endUtcTicks), TimeSpan.Zero) - Now).TotalSeconds);
        }

        public static string TodayKey => Now.ToString("yyyy-MM-dd");
    }
}

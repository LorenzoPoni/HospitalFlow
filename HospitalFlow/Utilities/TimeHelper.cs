using System;
using System.Diagnostics;
using System.Globalization;

namespace HospitalFlow.Utilities;

public static class TimeHelper
{
    public static long GetTimestamp() => Stopwatch.GetTimestamp();

    public static TimeSpan GetElapsed(long startTimestamp) =>
        Stopwatch.GetElapsedTime(startTimestamp);

    public static TimeSpan GetElapsed(long startTimestamp, long endTimestamp) =>
        Stopwatch.GetElapsedTime(startTimestamp, endTimestamp);

    public static double GetElapsedMilliseconds(long startTimestamp) =>
        Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;

    public static double GetElapsedMilliseconds(long startTimestamp, long endTimestamp) =>
        Stopwatch.GetElapsedTime(startTimestamp, endTimestamp).TotalMilliseconds;

    public static TimeSpan TicksToTimeSpan(long ticks) =>
        Stopwatch.GetElapsedTime(0, ticks);

    public static string FormatElapsed(TimeSpan elapsed) =>
        elapsed.TotalHours >= 1
            ? elapsed.ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture)
            : elapsed.ToString(@"mm\:ss\.fff", CultureInfo.InvariantCulture);

    public static string FormatDuration(TimeSpan duration)
    {
        double ms = duration.TotalMilliseconds;
        return ms >= 1000
            ? string.Create(CultureInfo.InvariantCulture, $"{duration.TotalSeconds:F2} s")
            : string.Create(CultureInfo.InvariantCulture, $"{ms:F0} ms");
    }
}
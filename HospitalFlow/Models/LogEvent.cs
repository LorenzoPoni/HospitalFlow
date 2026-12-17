using System;

namespace HospitalFlow.Models;

public sealed record LogEvent(
    TimeSpan Elapsed,
    LogSeverity Severity,
    string Stage,
    string Message,
    TriageCode? Code = null);
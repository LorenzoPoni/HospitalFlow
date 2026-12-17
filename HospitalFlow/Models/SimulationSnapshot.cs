using System;
using System.Collections.Generic;

namespace HospitalFlow.Models;

public sealed record DurationStats(
    long SampleCount,
    TimeSpan Min,
    TimeSpan Average,
    TimeSpan Max)
{
    public static DurationStats Empty { get; } = new(0, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);
}

public sealed record TriageCodeSnapshot(
    TriageCode Code,
    long Triaged,
    long Discharged,
    long Cancelled,
    long AgingPromotions,
    DurationStats VisitQueueWait,
    DurationStats VisitDuration);

public sealed record ArrivalSourceSnapshot(
    ArrivalSource Source,
    long Generated,
    long AdmittedToTriage,
    long Rejected,
    long Diverted,
    long Discharged);

public sealed record LiveResourceState(
    int TriageQueueCount,
    int TriageQueueCapacity,
    int VisitQueueCount,
    int BusyNurses,
    int TotalNurses,
    int BusyDoctors,
    int TotalDoctors,
    int BusyExamRooms,
    int TotalExamRooms);

public sealed record SimulationSnapshot(
    TimeSpan Elapsed,
    long TotalGenerated,
    long TotalAdmittedToTriage,
    long TotalRejected,
    long TotalDiverted,
    long TotalTriaged,
    long TotalVisitsCompleted,
    long TotalCancelled,
    long TotalAgingPromotions,
    long TotalResourceTimeouts,
    long TotalResourceRetries,
    DurationStats TriageWaitTime,
    DurationStats TriageDuration,
    DurationStats VisitQueueWaitTime,
    DurationStats VisitDuration,
    DurationStats TotalTurnaroundTime,
    LiveResourceState ResourceState,
    IReadOnlyList<TriageCodeSnapshot> ByTriageCode,
    IReadOnlyList<ArrivalSourceSnapshot> ByArrivalSource);
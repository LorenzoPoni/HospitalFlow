namespace HospitalFlow.Models;

public sealed record VisitQueueItem(
    Patient Patient,
    long SequenceNumber,
    long EnqueuedTimestamp);
namespace HospitalFlow.Models;

/// <summary>
/// Entità di dominio passata lungo la pipeline.
/// Ogni stadio ne detiene la proprietà esclusiva: nessuna mutazione concorrente tra stadi diversi.
/// </summary>
public sealed class Patient
{
    public Patient(long id, ArrivalSource source, long arrivalTimestamp)
    {
        Id = id;
        Source = source;
        ArrivalTimestamp = arrivalTimestamp;
        Status = PatientStatus.InArrivo;
    }

    public long Id { get; }
    public ArrivalSource Source { get; }
    public TriageCode? TriageCode { get; set; }
    public PatientStatus Status { get; set; }

    // Timestamp monotoni prodotti da Stopwatch.GetTimestamp().
    public long ArrivalTimestamp { get; }
    public long? TriageStartTimestamp { get; set; }
    public long? TriageEndTimestamp { get; set; }
    public long? VisitQueueEnqueuedTimestamp { get; set; }
    public long? VisitStartTimestamp { get; set; }
    public long? VisitEndTimestamp { get; set; }

    public int AgingPromotionsCount { get; set; }
    public int ResourceRetryCount { get; set; }
}
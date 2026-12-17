using System.Threading;

namespace HospitalFlow.Utilities;

public sealed class IdGenerator
{
    private long _nextPatientId;
    private long _nextSequenceNumber;

    // Interlocked evita lock e garantisce ID univoci e sequenze FIFO strettamente crescenti tra più produttori.
    public long NextPatientId() => Interlocked.Increment(ref _nextPatientId);

    public long NextSequenceNumber() => Interlocked.Increment(ref _nextSequenceNumber);
}
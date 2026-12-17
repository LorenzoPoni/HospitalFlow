using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using HospitalFlow.Models;

namespace HospitalFlow.Services;

public sealed class VisitResourcePoolService : IDisposable
{
    private readonly SemaphoreSlim _doctorsSemaphore;
    private readonly SemaphoreSlim _roomsSemaphore;
    private readonly ConcurrentQueue<Doctor> _availableDoctors = new();
    private readonly ConcurrentQueue<ExamRoom> _availableRooms = new();
    private int _disposed;

    public VisitResourcePoolService(int doctorCount, int examRoomCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(doctorCount, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(examRoomCount, 1);

        TotalDoctors = doctorCount;
        TotalRooms = examRoomCount;

        _doctorsSemaphore = new SemaphoreSlim(doctorCount, doctorCount);
        _roomsSemaphore = new SemaphoreSlim(examRoomCount, examRoomCount);

        for (int i = 1; i <= doctorCount; i++)
        {
            _availableDoctors.Enqueue(new Doctor(i, $"Medico-{i}"));
        }

        for (int i = 1; i <= examRoomCount; i++)
        {
            _availableRooms.Enqueue(new ExamRoom(i, $"Ambulatorio-{i}"));
        }
    }

    public int TotalDoctors { get; }

    public int DoctorsInUse => TotalDoctors - _doctorsSemaphore.CurrentCount;

    public int TotalRooms { get; }

    public int RoomsInUse => TotalRooms - _roomsSemaphore.CurrentCount;

    public async Task<VisitLease?> TryAcquireAsync(TimeSpan roomTimeout, CancellationToken ct)
    {
        if (roomTimeout < TimeSpan.Zero && roomTimeout != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentOutOfRangeException(nameof(roomTimeout), roomTimeout, "Il timeout non può essere negativo.");
        }

        // Ordine globale fisso: sempre Doctor -> ExamRoom per eliminare l'attesa circolare (deadlock).
        Doctor doctor = await AcquireDoctorAsync(ct).ConfigureAwait(false);
        bool leaseCreated = false;

        try
        {
            bool roomAcquired = await _roomsSemaphore.WaitAsync(roomTimeout, ct).ConfigureAwait(false);
            if (!roomAcquired)
            {
                return null;
            }

            ExamRoom room = DequeueRoomOrRelease();
            var lease = new VisitLease(this, doctor, room);
            leaseCreated = true;
            return lease;
        }
        finally
        {
            // Rilascia immediatamente il medico in caso di timeout, cancellazione o eccezione prima della creazione del lease.
            if (!leaseCreated)
            {
                ReleaseDoctor(doctor);
            }
        }
    }

    public async Task<VisitLease> AcquireExtendedAsync(CancellationToken ct)
    {
        // Mantiene lo stesso ordine globale Doctor -> ExamRoom senza timeout breve (fallback anti-starvation dopo i retry).
        Doctor doctor = await AcquireDoctorAsync(ct).ConfigureAwait(false);
        bool leaseCreated = false;

        try
        {
            await _roomsSemaphore.WaitAsync(ct).ConfigureAwait(false);
            ExamRoom room = DequeueRoomOrRelease();
            var lease = new VisitLease(this, doctor, room);
            leaseCreated = true;
            return lease;
        }
        finally
        {
            if (!leaseCreated)
            {
                ReleaseDoctor(doctor);
            }
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _roomsSemaphore.Dispose();
        _doctorsSemaphore.Dispose();
    }

    private async Task<Doctor> AcquireDoctorAsync(CancellationToken ct)
    {
        await _doctorsSemaphore.WaitAsync(ct).ConfigureAwait(false);

        if (!_availableDoctors.TryDequeue(out Doctor? doctor))
        {
            _doctorsSemaphore.Release();
            throw new InvalidOperationException("Incoerenza interna nel pool medici: coda vuota dopo WaitAsync.");
        }

        return doctor;
    }

    private ExamRoom DequeueRoomOrRelease()
    {
        if (!_availableRooms.TryDequeue(out ExamRoom? room))
        {
            _roomsSemaphore.Release();
            throw new InvalidOperationException("Incoerenza interna nel pool ambulatori: coda vuota dopo WaitAsync.");
        }

        return room;
    }

    private void ReleaseRoom(ExamRoom room)
    {
        // Enqueue deve precedere Release() per garantire la coerenza tra permesso e risorsa nominale.
        _availableRooms.Enqueue(room);
        _roomsSemaphore.Release();
    }

    private void ReleaseDoctor(Doctor doctor)
    {
        _availableDoctors.Enqueue(doctor);
        _doctorsSemaphore.Release();
    }

    public sealed class VisitLease : IDisposable
    {
        private readonly VisitResourcePoolService _pool;
        private int _disposed;

        internal VisitLease(VisitResourcePoolService pool, Doctor doctor, ExamRoom room)
        {
            _pool = pool;
            Doctor = doctor;
            Room = room;
        }

        public Doctor Doctor { get; }

        public ExamRoom Room { get; }

        public void Dispose()
        {
            // Guardia idempotente: evita doppia restituzione e SemaphoreFullException.
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            // Rilascio in ordine inverso rispetto all'acquisizione (ExamRoom -> Doctor).
            _pool.ReleaseRoom(Room);
            _pool.ReleaseDoctor(Doctor);
        }
    }
}
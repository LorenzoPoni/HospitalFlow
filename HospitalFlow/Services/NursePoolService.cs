using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using HospitalFlow.Models;

namespace HospitalFlow.Services;

public sealed class NursePoolService : IDisposable
{
    private readonly SemaphoreSlim _semaphore;
    private readonly ConcurrentQueue<Nurse> _availableNurses = new();
    private int _disposed;

    public NursePoolService(int nurseCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nurseCount, 1);

        TotalCount = nurseCount;
        _semaphore = new SemaphoreSlim(nurseCount, nurseCount);

        for (int i = 1; i <= nurseCount; i++)
        {
            _availableNurses.Enqueue(new Nurse(i, $"Infermiere-{i}"));
        }
    }

    public int TotalCount { get; }

    public int AvailableCount => _semaphore.CurrentCount;

    public int InUseCount => TotalCount - _semaphore.CurrentCount;

    public async Task<NurseLease> AcquireAsync(CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct).ConfigureAwait(false);

        if (!_availableNurses.TryDequeue(out Nurse? nurse))
        {
            // Difesa da invariante violato: restituisce subito il permesso acquisito.
            _semaphore.Release();
            throw new InvalidOperationException("Incoerenza interna nel pool infermieri: coda vuota dopo WaitAsync.");
        }

        return new NurseLease(this, nurse);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _semaphore.Dispose();
    }

    private void ReleaseNurse(Nurse nurse)
    {
        // Enqueue deve precedere Release(): altrimenti un thread risvegliato potrebbe trovare la coda vuota.
        _availableNurses.Enqueue(nurse);
        _semaphore.Release();
    }

    public sealed class NurseLease : IDisposable
    {
        private readonly NursePoolService _pool;
        private int _disposed;

        internal NurseLease(NursePoolService pool, Nurse nurse)
        {
            _pool = pool;
            Nurse = nurse;
        }

        public Nurse Nurse { get; }

        public void Dispose()
        {
            // Guardia idempotente contro doppia Dispose e conseguente SemaphoreFullException.
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _pool.ReleaseNurse(Nurse);
        }
    }
}
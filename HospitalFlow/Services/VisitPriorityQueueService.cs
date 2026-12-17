using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HospitalFlow.Models;
using HospitalFlow.Utilities;

namespace HospitalFlow.Services;

public sealed class VisitPriorityQueueService : IDisposable
{
    private readonly List<VisitQueueItem> _items = new();
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _itemsAvailable = new(0);
    private readonly CancellationTokenSource _completionCts = new();
    private readonly IdGenerator _idGenerator;
    private readonly bool _enableAging;
    private readonly int _agingIntervalMs;

    private bool _isCompleted;
    private int _disposed;

    public VisitPriorityQueueService(SimulationConfig config, IdGenerator idGenerator)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(idGenerator);

        if (config.EnableAging && config.AgingIntervalMs < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(config),
                "AgingIntervalMs deve essere >= 1 quando EnableAging è attivo.");
        }

        _idGenerator = idGenerator;
        _enableAging = config.EnableAging;
        _agingIntervalMs = config.AgingIntervalMs;
    }

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _items.Count;
            }
        }
    }

    public void Enqueue(Patient patient)
    {
        ArgumentNullException.ThrowIfNull(patient);

        if (patient.TriageCode is null)
        {
            throw new ArgumentException(
                "Il paziente deve avere un TriageCode assegnato prima dell'ingresso in coda visite.",
                nameof(patient));
        }

        lock (_lock)
        {
            if (_isCompleted)
            {
                throw new InvalidOperationException("La coda visite è già stata chiusa.");
            }

            long now = TimeHelper.GetTimestamp();
            patient.VisitQueueEnqueuedTimestamp = now;

            // SequenceNumber generato sotto lock per allinearlo strettamente all'ordine di inserimento e al timestamp.
            var item = new VisitQueueItem(patient, _idGenerator.NextSequenceNumber(), now);
            _items.Add(item);
        }

        // Release eseguito fuori dal lock per evitare contesa inutile durante il risveglio dei consumer.
        _itemsAvailable.Release();
    }

    public async Task<VisitQueueItem?> DequeueAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // A coda chiusa si drena direttamente sotto lock senza attendere il semaforo né generare eccezioni.
        if (TryDequeueIfCompleted(out VisitQueueItem? drainedItem))
        {
            return drainedItem;
        }

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _completionCts.Token);

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                await _itemsAvailable.WaitAsync(linkedCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // È scattato solo _completionCts (Complete): drena eventuali pazienti residui prima di restituire null.
                if (TryDequeueIfCompleted(out VisitQueueItem? itemAfterComplete))
                {
                    return itemAfterComplete;
                }

                continue;
            }

            ct.ThrowIfCancellationRequested();

            lock (_lock)
            {
                if (_items.Count > 0)
                {
                    return ExtractBestItemLocked();
                }

                if (_isCompleted)
                {
                    return null;
                }
            }
        }
    }

    public void Complete()
    {
        bool shouldCancel;
        lock (_lock)
        {
            if (_isCompleted)
            {
                return;
            }

            _isCompleted = true;
            shouldCancel = true;
        }

        // Cancel eseguito fuori dal lock perché i callback registrati sul token possono essere invocati in modo sincrono.
        if (shouldCancel)
        {
            _completionCts.Cancel();
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Complete();
        _completionCts.Dispose();
        _itemsAvailable.Dispose();
    }

    private bool TryDequeueIfCompleted(out VisitQueueItem? item)
    {
        lock (_lock)
        {
            if (!_isCompleted)
            {
                item = null;
                return false;
            }

            item = _items.Count > 0 ? ExtractBestItemLocked() : null;
            return true;
        }
    }

    private VisitQueueItem ExtractBestItemLocked()
    {
        // Unico timestamp monotono per valutare tutti i candidati rispetto allo stesso istante.
        long now = _enableAging ? TimeHelper.GetTimestamp() : 0;

        int bestIndex = 0;
        VisitQueueItem bestItem = _items[0];
        long bestPriority = CalculateEffectivePriority(bestItem, now, out int bestAgingSteps);

        for (int i = 1; i < _items.Count; i++)
        {
            VisitQueueItem candidate = _items[i];
            long candidatePriority = CalculateEffectivePriority(candidate, now, out int candidateAgingSteps);

            if (candidatePriority < bestPriority ||
                (candidatePriority == bestPriority && candidate.SequenceNumber < bestItem.SequenceNumber))
            {
                bestIndex = i;
                bestItem = candidate;
                bestPriority = candidatePriority;
                bestAgingSteps = candidateAgingSteps;
            }
        }

        _items.RemoveAt(bestIndex);

        if (_enableAging)
        {
            bestItem.Patient.AgingPromotionsCount = bestAgingSteps;
        }

        return bestItem;
    }

    private long CalculateEffectivePriority(VisitQueueItem item, long nowTimestamp, out int agingSteps)
    {
        int baseWeight = GetBaseWeight(item.Patient.TriageCode!.Value);

        if (!_enableAging)
        {
            agingSteps = 0;
            return baseWeight;
        }

        double elapsedMs = TimeHelper.GetElapsedMilliseconds(item.EnqueuedTimestamp, nowTimestamp);
        if (elapsedMs <= 0)
        {
            agingSteps = 0;
            return baseWeight;
        }

        long steps = (long)(elapsedMs / _agingIntervalMs);
        agingSteps = steps >= int.MaxValue ? int.MaxValue : (int)steps;

        // Sottrazione senza tetto massimo (in long per evitare overflow): impedisce teoricamente la starvation.
        return baseWeight - steps;
    }

    private static int GetBaseWeight(TriageCode code) => code switch
    {
        TriageCode.Rosso => 0,
        TriageCode.Arancione => 10,
        TriageCode.Verde => 20,
        TriageCode.Bianco => 30,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Codice triage non valido.")
    };
}
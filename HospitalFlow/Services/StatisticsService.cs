using System;
using System.Threading;
using HospitalFlow.Models;
using HospitalFlow.Utilities;

namespace HospitalFlow.Services;

public sealed class StatisticsService
{
    private const int TriageCodeCount = 4;
    private const int ArrivalSourceCount = 2;

    // Contatori scalari globali.
    private long _totalCancelled;
    private long _totalResourceTimeouts;
    private long _totalResourceRetries;

    // Contatori per ArrivalSource (indicizzati tramite (int)ArrivalSource).
    private readonly long[] _generatedBySource = new long[ArrivalSourceCount];
    private readonly long[] _admittedBySource = new long[ArrivalSourceCount];
    private readonly long[] _rejectedBySource = new long[ArrivalSourceCount];
    private readonly long[] _divertedBySource = new long[ArrivalSourceCount];
    private readonly long[] _dischargedBySource = new long[ArrivalSourceCount];

    // Contatori per TriageCode (indicizzati tramite (int)TriageCode).
    private readonly long[] _triagedByCode = new long[TriageCodeCount];
    private readonly long[] _dischargedByCode = new long[TriageCodeCount];
    private readonly long[] _cancelledByCode = new long[TriageCodeCount];
    private readonly long[] _agingPromotionsByCode = new long[TriageCodeCount];

    // Tempi globali in tick monotoni (Stopwatch).
    private readonly DurationAccumulator _triageWaitTime = new();
    private readonly DurationAccumulator _triageDuration = new();
    private readonly DurationAccumulator _visitQueueWaitTime = new();
    private readonly DurationAccumulator _visitDuration = new();
    private readonly DurationAccumulator _totalTurnaroundTime = new();

    // Tempi per TriageCode in tick monotoni.
    private readonly DurationAccumulator[] _visitQueueWaitByCode = new DurationAccumulator[TriageCodeCount];
    private readonly DurationAccumulator[] _visitDurationByCode = new DurationAccumulator[TriageCodeCount];

    public StatisticsService()
    {
        for (int i = 0; i < TriageCodeCount; i++)
        {
            _visitQueueWaitByCode[i] = new DurationAccumulator();
            _visitDurationByCode[i] = new DurationAccumulator();
        }
    }

    public void RecordGenerated(ArrivalSource source) =>
        Interlocked.Increment(ref _generatedBySource[GetSourceIndex(source)]);

    public void RecordAdmittedToTriage(ArrivalSource source) =>
        Interlocked.Increment(ref _admittedBySource[GetSourceIndex(source)]);

    public void RecordRejected(ArrivalSource source) =>
        Interlocked.Increment(ref _rejectedBySource[GetSourceIndex(source)]);

    public void RecordDiverted(ArrivalSource source) =>
        Interlocked.Increment(ref _divertedBySource[GetSourceIndex(source)]);

    public void RecordTriageStarted(long arrivalTimestamp, long triageStartTimestamp) =>
        _triageWaitTime.Record(triageStartTimestamp - arrivalTimestamp);

    public void RecordTriageCompleted(TriageCode code, long triageStartTimestamp, long triageEndTimestamp)
    {
        Interlocked.Increment(ref _triagedByCode[GetCodeIndex(code)]);
        _triageDuration.Record(triageEndTimestamp - triageStartTimestamp);
    }

    public void RecordAgingPromotions(TriageCode code, int promotions)
    {
        if (promotions <= 0)
        {
            return;
        }

        Interlocked.Add(ref _agingPromotionsByCode[GetCodeIndex(code)], promotions);
    }

    public void RecordVisitStarted(TriageCode code, long visitQueueEnqueuedTimestamp, long visitStartTimestamp)
    {
        long waitTicks = visitStartTimestamp - visitQueueEnqueuedTimestamp;
        _visitQueueWaitTime.Record(waitTicks);
        _visitQueueWaitByCode[GetCodeIndex(code)].Record(waitTicks);
    }

    public void RecordVisitCompleted(
        ArrivalSource source,
        TriageCode code,
        long arrivalTimestamp,
        long visitStartTimestamp,
        long visitEndTimestamp)
    {
        Interlocked.Increment(ref _dischargedBySource[GetSourceIndex(source)]);
        Interlocked.Increment(ref _dischargedByCode[GetCodeIndex(code)]);

        long visitTicks = visitEndTimestamp - visitStartTimestamp;
        _visitDuration.Record(visitTicks);
        _visitDurationByCode[GetCodeIndex(code)].Record(visitTicks);
        _totalTurnaroundTime.Record(visitEndTimestamp - arrivalTimestamp);
    }

    public void RecordCancelled(TriageCode? code = null)
    {
        Interlocked.Increment(ref _totalCancelled);

        if (code.HasValue)
        {
            Interlocked.Increment(ref _cancelledByCode[GetCodeIndex(code.Value)]);
        }
    }

    public void RecordResourceTimeout() => Interlocked.Increment(ref _totalResourceTimeouts);

    public void RecordResourceRetry() => Interlocked.Increment(ref _totalResourceRetries);

    public SimulationSnapshot CreateSnapshot(TimeSpan elapsed, LiveResourceState resourceState)
    {
        ArgumentNullException.ThrowIfNull(resourceState);

        var bySource = new ArrivalSourceSnapshot[ArrivalSourceCount];
        long totalGenerated = 0;
        long totalAdmitted = 0;
        long totalRejected = 0;
        long totalDiverted = 0;

        for (int i = 0; i < ArrivalSourceCount; i++)
        {
            long generated = Interlocked.Read(ref _generatedBySource[i]);
            long admitted = Interlocked.Read(ref _admittedBySource[i]);
            long rejected = Interlocked.Read(ref _rejectedBySource[i]);
            long diverted = Interlocked.Read(ref _divertedBySource[i]);
            long discharged = Interlocked.Read(ref _dischargedBySource[i]);

            totalGenerated += generated;
            totalAdmitted += admitted;
            totalRejected += rejected;
            totalDiverted += diverted;

            bySource[i] = new ArrivalSourceSnapshot(
                Source: (ArrivalSource)i,
                Generated: generated,
                AdmittedToTriage: admitted,
                Rejected: rejected,
                Diverted: diverted,
                Discharged: discharged);
        }

        var byCode = new TriageCodeSnapshot[TriageCodeCount];
        long totalTriaged = 0;
        long totalDischarged = 0;
        long totalAgingPromotions = 0;

        for (int i = 0; i < TriageCodeCount; i++)
        {
            long triaged = Interlocked.Read(ref _triagedByCode[i]);
            long discharged = Interlocked.Read(ref _dischargedByCode[i]);
            long cancelled = Interlocked.Read(ref _cancelledByCode[i]);
            long agingPromotions = Interlocked.Read(ref _agingPromotionsByCode[i]);

            totalTriaged += triaged;
            totalDischarged += discharged;
            totalAgingPromotions += agingPromotions;

            byCode[i] = new TriageCodeSnapshot(
                Code: (TriageCode)i,
                Triaged: triaged,
                Discharged: discharged,
                Cancelled: cancelled,
                AgingPromotions: agingPromotions,
                VisitQueueWait: _visitQueueWaitByCode[i].ToStats(),
                VisitDuration: _visitDurationByCode[i].ToStats());
        }

        return new SimulationSnapshot(
            Elapsed: elapsed,
            TotalGenerated: totalGenerated,
            TotalAdmittedToTriage: totalAdmitted,
            TotalRejected: totalRejected,
            TotalDiverted: totalDiverted,
            TotalTriaged: totalTriaged,
            TotalVisitsCompleted: totalDischarged,
            TotalCancelled: Interlocked.Read(ref _totalCancelled),
            TotalAgingPromotions: totalAgingPromotions,
            TotalResourceTimeouts: Interlocked.Read(ref _totalResourceTimeouts),
            TotalResourceRetries: Interlocked.Read(ref _totalResourceRetries),
            TriageWaitTime: _triageWaitTime.ToStats(),
            TriageDuration: _triageDuration.ToStats(),
            VisitQueueWaitTime: _visitQueueWaitTime.ToStats(),
            VisitDuration: _visitDuration.ToStats(),
            TotalTurnaroundTime: _totalTurnaroundTime.ToStats(),
            ResourceState: resourceState,
            ByTriageCode: byCode,
            ByArrivalSource: bySource);
    }

    private static int GetCodeIndex(TriageCode code)
    {
        int index = (int)code;
        if ((uint)index >= TriageCodeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(code), code, "Codice triage non valido.");
        }

        return index;
    }

    private static int GetSourceIndex(ArrivalSource source)
    {
        int index = (int)source;
        if ((uint)index >= ArrivalSourceCount)
        {
            throw new ArgumentOutOfRangeException(nameof(source), source, "Fonte di arrivo non valida.");
        }

        return index;
    }

    private sealed class DurationAccumulator
    {
        private long _count;
        private long _totalTicks;
        private long _minTicks = long.MaxValue;
        private long _maxTicks = long.MinValue;

        public void Record(long durationTicks)
        {
            if (durationTicks < 0)
            {
                durationTicks = 0;
            }

            // Aggiorna min, max e somma prima di incrementare _count per minimizzare letture incoerenti negli snapshot live.
            UpdateMin(ref _minTicks, durationTicks);
            UpdateMax(ref _maxTicks, durationTicks);
            Interlocked.Add(ref _totalTicks, durationTicks);
            Interlocked.Increment(ref _count);
        }

        public DurationStats ToStats()
        {
            long count = Interlocked.Read(ref _count);
            if (count == 0)
            {
                return DurationStats.Empty;
            }

            long total = Interlocked.Read(ref _totalTicks);
            long min = Interlocked.Read(ref _minTicks);
            long max = Interlocked.Read(ref _maxTicks);

            // Ulteriore guardia per evitare sentinelle long.MaxValue/MinValue durante snapshot live concorrenti.
            if (min == long.MaxValue || max == long.MinValue)
            {
                return DurationStats.Empty;
            }

            return new DurationStats(
                SampleCount: count,
                Min: TimeHelper.TicksToTimeSpan(min),
                Average: TimeHelper.TicksToTimeSpan(total / count),
                Max: TimeHelper.TicksToTimeSpan(max));
        }

        private static void UpdateMin(ref long target, long candidate)
        {
            long current = Interlocked.Read(ref target);
            while (candidate < current)
            {
                long previous = Interlocked.CompareExchange(ref target, candidate, current);
                if (previous == current)
                {
                    break;
                }

                current = previous;
            }
        }

        private static void UpdateMax(ref long target, long candidate)
        {
            long current = Interlocked.Read(ref target);
            while (candidate > current)
            {
                long previous = Interlocked.CompareExchange(ref target, candidate, current);
                if (previous == current)
                {
                    break;
                }

                current = previous;
            }
        }
    }
}
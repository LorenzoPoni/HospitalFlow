using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using HospitalFlow.Models;

namespace HospitalFlow.Services;

public sealed class TriageQueueService
{
    private readonly Channel<Patient> _channel;

    public TriageQueueService(SimulationConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentOutOfRangeException.ThrowIfLessThan(config.TriageQueueCapacity, 1);

        Capacity = config.TriageQueueCapacity;

        // FullMode.Wait consente a TryWrite di restituire false a buffer pieno (a differenza di DropWrite che scarta silenziosamente).
        var options = new BoundedChannelOptions(Capacity)
        {
            SingleWriter = false,
            SingleReader = true,
            FullMode = BoundedChannelFullMode.Wait
        };

        _channel = Channel.CreateBounded<Patient>(options);
    }

    public int Capacity { get; }

    // Valore approssimato destinato al solo monitoraggio live.
    public int Count => _channel.Reader.Count;

    public bool TryEnqueue(Patient patient)
    {
        ArgumentNullException.ThrowIfNull(patient);
        return _channel.Writer.TryWrite(patient);
    }

    public async Task<bool> TryEnqueueWithTimeoutAsync(Patient patient, TimeSpan timeout, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(patient);

        if (timeout < TimeSpan.Zero && timeout != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Il timeout non può essere negativo.");
        }

        ct.ThrowIfCancellationRequested();

        if (_channel.Writer.TryWrite(patient))
        {
            return true;
        }

        if (timeout == TimeSpan.Zero)
        {
            return false;
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (timeout != Timeout.InfiniteTimeSpan)
        {
            timeoutCts.CancelAfter(timeout);
        }

        try
        {
            // Ciclo necessario perché tra WaitToWriteAsync e TryWrite l'altro produttore può occupare l'ultimo posto libero.
            while (await _channel.Writer.WaitToWriteAsync(timeoutCts.Token).ConfigureAwait(false))
            {
                if (_channel.Writer.TryWrite(patient))
                {
                    return true;
                }
            }

            return false;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Scaduto solo il timeout dell'ambulanza (non la cancellazione esterna): paziente dirottato.
            return false;
        }
    }

    public ValueTask<bool> WaitToReadAsync(CancellationToken ct) =>
        _channel.Reader.WaitToReadAsync(ct);

    public bool TryDequeue([NotNullWhen(true)] out Patient? patient) =>
        _channel.Reader.TryRead(out patient);

    public void Complete() => _channel.Writer.TryComplete();
}
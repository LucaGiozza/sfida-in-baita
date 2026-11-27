using System.Diagnostics;

namespace BirthdayGame.Services;

/// <summary>
/// Orologio dei timer di gioco. Misura il tempo reale trascorso (non conta
/// i "battiti"), così il conto alla rovescia non accumula ritardi.
/// </summary>
public sealed class GameClock : IDisposable
{
    private CancellationTokenSource? _cts;

    public bool Running => _cts is not null;

    public void Start(Func<double, Task> onTick, int intervalMs = 200)
    {
        Stop();
        _cts = new CancellationTokenSource();
        _ = LoopAsync(onTick, intervalMs, _cts.Token);
    }

    private static async Task LoopAsync(Func<double, Task> onTick, int intervalMs, CancellationToken token)
    {
        var watch = Stopwatch.StartNew();
        var last = watch.Elapsed;
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(intervalMs));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                var now = watch.Elapsed;
                var delta = (now - last).TotalSeconds;
                last = now;
                await onTick(delta);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void Stop()
    {
        if (_cts is null) return;
        _cts.Cancel();
        _cts.Dispose();
        _cts = null;
    }

    public void Dispose() => Stop();
}

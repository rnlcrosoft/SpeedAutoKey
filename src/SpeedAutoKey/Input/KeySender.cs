using System.Diagnostics;

namespace SpeedAutoKey.Input;

internal sealed class KeySender : IDisposable
{
    private readonly object _syncRoot = new();
    private CancellationTokenSource? _cancellation;
    private Task? _worker;
    private int _running;

    public bool IsRunning => Volatile.Read(ref _running) == 1;

    public void Start(SenderOptions options)
    {
        CancellationTokenSource cancellation;
        lock (_syncRoot)
        {
            if (IsRunning)
            {
                return;
            }

            _cancellation?.Dispose();
            _cancellation = new CancellationTokenSource();
            cancellation = _cancellation;
            Volatile.Write(ref _running, 1);
            _worker = Task.Run(() => Run(options, cancellation.Token));
        }
    }

    public void Stop()
    {
        lock (_syncRoot)
        {
            _cancellation?.Cancel();
        }
    }

    public void Dispose()
    {
        Task? worker;
        lock (_syncRoot)
        {
            _cancellation?.Cancel();
            worker = _worker;
        }

        try
        {
            worker?.Wait(500);
        }
        catch (AggregateException)
        {
        }

        lock (_syncRoot)
        {
            _cancellation?.Dispose();
            _cancellation = null;
            _worker = null;
        }
    }

    private void Run(SenderOptions options, CancellationToken token)
    {
        var sentCount = 0;
        var random = new Random();
        using var timerResolution = new TimerResolutionScope();
        var stopwatch = Stopwatch.StartNew();
        var nextPressAt = 0.0;

        try
        {
            while (!token.IsCancellationRequested)
            {
                if (options.EnableLimit && sentCount >= options.MaximumCount)
                {
                    break;
                }

                var keyIsDown = false;
                var timing = CalculateTiming(options, random);
                var cycleStart = options.Unlimited ? stopwatch.Elapsed.TotalMilliseconds : nextPressAt;

                try
                {
                    WaitUntil(stopwatch, cycleStart, token);
                    NativeMethods.ReleaseActivationModifiers(options.ActivationKeys, options.TargetKeys);
                    NativeMethods.SendCombinationDown(options.TargetKeys);
                    keyIsDown = true;
                    WaitUntil(stopwatch, cycleStart + timing.DownMilliseconds, token);
                }
                finally
                {
                    if (keyIsDown)
                    {
                        NativeMethods.SendCombinationUp(options.TargetKeys);
                    }
                }

                sentCount++;

                if (!options.Unlimited)
                {
                    nextPressAt = cycleStart + timing.PeriodMilliseconds;
                    var now = stopwatch.Elapsed.TotalMilliseconds;
                    if (nextPressAt < now - timing.PeriodMilliseconds)
                    {
                        nextPressAt = now;
                    }
                }

                if (options.Unlimited && sentCount % 512 == 0)
                {
                    Thread.Yield();
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }

    private static Timing CalculateTiming(SenderOptions options, Random random)
    {
        if (options.Unlimited)
        {
            return new Timing(0, 0);
        }

        var period = 1000.0 / Math.Max(0.1, (double)options.KeysPerSecond);

        if (options.Random)
        {
            period *= 0.65 + (random.NextDouble() * 0.70);
        }

        var duty = Math.Clamp((double)options.DutyCycle / 100.0, 0.01, 0.99);
        return new Timing(period, period * duty);
    }

    private static void WaitUntil(Stopwatch stopwatch, double targetMilliseconds, CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();

            var remaining = targetMilliseconds - stopwatch.Elapsed.TotalMilliseconds;
            if (remaining <= 0)
            {
                return;
            }

            if (remaining > 3)
            {
                var sleep = Math.Max(1, (int)Math.Floor(remaining) - 1);
                if (token.WaitHandle.WaitOne(sleep))
                {
                    token.ThrowIfCancellationRequested();
                }
            }
            else if (remaining > 0.7)
            {
                Thread.Sleep(0);
            }
            else
            {
                Thread.SpinWait(120);
            }
        }
    }

    private sealed class TimerResolutionScope : IDisposable
    {
        private const uint OneMillisecond = 1;
        private readonly bool _enabled;

        public TimerResolutionScope()
        {
            _enabled = NativeMethods.timeBeginPeriod(OneMillisecond) == 0;
        }

        public void Dispose()
        {
            if (_enabled)
            {
                NativeMethods.timeEndPeriod(OneMillisecond);
            }
        }
    }

    private readonly record struct Timing(double PeriodMilliseconds, double DownMilliseconds);
}

internal sealed record SenderOptions(
    KeyCombination TargetKeys,
    KeyCombination ActivationKeys,
    decimal KeysPerSecond,
    bool Unlimited,
    bool Random,
    decimal DutyCycle,
    bool EnableLimit,
    int MaximumCount);

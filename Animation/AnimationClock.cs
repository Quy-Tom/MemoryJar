using System.Diagnostics;
using System.Windows.Media;
using MemoryJar.Services;

namespace MemoryJar.Animation;

/// <summary>One shared UI-thread clock for world animation. It throttles without allocating per frame.</summary>
public sealed class AnimationClock : IDisposable
{
    private readonly RuntimePerformanceProbe? _performance;
    private readonly Stopwatch _watch = Stopwatch.StartNew();
    private TimeSpan _last;
    private TimeSpan _accumulator;
    private bool _started;
    public int TargetFps { get; set; } = 30;
    private bool _isPaused;
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value) return;
            _isPaused = value;
            _last = _watch.Elapsed;
            _accumulator = TimeSpan.Zero;
        }
    }
    public event EventHandler<AnimationFrameEventArgs>? Frame;

    public AnimationClock(RuntimePerformanceProbe? performance = null) => _performance = performance;

    public void Start()
    {
        if (_started) return;
        _started = true;
        _last = _watch.Elapsed;
        CompositionTarget.Rendering += OnRendering;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (IsPaused) return;
        var now = _watch.Elapsed;
        var delta = now - _last;
        _last = now;
        _accumulator += delta;
        var interval = TimeSpan.FromSeconds(1d / Math.Clamp(TargetFps, 15, 60));
        if (_accumulator < interval) return;
        var elapsed = _accumulator;
        _accumulator -= interval;
        if (_accumulator > interval * 4) _accumulator = TimeSpan.Zero;
        _performance?.RecordAnimationCallback();
        Frame?.Invoke(this, new AnimationFrameEventArgs(elapsed, now));
    }

    public void Dispose()
    {
        if (!_started) return;
        CompositionTarget.Rendering -= OnRendering;
        _started = false;
    }
}

public sealed class AnimationFrameEventArgs(TimeSpan delta, TimeSpan total) : EventArgs
{
    public TimeSpan Delta { get; } = delta;
    public TimeSpan Total { get; } = total;
}

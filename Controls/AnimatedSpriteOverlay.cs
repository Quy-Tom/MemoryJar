using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MemoryJar.Animation;
using MemoryJar.Rendering;

namespace MemoryJar.Controls;

/// <summary>Mouse-transparent, shared-clock sprite-sheet overlay for authored environmental animation.</summary>
public sealed class AnimatedSpriteOverlay : FrameworkElement
{
    public static readonly DependencyProperty AssetPathProperty = DependencyProperty.Register(nameof(AssetPath), typeof(string), typeof(AnimatedSpriteOverlay), new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FrameWidthProperty = DependencyProperty.Register(nameof(FrameWidth), typeof(int), typeof(AnimatedSpriteOverlay), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FrameHeightProperty = DependencyProperty.Register(nameof(FrameHeight), typeof(int), typeof(AnimatedSpriteOverlay), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FrameCountProperty = DependencyProperty.Register(nameof(FrameCount), typeof(int), typeof(AnimatedSpriteOverlay), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FramesPerSecondProperty = DependencyProperty.Register(nameof(FramesPerSecond), typeof(int), typeof(AnimatedSpriteOverlay), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(AnimatedSpriteOverlay), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly AssetLoader _assets = new();
    private readonly Dictionary<int, BitmapSource> _frames = [];
    private AnimationClock? _clock;
    private TimeSpan _elapsed;

    public string AssetPath { get => (string)GetValue(AssetPathProperty); set => SetValue(AssetPathProperty, value); }
    public int FrameWidth { get => (int)GetValue(FrameWidthProperty); set => SetValue(FrameWidthProperty, value); }
    public int FrameHeight { get => (int)GetValue(FrameHeightProperty); set => SetValue(FrameHeightProperty, value); }
    public int FrameCount { get => (int)GetValue(FrameCountProperty); set => SetValue(FrameCountProperty, value); }
    public int FramesPerSecond { get => (int)GetValue(FramesPerSecondProperty); set => SetValue(FramesPerSecondProperty, value); }
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }

    public AnimatedSpriteOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _clock = (Application.Current as App)?.Services.AnimationClock;
        if (_clock is null) return;
        _clock.Frame += OnFrame;
        _clock.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_clock is not null) _clock.Frame -= OnFrame;
        _clock = null;
    }

    private void OnFrame(object? sender, AnimationFrameEventArgs e)
    {
        if (!IsActive) return;
        _elapsed += e.Delta;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (!IsActive || string.IsNullOrWhiteSpace(AssetPath) || FrameCount <= 0) return;
        if (_assets.Load(AssetPath) is not BitmapSource sheet) return;
        var frameNumber = (int)(_elapsed.TotalSeconds * Math.Max(1, FramesPerSecond)) % FrameCount;
        if (!_frames.TryGetValue(frameNumber, out var frame))
        {
            frame = new CroppedBitmap(sheet, new Int32Rect(frameNumber * FrameWidth, 0, FrameWidth, FrameHeight));
            frame.Freeze();
            _frames[frameNumber] = frame;
        }
        drawingContext.DrawImage(frame, new Rect(0, 0, RenderSize.Width, RenderSize.Height));
    }
}

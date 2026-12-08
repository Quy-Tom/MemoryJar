using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Collections.Specialized;
using MemoryJar.Animation;
using MemoryJar.Models;
using MemoryJar.Rendering;
using MemoryJar.Services;
using MemoryJar.Worlds;

namespace MemoryJar.Controls;

public sealed class SakuraJarWorldControl : FrameworkElement
{
    private readonly AssetLoader _assets = new();
    private readonly SpriteSheetAnimator _petals = new(new(AssetCatalog.PetalSheet, 128, 128, 8, 10));
    private readonly SpriteSheetAnimator _fireflies = new(new(AssetCatalog.FireflySheet, 64, 64, 6, 8));
    private readonly SpriteSheetAnimator _rabbit = new(new(AssetCatalog.RabbitSheet, 192, 192, 8, 6));
    private readonly SpriteSheetAnimator _rabbitActions = new(new(AssetCatalog.RabbitSpiritActionsSheet, 192, 192, 8, 6));
    private readonly SpriteSheetAnimator _pondRipples = new(new(AssetCatalog.PondRipplesSheet, 1600, 900, 2, 2));
    private TimeSpan _elapsed;
    private AnimationClock? _clock;
    private readonly List<(Rect Bounds, Memory Memory)> _hitRegions = [];
    private readonly List<(Rect Bounds, TimeCapsule Capsule)> _capsuleHitRegions = [];
    private readonly Dictionary<(string Path, int Frame), BitmapSource> _frameCache = [];
    private readonly Dictionary<string, SpriteSheetAnimator> _themeAnimators = new(StringComparer.OrdinalIgnoreCase);
    private Memory? _hoveredMemory;
    private TimeCapsule? _hoveredCapsule;
    private Memory? _draggedMemory;
    private Point _dragStart;
    private Point _dragOriginal;
    private SpiritBehaviorController? _spiritController;
    private MemorySpirit? _spirit;
    private Rect _spiritBounds;
    private SpiritActivity _lastSpiritActivity;
    private WorldTimePeriod _renderPeriod = WorldTimePeriod.Night;
    private WorldTimePeriod _transitionFrom = WorldTimePeriod.Night;
    private double _periodTransitionRemaining;
    private RectangleGeometry? _clipGeometry;
    private Size _clipSize;
    private RuntimePerformanceProbe? _performance;
    private bool _hitRegionsDirty = true;
    private bool _rebuildingHitRegions;
    private Size _hitRegionSize;
    private readonly Dictionary<Guid, MemoryRenderEntry> _memoryRenderCache = [];
    private bool _memoryRenderCacheDirty = true;
    private Size _memoryRenderCacheSize;
    private JarTheme _memoryRenderCacheTheme;
    private readonly Dictionary<WorldTimePeriod, DrawingGroup> _retainedPreGroups = [];
    private readonly Dictionary<WorldTimePeriod, DrawingGroup> _retainedPostGroups = [];
    private bool _retainedGroupsDirty = true;
    private Size _retainedGroupsSize;
    private bool _retainedPrototype;
    private int _retainedGroupRebuilds;

    public void EnableRetainedStaticPrototype()
    {
        _retainedPrototype = true;
        _retainedGroupsDirty = true;
        InvalidateVisual();
    }
    private WorldThemeDefinition Definition => WorldThemeRegistry.Get(Theme);

    public static readonly DependencyProperty MemoriesProperty = DependencyProperty.Register(nameof(Memories), typeof(IEnumerable<Memory>), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(Array.Empty<Memory>(), FrameworkPropertyMetadataOptions.AffectsRender, OnMemoriesChanged));
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SpiritProperty = DependencyProperty.Register(nameof(Spirit), typeof(MemorySpirit), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnSpiritChanged));
    public static readonly DependencyProperty CapsulesProperty = DependencyProperty.Register(nameof(Capsules), typeof(IEnumerable<TimeCapsule>), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(Array.Empty<TimeCapsule>(), FrameworkPropertyMetadataOptions.AffectsRender, OnCapsulesChanged));
    public static readonly DependencyProperty WorldTimePeriodProperty = DependencyProperty.Register(nameof(WorldTimePeriod), typeof(WorldTimePeriod), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(WorldTimePeriod.Night, FrameworkPropertyMetadataOptions.AffectsRender, OnPeriodSettingsChanged));
    public static readonly DependencyProperty UsePeriodLayersProperty = DependencyProperty.Register(nameof(UsePeriodLayers), typeof(bool), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnPeriodSettingsChanged));
    public static readonly DependencyProperty ReducedMotionProperty = DependencyProperty.Register(nameof(ReducedMotion), typeof(bool), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnPeriodSettingsChanged));
    public static readonly DependencyProperty IsMemoryRainOpenProperty = DependencyProperty.Register(nameof(IsMemoryRainOpen), typeof(bool), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ThemeProperty = DependencyProperty.Register(nameof(Theme), typeof(JarTheme), typeof(SakuraJarWorldControl), new FrameworkPropertyMetadata(JarTheme.Sakura, FrameworkPropertyMetadataOptions.AffectsRender, OnThemeChanged));
    public IEnumerable<Memory> Memories { get => (IEnumerable<Memory>)GetValue(MemoriesProperty); set => SetValue(MemoriesProperty, value); }
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    public MemorySpirit? Spirit { get => (MemorySpirit?)GetValue(SpiritProperty); set => SetValue(SpiritProperty, value); }
    public IEnumerable<TimeCapsule> Capsules { get => (IEnumerable<TimeCapsule>)GetValue(CapsulesProperty); set => SetValue(CapsulesProperty, value); }
    public WorldTimePeriod WorldTimePeriod { get => (WorldTimePeriod)GetValue(WorldTimePeriodProperty); set => SetValue(WorldTimePeriodProperty, value); }
    public bool UsePeriodLayers { get => (bool)GetValue(UsePeriodLayersProperty); set => SetValue(UsePeriodLayersProperty, value); }
    public bool ReducedMotion { get => (bool)GetValue(ReducedMotionProperty); set => SetValue(ReducedMotionProperty, value); }
    public bool IsMemoryRainOpen { get => (bool)GetValue(IsMemoryRainOpenProperty); set => SetValue(IsMemoryRainOpenProperty, value); }
    public JarTheme Theme { get => (JarTheme)GetValue(ThemeProperty); set => SetValue(ThemeProperty, value); }
    public event EventHandler<MemoryInteractionEventArgs>? MemoryHovered;
    public event EventHandler<MemoryInteractionEventArgs>? MemoryClicked;
    public event EventHandler<MemoryMovedEventArgs>? MemoryMoved;
    public event EventHandler<CapsuleInteractionEventArgs>? CapsuleHovered;
    public event EventHandler<CapsuleInteractionEventArgs>? CapsuleClicked;
    public event EventHandler? SpiritClicked;
    public event EventHandler? SpiritActivityChanged;

    public SakuraJarWorldControl()
    {
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        MouseMove += OnMouseMove;
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
    }

    private static void OnMemoriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SakuraJarWorldControl)d;
        if (e.OldValue is INotifyCollectionChanged oldCollection) oldCollection.CollectionChanged -= control.OnMemoryCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newCollection) newCollection.CollectionChanged += control.OnMemoryCollectionChanged;
        control._hitRegionsDirty = true;
        control._memoryRenderCacheDirty = true;
        control.InvalidateVisual();
    }

    private static void OnCapsulesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SakuraJarWorldControl)d;
        control._hitRegionsDirty = true;
        control.InvalidateVisual();
    }

    private static void OnSpiritChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SakuraJarWorldControl)d;
        control._spirit = e.NewValue as MemorySpirit;
        control._spiritController = control._spirit is null ? null : new SpiritBehaviorController(control._spirit.Id, control._spirit.Personality, control.Definition);
        control.InvalidateVisual();
    }

    private static void OnThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SakuraJarWorldControl)d;
        control._frameCache.Clear();
        control._themeAnimators.Clear();
        if (control._spirit is not null) control._spiritController = new SpiritBehaviorController(control._spirit.Id, control._spirit.Personality, control.Definition);
        control._hitRegionsDirty = true;
        control._memoryRenderCacheDirty = true;
        control._retainedGroupsDirty = true;
        control._assets.TrimExcept(control.ActiveAssetPaths());
        control.InvalidateVisual();
    }

    private static void OnPeriodSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SakuraJarWorldControl)d;
        control.BeginPeriodTransition();
        control._retainedGroupsDirty = true;
        control._assets.TrimExcept(control.ActiveAssetPaths());
        control.InvalidateVisual();
    }

    private void OnMemoryCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _hitRegionsDirty = true;
        _memoryRenderCacheDirty = true;
        InvalidateVisual();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _clock = (Application.Current as App)?.Services.AnimationClock;
        _performance = (Application.Current as App)?.Services.Performance;
        _assets.SetPerformanceProbe(_performance);
        if (_clock is null) return;
        _clock.Frame += OnFrame;
        _clock.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_clock is not null) _clock.Frame -= OnFrame;
        _clock = null;
        _performance = null;
    }

    private void OnFrame(object? sender, AnimationFrameEventArgs e)
    {
        if (!IsActive) return;
        _elapsed += e.Delta;
        if (_periodTransitionRemaining > 0)
        {
            _periodTransitionRemaining = Math.Max(0, _periodTransitionRemaining - e.Delta.TotalSeconds);
            if (_periodTransitionRemaining == 0)
            {
                _transitionFrom = _renderPeriod;
                _assets.TrimExcept(ActiveAssetPaths());
            }
        }
        if (_spirit is not null && _spiritController is not null)
        {
            _spiritController.Update(e.Delta, Memories);
            _spirit.CurrentActivity = _spiritController.Activity;
            if (_lastSpiritActivity != _spirit.CurrentActivity)
            {
                _lastSpiritActivity = _spirit.CurrentActivity;
                SpiritActivityChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (!IsActive) return;
        _performance?.RecordWorldRender();
        var world = WorldRect();
        var pixelScale = world.Width / 1600d;
        if (_clipGeometry is null || _clipSize != RenderSize)
        {
            _clipSize = RenderSize;
            _clipGeometry = new RectangleGeometry(new Rect(RenderSize));
            _clipGeometry.Freeze();
        }
        dc.PushClip(_clipGeometry);
        if (_renderPeriod != WorldTimePeriod)
        {
            if (_renderPeriod == WorldTimePeriod.Night && !IsLoaded) _renderPeriod = WorldTimePeriod;
            else BeginPeriodTransition();
        }
        var from = _periodTransitionRemaining > 0 && !ReducedMotion && IsActive ? _transitionFrom : WorldTimePeriod;
        var to = WorldTimePeriod;
        var fromAlpha = from == to ? 1 : Math.Clamp(1 - (0.35 - _periodTransitionRemaining) / 0.35, 0, 1);
        var toAlpha = from == to ? 1 : 1 - fromAlpha;
        var backgroundPath = ResolveLayer(Definition.Layers.Back, from, set => set.Back);
        if (backgroundPath is null || _assets.Load(backgroundPath) is null)
            dc.DrawRectangle(new SolidColorBrush(Theme == JarTheme.Galaxy ? Color.FromRgb(18, 18, 52) : Color.FromRgb(23, 26, 42)), null, world);
        var useRetained = _retainedPrototype && Theme == JarTheme.Sakura;
        if (useRetained) PrepareRetainedGroups(world);
        if (useRetained) DrawRetainedGroupPair(dc, _retainedPreGroups, from, to, world, fromAlpha, toAlpha);
        else DrawPeriodLayer(dc, Definition.Layers.Back, from, to, set => set.Back, world, fromAlpha, toAlpha);
        // Legacy Ocean/Forest atmosphere layers are intentionally subtle at
        // .22/.18. Supplied period maps are authored RGBA layers and retain
        // their own alpha rather than being dimmed a second time.
        if (!useRetained)
        {
            DrawPeriodLayer(dc, Definition.Layers.Atmosphere, from, to, set => set.Atmosphere, world, fromAlpha, toAlpha, 1, LegacyAtmosphereOpacity);
            DrawPeriodLayer(dc, Definition.Layers.Ground, from, to, set => set.Ground, world, fromAlpha, toAlpha);
            DrawPeriodLayer(dc, Definition.Layers.Water, from, to, set => set.Water, world, fromAlpha, toAlpha);
        }
        // Galaxy's authored period atmosphere is the replacement for its nebula
        // midground. Keeping the base nebula as the fallback preserves the original
        // composition when a period file is absent.
        if (!useRetained)
        {
            DrawPeriodLayer(dc, Definition.Layers.Midground, from, to,
                set => Theme == JarTheme.Galaxy ? set.Atmosphere : set.Midground,
                world, fromAlpha, toAlpha);
            DrawPeriodLayer(dc, Definition.Layers.PondWater, from, to, set => set.PondWater, world, fromAlpha, toAlpha);
        }
        if (!Definition.Layers.ForegroundAfterObjects)
            DrawPeriodLayer(dc, Definition.Layers.Foreground, from, to, set => set.Foreground, world, fromAlpha, toAlpha);
        if (Theme == JarTheme.Sakura)
            DrawFullSpriteFrame(dc, AssetCatalog.PondRipplesSheet, _pondRipples, _pondRipples.FrameAt(_elapsed), world);
        DrawRabbit(dc, world, pixelScale);
        DrawAmbientSprites(dc, world, pixelScale);
        PrepareMemoryRenderCache(world, pixelScale);
        _rebuildingHitRegions = _hitRegionsDirty || _hitRegionSize != RenderSize;
        if (_rebuildingHitRegions)
        {
            _hitRegions.Clear();
            _capsuleHitRegions.Clear();
            _hitRegionSize = RenderSize;
            _hitRegionsDirty = false;
        }
        foreach (var memory in Memories) DrawMemoryObject(dc, world, pixelScale, memory);
        foreach (var capsule in Capsules) DrawCapsule(dc, world, pixelScale, capsule);
        _rebuildingHitRegions = false;
        if (Definition.Layers.ForegroundAfterObjects)
        {
            if (useRetained) DrawRetainedGroupPair(dc, _retainedPostGroups, from, to, world, fromAlpha, toAlpha);
            else DrawPeriodLayer(dc, Definition.Layers.Foreground, from, to, set => set.Foreground, world, fromAlpha, toAlpha);
        }
        DrawPeriodOverlay(dc, world, HasPeriodBackground(to));
        DrawLayer(dc, AssetCatalog.JarGlass, world);
        DrawPeriodLayer(dc, Definition.Layers.Reflections, from, to, set => set.Reflections, world, fromAlpha, toAlpha, Definition.Layers.ReflectionOpacity);
        if (IsMemoryRainOpen)
            DrawLayer(dc, AssetCatalog.MemoryRainGlow, new Rect(world.Left + world.Width * .36, world.Top + world.Height * .16, world.Width * .28, world.Height * .28));
        dc.Pop();
    }

    private void PrepareRetainedGroups(Rect world)
    {
        if (!_retainedGroupsDirty && _retainedGroupsSize == world.Size) return;
        _retainedPreGroups.Clear();
        _retainedPostGroups.Clear();
        _retainedGroupsSize = world.Size;
        _retainedGroupsDirty = false;
        foreach (var period in Enum.GetValues<WorldTimePeriod>())
        {
            _retainedPreGroups[period] = BuildRetainedGroup(world, period, postObjects: false);
            _retainedPostGroups[period] = BuildRetainedGroup(world, period, postObjects: true);
        }
        _retainedGroupRebuilds++;
    }

    private DrawingGroup BuildRetainedGroup(Rect world, WorldTimePeriod period, bool postObjects)
    {
        var group = new DrawingGroup();
        using (var drawing = group.Open())
        {
            if (!postObjects)
            {
                var back = ResolveLayer(Definition.Layers.Back, period, set => set.Back);
                if (back is null || _assets.Load(back) is null)
                    drawing.DrawRectangle(new SolidColorBrush(Color.FromRgb(23, 26, 42)), null, world);
                DrawGroupPeriodLayer(drawing, Definition.Layers.Back, period, set => set.Back, world);
                DrawGroupPeriodLayer(drawing, Definition.Layers.Atmosphere, period, set => set.Atmosphere, world, LegacyAtmosphereOpacity);
                DrawGroupPeriodLayer(drawing, Definition.Layers.Ground, period, set => set.Ground, world);
                DrawGroupPeriodLayer(drawing, Definition.Layers.Water, period, set => set.Water, world);
                DrawGroupPeriodLayer(drawing, Definition.Layers.Midground, period, set => set.Midground, world);
                DrawGroupPeriodLayer(drawing, Definition.Layers.PondWater, period, set => set.PondWater, world);
            }
            else if (Definition.Layers.ForegroundAfterObjects)
            {
                DrawGroupPeriodLayer(drawing, Definition.Layers.Foreground, period, set => set.Foreground, world);
            }
        }
        group.Freeze();
        return group;
    }

    private void DrawGroupPeriodLayer(DrawingContext drawing, string? basePath, WorldTimePeriod period, Func<WorldPeriodLayerSet, string?> selector, Rect destination, Func<string, double>? pathOpacity = null)
    {
        var path = ResolveLayer(basePath, period, selector);
        if (path is null || _assets.Load(path) is not ImageSource image) return;
        var opacity = pathOpacity?.Invoke(path) ?? 1;
        if (opacity < 1) drawing.PushOpacity(opacity);
        drawing.DrawImage(image, destination);
        if (opacity < 1) drawing.Pop();
    }

    private static void DrawRetainedGroupPair(DrawingContext dc, IReadOnlyDictionary<WorldTimePeriod, DrawingGroup> groups, WorldTimePeriod from, WorldTimePeriod to, Rect world, double fromAlpha, double toAlpha)
    {
        if (!groups.TryGetValue(from, out var fromGroup) || !groups.TryGetValue(to, out var toGroup)) return;
        if (from == to)
        {
            dc.DrawDrawing(toGroup);
            return;
        }
        if (fromAlpha > 0) { dc.PushOpacity(fromAlpha); dc.DrawDrawing(fromGroup); dc.Pop(); }
        if (toAlpha > 0) { dc.PushOpacity(toAlpha); dc.DrawDrawing(toGroup); dc.Pop(); }
    }

    private Rect WorldRect()
    {
        const double aspect = 1600d / 900d;
        var width = RenderSize.Width;
        var height = width / aspect;
        if (height > RenderSize.Height) { height = RenderSize.Height; width = height * aspect; }
        return new Rect((RenderSize.Width - width) / 2, (RenderSize.Height - height) / 2, width, height);
    }

    private void DrawLayer(DrawingContext dc, string path, Rect destination, double opacity = 1)
    {
        if (_assets.Load(path) is not ImageSource image) return;
        if (opacity < 1) dc.PushOpacity(opacity);
        dc.DrawImage(image, destination);
        if (opacity < 1) dc.Pop();
    }

    private void BeginPeriodTransition()
    {
        var target = WorldTimePeriod;
        if (_renderPeriod == target) return;
        _transitionFrom = _renderPeriod;
        _renderPeriod = target;
        _periodTransitionRemaining = UsePeriodLayers && !ReducedMotion && IsLoaded && IsActive ? .35 : 0;
    }

    private string? ResolveLayer(string? basePath, WorldTimePeriod period, Func<WorldPeriodLayerSet, string?> selector)
    {
        if (string.IsNullOrWhiteSpace(basePath) || !UsePeriodLayers) return basePath;
        if (!Definition.Layers.Periods.TryGetValue(period, out var periodSet)) return basePath;
        var candidate = selector(periodSet);
        return !string.IsNullOrWhiteSpace(candidate) && _assets.Load(candidate) is not null ? candidate : basePath;
    }

    private void DrawPeriodLayer(DrawingContext dc, string? basePath, WorldTimePeriod from, WorldTimePeriod to, Func<WorldPeriodLayerSet, string?> selector, Rect destination, double fromAlpha, double toAlpha, double opacity = 1, Func<string, double>? pathOpacity = null)
    {
        var fromPath = ResolveLayer(basePath, from, selector);
        var toPath = ResolveLayer(basePath, to, selector);
        if (fromPath == toPath || from == to)
        {
            if (toPath is not null) DrawLayer(dc, toPath, destination, opacity * (pathOpacity?.Invoke(toPath) ?? 1));
            return;
        }
        if (fromPath is not null && fromAlpha > 0) DrawLayer(dc, fromPath, destination, opacity * fromAlpha * (pathOpacity?.Invoke(fromPath) ?? 1));
        if (toPath is not null && toAlpha > 0) DrawLayer(dc, toPath, destination, opacity * toAlpha * (pathOpacity?.Invoke(toPath) ?? 1));
    }

    private double LegacyAtmosphereOpacity(string path)
    {
        if ((Theme == JarTheme.Ocean || Theme == JarTheme.Forest) && !string.Equals(path, Definition.Layers.Atmosphere, StringComparison.OrdinalIgnoreCase)) return 1;
        return Theme switch
        {
            JarTheme.Ocean => .22,
            JarTheme.Forest => .18,
            _ => 1
        };
    }

    private bool HasPeriodBackground(WorldTimePeriod period)
    {
        if (!UsePeriodLayers || !Definition.Layers.Periods.TryGetValue(period, out var layerSet) || string.IsNullOrWhiteSpace(layerSet.Back)) return false;
        return _assets.Load(layerSet.Back) is not null;
    }

    private IReadOnlyCollection<string> ActiveAssetPaths()
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            AssetCatalog.JarGlass, AssetCatalog.MemoryRainGlow, AssetCatalog.PetalSheet, AssetCatalog.FireflySheet,
            Definition.Spirit.BaseSheet, Definition.Spirit.ActionSheet, Definition.Capsules.SealedPath, Definition.Capsules.OpenPath,
            Definition.Layers.Back, Definition.Layers.Ground, Definition.Layers.Reflections
        };
        foreach (var path in new[] { Definition.Layers.Atmosphere, Definition.Layers.Water, Definition.Layers.PondWater, Definition.Layers.Midground, Definition.Layers.Foreground })
            if (!string.IsNullOrWhiteSpace(path)) paths.Add(path);
        foreach (var period in new[] { WorldTimePeriod, _transitionFrom })
            if (Definition.Layers.Periods.TryGetValue(period, out var layerSet))
                foreach (var path in new[] { layerSet.Back, layerSet.Ground, layerSet.Water, layerSet.PondWater, layerSet.Midground, layerSet.Foreground, layerSet.Atmosphere, layerSet.Reflections })
                    if (!string.IsNullOrWhiteSpace(path)) paths.Add(path);
        return paths;
    }

    private void DrawPeriodOverlay(DrawingContext dc, Rect world, bool periodBackgroundAvailable)
    {
        if (Theme != JarTheme.Sakura || !UsePeriodLayers || periodBackgroundAvailable) return;
        var path = WorldTimePeriod switch
        {
            WorldTimePeriod.Morning => AssetCatalog.SakuraMorningOverlay,
            WorldTimePeriod.Afternoon => AssetCatalog.SakuraAfternoonOverlay,
            WorldTimePeriod.Evening => AssetCatalog.SakuraEveningOverlay,
            _ => AssetCatalog.SakuraNightOverlay
        };
        if (_assets.Load(path) is ImageSource image)
        {
            dc.PushOpacity(.24);
            dc.DrawImage(image, world);
            dc.Pop();
        }
    }

    private void DrawCapsule(DrawingContext dc, Rect world, double pixelScale, TimeCapsule capsule)
    {
        if (capsule.WorldX is < 0 or > 1 || capsule.WorldY is < 0 or > 1) return;
        var path = capsule.OpenedAtUtc is not null ? Definition.Capsules.OpenPath : Definition.Capsules.SealedPath;
        if (_assets.Load(path) is not BitmapSource image) return;
        var anchor = new Point(world.Left + capsule.WorldX * world.Width, world.Top + capsule.WorldY * world.Height);
        var width = image.PixelWidth * pixelScale;
        var height = image.PixelHeight * pixelScale;
        var bounds = new Rect(anchor.X - width * .50, anchor.Y - height * .92, width, height);
        if (ReferenceEquals(capsule, _hoveredCapsule))
        {
            dc.PushOpacity(.22);
            dc.DrawImage(image, new Rect(bounds.Left - width * .10, bounds.Top - height * .08, width * 1.20, height * 1.16));
            dc.Pop();
        }
        dc.DrawImage(image, bounds);
        if (_rebuildingHitRegions) _capsuleHitRegions.Add((bounds, capsule));
    }

    private void DrawSprite(DrawingContext dc, string path, SpriteSheetAnimator animator, Point anchor, double scale, double anchorX, double anchorY)
    {
        DrawSpriteFrame(dc, path, animator, animator.FrameAt(_elapsed), anchor, scale, anchorX, anchorY, null);
    }

    private void DrawFullSpriteFrame(DrawingContext dc, string path, SpriteSheetAnimator animator, int frameNumber, Rect destination)
    {
        if (_assets.Load(path) is not BitmapSource sheet) return;
        var frame = animator.SourceRect(frameNumber);
        if (!_frameCache.TryGetValue((path, frameNumber), out var crop))
        {
            crop = new CroppedBitmap(sheet, frame); crop.Freeze(); _frameCache[(path, frameNumber)] = crop;
        }
        dc.DrawImage(crop, destination);
    }

    private void DrawSpriteFrame(DrawingContext dc, string path, SpriteSheetAnimator animator, int frameNumber, Point anchor, double scale, double anchorX, double anchorY, Memory? memory)
    {
        if (_assets.Load(path) is not BitmapSource sheet) return;
        var frame = animator.SourceRect(frameNumber);
        if (!_frameCache.TryGetValue((path, frameNumber), out var crop))
        {
            crop = new CroppedBitmap(sheet, frame); crop.Freeze(); _frameCache[(path, frameNumber)] = crop;
        }
        var width = frame.Width * scale;
        var height = frame.Height * scale;
        var bounds = new Rect(anchor.X - width * anchorX, anchor.Y - height * anchorY, width, height);
        if (memory is not null && ReferenceEquals(memory, _hoveredMemory))
        {
            dc.PushOpacity(0.22); dc.DrawImage(crop, new Rect(bounds.Left - width * .08, bounds.Top - height * .08, width * 1.16, height * 1.16)); dc.Pop();
        }
        dc.DrawImage(crop, bounds);
    }

    private void DrawRabbit(DrawingContext dc, Rect world, double pixelScale)
    {
        var spirit = _spiritController;
        if (spirit is null) return;
        var frame = spirit.Frame;
        var usesActionSheet = spirit.Activity is SpiritActivity.Happy or SpiritActivity.Celebrate or SpiritActivity.Sleep or SpiritActivity.Explore;
        var spiritPath = usesActionSheet ? Definition.Spirit.ActionSheet : Definition.Spirit.BaseSheet;
        if (!_themeAnimators.TryGetValue(spiritPath, out var animator))
        {
            animator = new SpriteSheetAnimator(new(spiritPath, Definition.Spirit.FrameWidth, Definition.Spirit.FrameHeight, Definition.Spirit.FrameCount, Definition.Spirit.FramesPerSecond));
            _themeAnimators[spiritPath] = animator;
        }
        if (_assets.Load(spiritPath) is not BitmapSource sheet) return;
        var source = animator.SourceRect(frame);
        if (!_frameCache.TryGetValue((spiritPath, frame), out var crop))
        {
            crop = new CroppedBitmap(sheet, source); crop.Freeze(); _frameCache[(spiritPath, frame)] = crop;
        }
        var anchor = new Point(world.Left + world.Width * spirit.Position.X, world.Top + world.Height * spirit.Position.Y);
        var width = source.Width * 1.05 * Definition.Spirit.DisplayScale * pixelScale;
        var height = source.Height * 1.05 * Definition.Spirit.DisplayScale * pixelScale;
        _spiritBounds = new Rect(anchor.X - width * Definition.Spirit.AnchorX, anchor.Y - height * Definition.Spirit.AnchorY, width, height);
        if (Theme == JarTheme.Ocean)
        {
            DrawOceanFocusGlow(dc, _spiritBounds, Color.FromArgb(105, 100, 232, 221), 1.15);
            dc.PushOpacity(.62);
            dc.DrawImage(crop, new Rect(_spiritBounds.Left + pixelScale * 2, _spiritBounds.Top + pixelScale * 2, width, height));
            dc.Pop();
        }
        if (spirit.FacingLeft)
        {
            dc.PushTransform(new ScaleTransform(-1, 1, anchor.X, anchor.Y));
            dc.DrawImage(crop, _spiritBounds);
            dc.Pop();
        }
        else dc.DrawImage(crop, _spiritBounds);
    }

    private void DrawAmbientSprites(DrawingContext dc, Rect world, double pixelScale)
    {
        if (Theme != JarTheme.Sakura)
        {
            DrawConfiguredEnvironment(dc, world, pixelScale);
            return;
        }
        var seconds = _elapsed.TotalSeconds;
        var petals = new[] { (0.25, 0.27, 0.0), (0.35, 0.22, 0.9), (0.43, 0.32, 1.7), (0.55, 0.25, 2.4), (0.66, 0.34, 3.1), (0.74, 0.24, 4.0) };
        foreach (var (x, y, phase) in petals)
        {
            var drift = Math.Sin(seconds * .34 + phase) * .018;
            var fall = (seconds * .018 + phase * .03) % .09;
            DrawSpriteFrame(dc, AssetCatalog.PetalSheet, _petals, (int)((seconds * 10 + phase * 4) % 8), new Point(world.Left + world.Width * (x + drift), world.Top + world.Height * (y + fall)), .27 * pixelScale, .50, .50, null);
        }
        var fireflies = new[] { (0.64, 0.30, 0.0), (0.72, 0.39, 1.8), (0.80, 0.28, 3.2), (0.58, 0.40, 4.7) };
        foreach (var (x, y, phase) in fireflies)
        {
            var fx = x + Math.Sin(seconds * .22 + phase) * .025;
            var fy = y + Math.Cos(seconds * .29 + phase) * .018;
            DrawSpriteFrame(dc, AssetCatalog.FireflySheet, _fireflies, (int)((seconds * 8 + phase * 3) % 6), new Point(world.Left + world.Width * fx, world.Top + world.Height * fy), .18 * pixelScale, .50, .50, null);
        }
    }

    private void DrawConfiguredEnvironment(DrawingContext dc, Rect world, double pixelScale)
    {
        var environment = Definition.Environment;
        if (environment.PrimarySheet is { } primary && _assets.Load(primary) is not null)
        {
            if (!_themeAnimators.TryGetValue(primary, out var animator))
            {
                animator = new SpriteSheetAnimator(new(primary, environment.FrameWidth, environment.FrameHeight, environment.FrameCount, environment.FramesPerSecond));
                _themeAnimators[primary] = animator;
            }
            foreach (var point in Definition.Placement.AirPoints.Take(4))
                DrawSpriteFrame(dc, primary, animator, animator.FrameAt(_elapsed), new Point(world.Left + point.X * world.Width, world.Top + point.Y * world.Height), .30 * pixelScale, .50, .50, null);
        }
        if (environment.SecondarySheet is { } secondary && _assets.Load(secondary) is not null)
        {
            if (!_themeAnimators.TryGetValue(secondary, out var animator))
            {
                animator = new SpriteSheetAnimator(new(secondary, environment.SecondaryFrameWidth, environment.SecondaryFrameHeight, environment.SecondaryFrameCount, environment.SecondaryFramesPerSecond));
                _themeAnimators[secondary] = animator;
            }
            var point = Definition.Placement.AirPoints[0];
            DrawSpriteFrame(dc, secondary, animator, animator.FrameAt(_elapsed), new Point(world.Left + point.X * world.Width, world.Top + point.Y * world.Height), .34 * pixelScale, .50, .50, null);
        }
        if (environment.TertiarySheet is { } tertiary && _assets.Load(tertiary) is not null)
        {
            if (!_themeAnimators.TryGetValue(tertiary, out var animator))
            {
                animator = new SpriteSheetAnimator(new(tertiary, environment.TertiaryFrameWidth, environment.TertiaryFrameHeight, environment.TertiaryFrameCount, environment.TertiaryFramesPerSecond));
                _themeAnimators[tertiary] = animator;
            }
            var point = Definition.Placement.AirPoints[2];
            DrawSpriteFrame(dc, tertiary, animator, animator.FrameAt(_elapsed), new Point(world.Left + point.X * world.Width, world.Top + point.Y * world.Height), .40 * pixelScale, .50, .50, null);
        }
    }

    private void PrepareMemoryRenderCache(Rect world, double pixelScale)
    {
        if (!_memoryRenderCacheDirty && _memoryRenderCacheSize == world.Size && _memoryRenderCacheTheme == Theme) return;
        _memoryRenderCache.Clear();
        _memoryRenderCacheSize = world.Size;
        _memoryRenderCacheTheme = Theme;
        _memoryRenderCacheDirty = false;
        _performance?.RecordMemoryCacheRebuild();
        foreach (var memory in Memories)
        {
            if (memory.WorldX is < 0 or > 1 || memory.WorldY is < 0 or > 1) continue;
            var definition = Definition.ObjectFor(memory.Emotion);
            var path = definition.AssetPath;
            if (_assets.Load(path) is not BitmapSource image) continue;
            var anchor = new Point(world.Left + memory.WorldX * world.Width, world.Top + memory.WorldY * world.Height);
            var isPetal = path == AssetCatalog.PetalSheet;
            var isFirefly = path == AssetCatalog.FireflySheet;
            var width = isPetal ? 128 * .25 * pixelScale : isFirefly ? 64 * .46 * pixelScale : definition.Width * definition.DisplayScale * pixelScale;
            var height = isPetal ? 128 * .25 * pixelScale : isFirefly ? 64 * .46 * pixelScale : definition.Height * definition.DisplayScale * pixelScale;
            var bounds = isPetal || isFirefly
                ? new Rect(anchor.X - width / 2, anchor.Y - height / 2, width, height)
                : new Rect(anchor.X - width * definition.AnchorX, anchor.Y - height * definition.AnchorY, width, height);
            Brush? glow = null;
            if (isFirefly)
            {
                glow = new RadialGradientBrush(Color.FromArgb(120, 255, 224, 145), Color.FromArgb(0, 255, 224, 145))
                {
                    MappingMode = BrushMappingMode.Absolute,
                    Center = new Point(bounds.Left + width / 2, bounds.Top + height / 2),
                    GradientOrigin = new Point(bounds.Left + width / 2, bounds.Top + height / 2),
                    RadiusX = width * .95,
                    RadiusY = height * .95
                };
                glow.Freeze();
            }
            else if (Theme == JarTheme.Ocean)
            {
                glow = new RadialGradientBrush(Color.FromArgb(92, 113, 232, 218), Color.FromArgb(0, 113, 232, 218))
                {
                    MappingMode = BrushMappingMode.Absolute,
                    Center = new Point(bounds.Left + width / 2, bounds.Top + height / 2),
                    GradientOrigin = new Point(bounds.Left + width / 2, bounds.Top + height / 2),
                    RadiusX = width * 1.05,
                    RadiusY = height * 1.05
                };
                glow.Freeze();
            }
            _memoryRenderCache[memory.Id] = new MemoryRenderEntry(path, image, bounds, isPetal || isFirefly, isFirefly, glow);
        }
    }

    private void DrawMemoryObject(DrawingContext dc, Rect world, double pixelScale, Memory memory)
    {
        if (!_memoryRenderCache.TryGetValue(memory.Id, out var entry))
        {
            _performance?.RecordMemoryCacheMiss();
            return;
        }
        _performance?.RecordMemoryCacheHit();
        if (entry.IsSprite)
        {
            DrawMemorySprite(dc, entry, entry.IsFirefly ? _fireflies : _petals, memory);
            return;
        }
        var bounds = entry.Bounds;
        if (entry.Glow is not null)
        {
            var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            dc.DrawEllipse(entry.Glow, null, center, bounds.Width * 1.05, bounds.Height * 1.05);
            if (Theme == JarTheme.Ocean)
            {
                dc.PushOpacity(.68);
                dc.DrawImage(entry.Image, new Rect(bounds.Left + pixelScale * 1.5, bounds.Top + pixelScale * 1.5, bounds.Width, bounds.Height));
                dc.Pop();
            }
        }
        if (ReferenceEquals(memory, _hoveredMemory)) { dc.PushOpacity(0.22); dc.DrawImage(entry.Image, new Rect(bounds.Left - bounds.Width * .08, bounds.Top - bounds.Height * .08, bounds.Width * 1.16, bounds.Height * 1.16)); dc.Pop(); }
        dc.DrawImage(entry.Image, bounds);
        if (_rebuildingHitRegions) _hitRegions.Add((bounds, memory));
    }

    private void DrawMemorySprite(DrawingContext dc, MemoryRenderEntry entry, SpriteSheetAnimator animator, Memory memory)
    {
        var frame = animator.SourceRect(0);
        if (!_frameCache.TryGetValue((entry.Path, 0), out var crop)) { crop = new CroppedBitmap(entry.Image, frame); crop.Freeze(); _frameCache[(entry.Path, 0)] = crop; }
        var bounds = entry.Bounds;
        if (entry.Glow is not null)
        {
            var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            dc.DrawEllipse(entry.Glow, null, center, bounds.Width * .95, bounds.Height * .95);
            dc.PushOpacity(.32);
            dc.DrawImage(crop, new Rect(bounds.Left - bounds.Width * .20, bounds.Top - bounds.Height * .20, bounds.Width * 1.40, bounds.Height * 1.40));
            dc.Pop();
        }
        if (ReferenceEquals(memory, _hoveredMemory)) { dc.PushOpacity(0.22); dc.DrawImage(crop, new Rect(bounds.Left - bounds.Width * .08, bounds.Top - bounds.Height * .08, bounds.Width * 1.16, bounds.Height * 1.16)); dc.Pop(); }
        dc.DrawImage(crop, bounds);
        if (_rebuildingHitRegions) _hitRegions.Add((bounds, memory));
    }

    private static void DrawOceanFocusGlow(DrawingContext dc, Rect bounds, Color color, double radiusMultiplier)
    {
        var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        var glow = new RadialGradientBrush(color, Color.FromArgb(0, color.R, color.G, color.B))
        {
            MappingMode = BrushMappingMode.Absolute,
            Center = center,
            GradientOrigin = center,
            RadiusX = bounds.Width * radiusMultiplier,
            RadiusY = bounds.Height * radiusMultiplier
        };
        glow.Freeze();
        dc.DrawEllipse(glow, null, center, bounds.Width * radiusMultiplier, bounds.Height * radiusMultiplier);
    }

    private void OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_draggedMemory is not null && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            var world = WorldRect();
            var point = e.GetPosition(this);
            var x = Math.Clamp((point.X - world.Left) / world.Width, 0.06, 0.94);
            var y = Math.Clamp((point.Y - world.Top) / world.Height, 0.14, 0.93);
            if (MemoryJar.Services.MemoryRepository.IsValidPosition(_draggedMemory, Memories.Where(item => item.Id != _draggedMemory.Id), x, y))
            {
                _draggedMemory.WorldX = x;
                _draggedMemory.WorldY = y;
                _hitRegionsDirty = true;
                _memoryRenderCacheDirty = true;
                InvalidateVisual();
            }
            return;
        }
        if (_spiritBounds.Contains(e.GetPosition(this)))
        {
            Cursor = System.Windows.Input.Cursors.Hand;
            return;
        }
        var current = HitTestMemory(e.GetPosition(this));
        var currentCapsule = HitTestCapsule(e.GetPosition(this));
        if (ReferenceEquals(current, _hoveredMemory) && ReferenceEquals(currentCapsule, _hoveredCapsule)) return;
        _hoveredMemory = current;
        _hoveredCapsule = currentCapsule;
        MemoryHovered?.Invoke(this, new MemoryInteractionEventArgs(current));
        CapsuleHovered?.Invoke(this, new CapsuleInteractionEventArgs(currentCapsule));
        InvalidateVisual();
        Cursor = current is not null || currentCapsule is not null ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow;
    }

    private void OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_spiritBounds.Contains(e.GetPosition(this)))
        {
            SpiritClicked?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            return;
        }
        var memory = HitTestMemory(e.GetPosition(this));
        var capsule = HitTestCapsule(e.GetPosition(this));
        if (memory is null && capsule is null) return;
        if (capsule is not null && memory is null)
        {
            CapsuleClicked?.Invoke(this, new CapsuleInteractionEventArgs(capsule));
            e.Handled = true;
            return;
        }
        if (memory is null) return;
        _draggedMemory = memory;
        _dragStart = e.GetPosition(this);
        _dragOriginal = new Point(memory.WorldX, memory.WorldY);
        CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_draggedMemory is null) return;
        var memory = _draggedMemory;
        ReleaseMouseCapture();
        _draggedMemory = null;
        var point = e.GetPosition(this);
        var moved = Math.Abs(point.X - _dragStart.X) > 5 || Math.Abs(point.Y - _dragStart.Y) > 5;
        if (moved)
        {
            if (!MemoryJar.Services.MemoryRepository.IsValidPosition(memory, Memories.Where(item => item.Id != memory.Id)))
            {
                memory.WorldX = _dragOriginal.X;
                memory.WorldY = _dragOriginal.Y;
            }
            else
            {
                MemoryMoved?.Invoke(this, new MemoryMovedEventArgs(memory, _dragOriginal.X, _dragOriginal.Y));
            }
        }
        else MemoryClicked?.Invoke(this, new MemoryInteractionEventArgs(memory));
        InvalidateVisual();
        e.Handled = true;
    }

    private Memory? HitTestMemory(Point point) => _hitRegions.LastOrDefault(region => region.Bounds.Contains(point)).Memory;
    private TimeCapsule? HitTestCapsule(Point point) => _capsuleHitRegions.LastOrDefault(region => region.Bounds.Contains(point)).Capsule;

    public void TriggerSpiritReaction(SpiritActivity activity)
    {
        _spiritController?.Trigger(activity);
        InvalidateVisual();
    }

    private sealed record MemoryRenderEntry(string Path, BitmapSource Image, Rect Bounds, bool IsSprite, bool IsFirefly, Brush? Glow);
}

public sealed class MemoryInteractionEventArgs(Memory? memory) : EventArgs
{
    public Memory? Memory { get; } = memory;
}

public sealed class MemoryMovedEventArgs(Memory memory, double originalX, double originalY) : EventArgs
{
    public Memory Memory { get; } = memory;
    public double OriginalX { get; } = originalX;
    public double OriginalY { get; } = originalY;
}

public sealed class CapsuleInteractionEventArgs(TimeCapsule? capsule) : EventArgs
{
    public TimeCapsule? Capsule { get; } = capsule;
}

using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.IO;
using MemoryJar.Models;
using MemoryJar.Worlds;

namespace MemoryJar.Services;

/// <summary>Offline, fail-silent audio coordinator. MediaPlayer resources are loaded only when a configured asset exists.</summary>
public sealed class AudioService : IDisposable
{
    private readonly MediaPlayer _music = new();
    private readonly MediaPlayer _ambient = new();
    private readonly List<MediaPlayer> _effects = [];
    private readonly string _resourceAssemblyName = "MemoryJar";
    private WorldThemeDefinition? _activeTheme;
    private AppSettings? _settings;
    private bool _pausedForMinimize;
    private bool _disposed;
    private DispatcherTimer? _fadeTimer;
    private WorldThemeDefinition? _fadeTargetTheme;
    private int _fadeStep;
    private double _fadeMusicVolume;
    private double _fadeAmbientVolume;

    public AudioService()
    {
        _music.MediaEnded += (_, _) => Loop(_music);
        _ambient.MediaEnded += (_, _) => Loop(_ambient);
        _music.MediaFailed += (_, _) => Stop(_music);
        _ambient.MediaFailed += (_, _) => Stop(_ambient);
    }

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        _music.Volume = Effective(settings.MasterVolume, settings.MusicVolume, settings.GlobalMute);
        _ambient.Volume = Effective(settings.MasterVolume, settings.AmbientVolume, settings.GlobalMute);
        foreach (var effect in _effects)
            effect.Volume = Effective(settings.MasterVolume, settings.EffectsVolume, settings.GlobalMute);
    }

    public void SwitchTheme(WorldThemeDefinition theme, AppSettings settings)
    {
        if (_disposed) return;
        ApplySettings(settings);
        if (_activeTheme?.Theme == theme.Theme) return;
        if (_music.Source is null && _ambient.Source is null)
        {
            _activeTheme = theme;
            OpenLoop(_music, theme.Audio?.BackgroundMusicPath, settings.MusicVolume);
            OpenLoop(_ambient, theme.Audio?.AmbientPath, settings.AmbientVolume);
            return;
        }
        _fadeTargetTheme = theme;
        _fadeStep = 0;
        _fadeMusicVolume = Effective(settings.MasterVolume, settings.MusicVolume, settings.GlobalMute);
        _fadeAmbientVolume = Effective(settings.MasterVolume, settings.AmbientVolume, settings.GlobalMute);
        _fadeTimer ??= new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(30) };
        _fadeTimer.Stop();
        _fadeTimer.Tick -= FadeTick;
        _fadeTimer.Tick += FadeTick;
        _fadeTimer.Start();
    }

    public void PlayEffect(string? relativePath, AppSettings settings)
    {
        if (_disposed || string.IsNullOrWhiteSpace(relativePath)) return;
        ApplySettings(settings);
        var uri = Resolve(relativePath);
        if (uri is null || settings.GlobalMute || settings.EffectsVolume <= 0 || settings.MasterVolume <= 0) return;
        var player = _effects.FirstOrDefault(item => item.Source is null);
        if (player is null && _effects.Count < 4)
        {
            player = new MediaPlayer();
            _effects.Add(player);
        }
        if (player is null) return;
        Stop(player);
        player.MediaEnded -= EffectEnded;
        player.MediaFailed -= EffectFailed;
        player.MediaEnded += EffectEnded;
        player.MediaFailed += EffectFailed;
        player.Volume = Effective(settings.MasterVolume, settings.EffectsVolume, settings.GlobalMute);
        try { player.Open(uri); player.Play(); }
        catch (InvalidOperationException) { Stop(player); }
    }

    public void PlaySpiritSound(WorldThemeDefinition theme, AppSettings settings) => PlayEffect(theme.Audio?.SpiritSoundPath, settings);

    public void SetMinimized(bool minimized, AppSettings settings)
    {
        _settings = settings;
        if (!settings.PauseAudioWhenMinimized) return;
        _pausedForMinimize = minimized;
        if (minimized)
        {
            _music.Pause();
            _ambient.Pause();
            foreach (var effect in _effects) effect.Pause();
        }
        else if (!settings.GlobalMute)
        {
            _music.Play();
            _ambient.Play();
        }
    }

    private void OpenLoop(MediaPlayer player, string? relativePath, double channelVolume)
    {
        if (_settings is null || _settings.GlobalMute || channelVolume <= 0 || _settings.MasterVolume <= 0) return;
        var uri = Resolve(relativePath);
        if (uri is null) return;
        try
        {
            player.Volume = Effective(_settings.MasterVolume, channelVolume, _settings.GlobalMute);
            player.Open(uri);
            if (!_pausedForMinimize) player.Play();
        }
        catch (InvalidOperationException) { Stop(player); }
    }

    private void FadeTick(object? sender, EventArgs e)
    {
        if (_fadeTargetTheme is null || _settings is null || _fadeTimer is null) return;
        _fadeStep++;
        if (_fadeStep <= 6)
        {
            var factor = 1d - _fadeStep / 6d;
            _music.Volume = _fadeMusicVolume * factor;
            _ambient.Volume = _fadeAmbientVolume * factor;
            return;
        }
        if (_fadeStep == 7)
        {
            Stop(_music);
            Stop(_ambient);
            _activeTheme = _fadeTargetTheme;
            OpenLoop(_music, _activeTheme.Audio?.BackgroundMusicPath, _settings.MusicVolume);
            OpenLoop(_ambient, _activeTheme.Audio?.AmbientPath, _settings.AmbientVolume);
            _music.Volume = 0;
            _ambient.Volume = 0;
            return;
        }
        var inFactor = Math.Min(1, (_fadeStep - 7) / 5d);
        _music.Volume = _fadeMusicVolume * inFactor;
        _ambient.Volume = _fadeAmbientVolume * inFactor;
        if (_fadeStep >= 12)
        {
            _fadeTimer.Stop();
            _fadeTargetTheme = null;
        }
    }

    private Uri? Resolve(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        var path = relativePath.Replace('\\', '/').TrimStart('/');
        var uri = new Uri($"pack://application:,,,/{_resourceAssemblyName};component/Assets/{path}", UriKind.Absolute);
        try { return Application.GetResourceStream(uri) is null ? null : uri; }
        catch (IOException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    private static double Effective(double master, double channel, bool muted) => muted ? 0 : Math.Clamp(master, 0, 1) * Math.Clamp(channel, 0, 1);
    private static void Loop(MediaPlayer player) { try { player.Position = TimeSpan.Zero; player.Play(); } catch (InvalidOperationException) { } }
    private static void Stop(MediaPlayer player) { try { player.Stop(); player.Close(); } catch (InvalidOperationException) { } }
    private void EffectEnded(object? sender, EventArgs e) { if (sender is MediaPlayer player) { player.MediaEnded -= EffectEnded; player.MediaFailed -= EffectFailed; Stop(player); } }
    private void EffectFailed(object? sender, ExceptionEventArgs e) { if (sender is MediaPlayer player) { player.MediaEnded -= EffectEnded; player.MediaFailed -= EffectFailed; Stop(player); } }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _fadeTimer?.Stop();
        Stop(_music);
        Stop(_ambient);
        foreach (var effect in _effects) Stop(effect);
        _effects.Clear();
    }
}

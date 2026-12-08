using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows;
using System.Windows.Media.Imaging;
using MemoryJar.Models;
using MemoryJar.Services;
using MemoryJar.Worlds;

namespace MemoryJar.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly AppServices _services;
    private readonly Dictionary<Guid, MemorySearchEntry> _memorySearchIndex = [];
    private string _activeSection = "Memory Room";
    private Jar? _currentJar;
    private Memory? _selectedMemory;
    private Memory? _pendingDelete;
    private string _searchText = string.Empty;
    private string _selectedEmotionFilter = "All emotions";
    private bool _sortDescending = true;
    private bool _isEditorOpen;
    private bool _isDetailOpen;
    private bool _isDeleteConfirmOpen;
    private bool _isCancelConfirmOpen;
    private bool _isJarEditorOpen;
    private bool _isSpiritProfileOpen;
    private bool _isCapsuleEditorOpen;
    private bool _isCapsuleDetailOpen;
    private bool _isMemoryRainOpen;
    private bool _isSettingsOpen;
    private int _currentShelfPage;
    private string _jarNameDraft = string.Empty;
    private JarTheme _jarThemeDraft = JarTheme.Sakura;
    private Memory? _hoveredMemory;
    private TimeCapsule? _selectedCapsule;
    private Memory? _memoryRainCandidate;
    private string _memoryRainNotice = string.Empty;
    private Guid _capsuleJarId;
    private string _capsuleTitleDraft = string.Empty;
    private string _capsuleContentDraft = string.Empty;
    private DateTime _capsuleUnlockDateDraft = DateTime.Today.AddDays(30);
    private string? _capsulePhotoDraft;
    private WorldTimePeriod _lastWorldTimePeriod;
    private CancellationTokenSource? _settingsSaveCts;
    private CancellationTokenSource? _photoLoadCts;
    private BitmapSource? _selectedMemoryPhoto;
    private string _backupStatus = "No backup created yet.";
    private string _backupHistoryText = "No managed backups found.";
    private string _persistentDataSizeText = "Calculating…";

    public ObservableCollection<JarShelfItem> Jars { get; } = [];
    public ObservableCollection<JarShelfItem> VisibleJars { get; } = [];
    public ObservableCollection<Memory> CurrentMemories { get; } = [];
    public ObservableCollection<TimeCapsule> CurrentCapsules { get; } = [];
    public ObservableCollection<MemoryListItem> VisibleMemories { get; } = [];
    public ObservableCollection<TimeCapsule> Capsules { get; } = [];
    public IReadOnlyList<string> EmotionFilters { get; } = ["All emotions", "Happiness", "Love", "Peace", "Sadness", "Hope", "Gratitude", "Neutral"];
    public MemoryDraftViewModel Editor { get; } = new();

    public string ActiveSection { get => _activeSection; private set { _activeSection = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsRoomActive)); OnPropertyChanged(nameof(IsSakuraActive)); OnPropertyChanged(nameof(IsCapsulesActive)); } }
    public bool IsRoomActive => ActiveSection == "Memory Room";
    public bool IsSakuraActive => ActiveSection == "Sakura Jar";
    public bool IsCapsulesActive => ActiveSection == "Time Capsules";
    public Jar? CurrentJar { get => _currentJar; private set { _currentJar = value; OnPropertyChanged(); OnPropertyChanged(nameof(CurrentJarName)); OnPropertyChanged(nameof(CurrentJarTheme)); OnPropertyChanged(nameof(CurrentThemeDisplayName)); OnPropertyChanged(nameof(CurrentThemeDescription)); OnPropertyChanged(nameof(CurrentWorldEmptyState)); OnPropertyChanged(nameof(CurrentSpirit)); OnPropertyChanged(nameof(SpiritNameDraft)); OnPropertyChanged(nameof(SpiritPersonalityDraft)); OnPropertyChanged(nameof(SpiritActivityText)); OnPropertyChanged(nameof(BondText)); } }
    public MemorySpirit? CurrentSpirit => CurrentJar?.Spirit;
    public string CurrentJarName => CurrentJar?.Name ?? "Sakura Garden";
    public JarTheme CurrentJarTheme => CurrentJar?.Theme ?? JarTheme.Sakura;
    public string CurrentThemeDisplayName => WorldThemeRegistry.Get(CurrentJarTheme).DisplayName;
    public string CurrentThemeDescription => WorldThemeRegistry.Get(CurrentJarTheme).Description;
    public string CurrentWorldEmptyState => WorldThemeRegistry.Get(CurrentJarTheme).EmptyStateMessage;
    public Memory? SelectedMemory { get => _selectedMemory; private set { _selectedMemory = value; OnPropertyChanged(); OnPropertyChanged(nameof(SelectedMemoryPhotoPath)); OnPropertyChanged(nameof(SelectedMemoryTags)); _ = LoadSelectedMemoryPhotoAsync(value); } }
    public Memory? PendingDelete { get => _pendingDelete; private set { _pendingDelete = value; OnPropertyChanged(); } }
    public string SearchText { get => _searchText; set { _searchText = value; OnPropertyChanged(); RefreshVisibleMemories(); } }
    public string SelectedEmotionFilter { get => _selectedEmotionFilter; set { _selectedEmotionFilter = value; OnPropertyChanged(); RefreshVisibleMemories(); } }
    public bool SortDescending { get => _sortDescending; private set { _sortDescending = value; OnPropertyChanged(); OnPropertyChanged(nameof(SortLabel)); } }
    public string SortLabel => SortDescending ? "Newest first" : "Oldest first";
    public bool IsEditorOpen { get => _isEditorOpen; private set { _isEditorOpen = value; OnPropertyChanged(); } }
    public bool IsDetailOpen { get => _isDetailOpen; private set { _isDetailOpen = value; OnPropertyChanged(); } }
    public bool IsDeleteConfirmOpen { get => _isDeleteConfirmOpen; private set { _isDeleteConfirmOpen = value; OnPropertyChanged(); } }
    public bool IsCancelConfirmOpen { get => _isCancelConfirmOpen; private set { _isCancelConfirmOpen = value; OnPropertyChanged(); } }
    public bool IsJarEditorOpen { get => _isJarEditorOpen; private set { _isJarEditorOpen = value; OnPropertyChanged(); } }
    public bool IsSpiritProfileOpen { get => _isSpiritProfileOpen; private set { _isSpiritProfileOpen = value; OnPropertyChanged(); } }
    public bool IsCapsuleEditorOpen { get => _isCapsuleEditorOpen; private set { _isCapsuleEditorOpen = value; OnPropertyChanged(); } }
    public bool IsCapsuleDetailOpen { get => _isCapsuleDetailOpen; private set { _isCapsuleDetailOpen = value; OnPropertyChanged(); } }
    public bool IsMemoryRainOpen { get => _isMemoryRainOpen; private set { _isMemoryRainOpen = value; OnPropertyChanged(); } }
    public bool IsSettingsOpen { get => _isSettingsOpen; private set { _isSettingsOpen = value; OnPropertyChanged(); } }
    public int CurrentShelfPage { get => _currentShelfPage; private set { _currentShelfPage = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShelfPageLabel)); OnPropertyChanged(nameof(HasPreviousShelfPage)); OnPropertyChanged(nameof(HasNextShelfPage)); RefreshVisibleJars(); } }
    public string ShelfPageLabel => $"Shelf {CurrentShelfPage + 1}";
    public string JarNameDraft { get => _jarNameDraft; set { _jarNameDraft = value; OnPropertyChanged(); } }
    public JarTheme JarThemeDraft { get => _jarThemeDraft; private set { _jarThemeDraft = value; OnPropertyChanged(); } }
    public IReadOnlyList<WorldThemeDefinition> ThemeOptions { get; } = WorldThemeRegistry.Supported;
    public bool HasPreviousShelfPage => CurrentShelfPage > 0;
    public bool HasNextShelfPage => Jars.Any(jar => jar.Page > CurrentShelfPage);
    public Memory? HoveredMemory { get => _hoveredMemory; private set { _hoveredMemory = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsMemoryHoverVisible)); OnPropertyChanged(nameof(HoveredMemoryTitle)); OnPropertyChanged(nameof(HoveredMemoryDate)); } }
    public bool IsMemoryHoverVisible => HoveredMemory is not null;
    public string HoveredMemoryTitle => HoveredMemory?.Title ?? string.Empty;
    public string HoveredMemoryDate => HoveredMemory?.EventDate.ToString("d MMM yyyy") ?? string.Empty;
    public BitmapSource? SelectedMemoryPhotoPath => _selectedMemoryPhoto;
    public BitmapSource? SelectedMemoryPhoto => _selectedMemoryPhoto;
    public string SelectedMemoryTags => SelectedMemory?.TagsLabel ?? "No tags";
    public bool HasJars => Jars.Count > 0;
    public bool IsEmpty => !HasJars;
    public bool HasVisibleMemories => VisibleMemories.Count > 0;
    public bool IsMemoryListEmpty => !HasVisibleMemories;
    public string JarSummary => Jars.Count == 0 ? "Your first little world is waiting" : $"{Jars.Count} little world{(Jars.Count == 1 ? "" : "s")} growing here";
    public string GrowthText => CurrentMemories.Count == 0 ? CurrentWorldEmptyState : $"{CurrentMemories.Count} {(CurrentMemories.Count == 1 ? "memory" : "memories")} · world growth {Math.Min(100, CurrentMemories.Count * 12)}%";
    public string SpiritNameDraft { get => CurrentSpirit?.Name ?? WorldThemeRegistry.Get(CurrentJar?.Theme ?? JarTheme.Sakura).Spirit.DefaultName; set { if (CurrentSpirit is not null) { CurrentSpirit.Name = value; OnPropertyChanged(); } } }
    public SpiritPersonality SpiritPersonalityDraft { get => CurrentSpirit?.Personality ?? SpiritPersonality.Gentle; set { if (CurrentSpirit is not null) { CurrentSpirit.Personality = value; OnPropertyChanged(); } } }
    public string SpiritActivityText => CurrentSpirit?.CurrentActivity.ToString() ?? "Idle";
    public string BondText => CurrentSpirit is null ? "Bond level 1" : $"Bond level {CurrentSpirit.BondLevel} · {CurrentSpirit.BondExperience}/{CurrentSpirit.BondExperienceForNextLevel} bond";
    public string SpiritSpeciesText => CurrentSpirit?.Species.ToString() ?? "Rabbit";
    public string SpiritStatsText => CurrentSpirit is null ? "0 interactions · 0 memories celebrated" : $"{CurrentSpirit.InteractionCount} interactions · {CurrentSpirit.MemoriesCelebrated} memories celebrated";
    public IReadOnlyList<SpiritPersonality> SpiritPersonalities { get; } = Enum.GetValues<SpiritPersonality>();
    public TimeCapsule? SelectedCapsule { get => _selectedCapsule; private set { _selectedCapsule = value; OnPropertyChanged(); OnPropertyChanged(nameof(SelectedCapsuleContent)); } }
    public Memory? MemoryRainCandidate { get => _memoryRainCandidate; private set { _memoryRainCandidate = value; OnPropertyChanged(); } }
    public string MemoryRainNotice { get => _memoryRainNotice; private set { _memoryRainNotice = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasMemoryRainNotice)); } }
    public bool HasMemoryRainNotice => !string.IsNullOrWhiteSpace(MemoryRainNotice);
    public string SelectedCapsuleContent => SelectedCapsule?.IsUnlocked == true || SelectedCapsule?.OpenedAtUtc is not null ? SelectedCapsule.Content : "This capsule is sealed until its unlock date.";
    public string CapsuleTitleDraft { get => _capsuleTitleDraft; set { _capsuleTitleDraft = value; OnPropertyChanged(); } }
    public string CapsuleContentDraft { get => _capsuleContentDraft; set { _capsuleContentDraft = value; OnPropertyChanged(); } }
    public DateTime CapsuleUnlockDateDraft { get => _capsuleUnlockDateDraft; set { _capsuleUnlockDateDraft = value; OnPropertyChanged(); } }
    public string? CapsulePhotoDraft => _capsulePhotoDraft;
    public IReadOnlyList<WorldTimeMode> WorldTimeModes { get; } = Enum.GetValues<WorldTimeMode>();
    public IReadOnlyList<WorldTimePeriod> WorldTimePeriods { get; } = Enum.GetValues<WorldTimePeriod>();
    public bool EnableAutomaticMemoryRainSetting { get => _services.Settings.EnableAutomaticMemoryRain; set { _services.Settings.EnableAutomaticMemoryRain = value; OnPropertyChanged(); } }
    public WorldTimeMode WorldTimeModeSetting { get => _services.Settings.WorldTimeMode; set { _services.Settings.WorldTimeMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(WorldPeriodText)); OnPropertyChanged(nameof(IsWorldTimeVisualsEnabled)); OnPropertyChanged(nameof(CurrentWorldTimePeriod)); RefreshWorldTime(); } }
    public WorldTimePeriod FixedWorldTimePeriodSetting { get => _services.Settings.FixedWorldTimePeriod; set { _services.Settings.FixedWorldTimePeriod = value; OnPropertyChanged(); OnPropertyChanged(nameof(WorldPeriodText)); OnPropertyChanged(nameof(CurrentWorldTimePeriod)); RefreshWorldTime(); } }
    public int TargetFpsSetting { get => _services.Settings.TargetFps; set { _services.Settings.TargetFps = value; _services.AnimationClock.TargetFps = value; OnPropertyChanged(); } }
    public bool ReducedMotionSetting { get => _services.Settings.ReducedMotion; set { _services.Settings.ReducedMotion = value; OnPropertyChanged(); } }
    public double MasterVolumeSetting { get => _services.Settings.MasterVolume; set { _services.Settings.MasterVolume = Math.Clamp(value, 0, 1); _services.Audio.ApplySettings(_services.Settings); OnPropertyChanged(); QueueSettingsSave(); } }
    public double MusicVolumeSetting { get => _services.Settings.MusicVolume; set { _services.Settings.MusicVolume = Math.Clamp(value, 0, 1); _services.Audio.ApplySettings(_services.Settings); OnPropertyChanged(); QueueSettingsSave(); } }
    public double AmbientVolumeSetting { get => _services.Settings.AmbientVolume; set { _services.Settings.AmbientVolume = Math.Clamp(value, 0, 1); _services.Audio.ApplySettings(_services.Settings); OnPropertyChanged(); QueueSettingsSave(); } }
    public double EffectsVolumeSetting { get => _services.Settings.EffectsVolume; set { _services.Settings.EffectsVolume = Math.Clamp(value, 0, 1); _services.Audio.ApplySettings(_services.Settings); OnPropertyChanged(); QueueSettingsSave(); } }
    public bool GlobalMuteSetting { get => _services.Settings.GlobalMute; set { _services.Settings.GlobalMute = value; _services.Audio.ApplySettings(_services.Settings); OnPropertyChanged(); QueueSettingsSave(); } }
    public bool PauseAudioWhenMinimizedSetting { get => _services.Settings.PauseAudioWhenMinimized; set { _services.Settings.PauseAudioWhenMinimized = value; OnPropertyChanged(); QueueSettingsSave(); } }
    public bool AutomaticBackupsEnabledSetting { get => _services.Settings.AutomaticBackupsEnabled; set { _services.Settings.AutomaticBackupsEnabled = value; OnPropertyChanged(); QueueSettingsSave(); } }
    public AutomaticBackupFrequency AutomaticBackupFrequencySetting { get => _services.Settings.AutomaticBackupFrequency; set { _services.Settings.AutomaticBackupFrequency = value; OnPropertyChanged(); QueueSettingsSave(); } }
    public int AutomaticBackupRetentionSetting { get => _services.Settings.AutomaticBackupRetention; set { _services.Settings.AutomaticBackupRetention = Math.Clamp(value, 1, 100); OnPropertyChanged(); QueueSettingsSave(); } }
    public string BackupDestinationSetting { get => _services.Settings.BackupDestination; set { _services.Settings.BackupDestination = value; OnPropertyChanged(); QueueSettingsSave(); } }
    public string BackupStatus { get => _backupStatus; private set { _backupStatus = value; OnPropertyChanged(); } }
    public string BackupHistoryText { get => _backupHistoryText; private set { _backupHistoryText = value; OnPropertyChanged(); } }
    public string PersistentDataSizeText { get => _persistentDataSizeText; private set { _persistentDataSizeText = value; OnPropertyChanged(); } }
    public IReadOnlyList<AutomaticBackupFrequency> AutomaticBackupFrequencies { get; } = Enum.GetValues<AutomaticBackupFrequency>();
    public IReadOnlyList<int> BackupRetentionOptions { get; } = [3, 7, 14, 30];
    public IReadOnlyList<int> FpsOptions { get; } = [15, 30, 60];
    public string WorldPeriodText => _services.Settings.WorldTimeMode == WorldTimeMode.Disabled ? "World time paused" : $"World: {_services.WorldTime.GetPeriod(_services.Settings)}";
    public bool IsWorldTimeVisualsEnabled => _services.Settings.WorldTimeMode != WorldTimeMode.Disabled;
    public WorldTimePeriod CurrentWorldTimePeriod => _services.WorldTime.GetPeriod(_services.Settings);

    public ICommand ShowRoomCommand { get; }
    public ICommand ShowMemoriesCommand { get; }
    public ICommand ShowCapsulesCommand { get; }
    public ICommand ShowSakuraCommand { get; }
    public ICommand CreateJarCommand { get; }
    public ICommand AddMemoryCommand { get; }
    public ICommand SaveMemoryCommand { get; }
    public ICommand CancelEditorCommand { get; }
    public ICommand OpenMemoryCommand { get; }
    public ICommand EditMemoryCommand { get; }
    public ICommand DeleteMemoryCommand { get; }
    public ICommand ConfirmDeleteCommand { get; }
    public ICommand CancelDeleteCommand { get; }
    public ICommand CloseDetailCommand { get; }
    public ICommand ConfirmCancelCommand { get; }
    public ICommand ContinueEditingCommand { get; }
    public ICommand ToggleSortCommand { get; }
    public ICommand OpenMemoryJarCommand { get; }
    public ICommand SaveNewJarCommand { get; }
    public ICommand CancelNewJarCommand { get; }
    public ICommand PreviousShelfPageCommand { get; }
    public ICommand NextShelfPageCommand { get; }
    public ICommand OpenSpiritProfileCommand { get; }
    public ICommand SaveSpiritProfileCommand { get; }
    public ICommand CloseSpiritProfileCommand { get; }
    public ICommand CreateCapsuleCommand { get; }
    public ICommand SaveCapsuleCommand { get; }
    public ICommand CloseCapsuleEditorCommand { get; }
    public ICommand OpenCapsuleCommand { get; }
    public ICommand DeleteCapsuleCommand { get; }
    public ICommand CloseCapsuleDetailCommand { get; }
    public ICommand RevisitMemoryRainCommand { get; }
    public ICommand MaybeLaterMemoryRainCommand { get; }
    public ICommand ExcludeMemoryRainCommand { get; }
    public ICommand ManualMemoryRainCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand SaveSettingsCommand { get; }
    public ICommand CloseSettingsCommand { get; }
    public ICommand RestoreDefaultSettingsCommand { get; }
    public ICommand BackupNowCommand { get; }
    public ICommand RestoreBackupCommand { get; }
    public ICommand OpenBackupFolderCommand { get; }
    public ICommand ShareJarCommand { get; }
    public ICommand ImportJarCommand { get; }
    public event EventHandler? BackupNowRequested;
    public event EventHandler? RestoreBackupRequested;
    public event EventHandler? OpenBackupFolderRequested;
    public event EventHandler? ShareJarRequested;
    public event EventHandler? ImportJarRequested;

    public MainWindowViewModel(AppServices services)
    {
        _services = services;
        foreach (var jar in services.Jars) Jars.Add(new JarShelfItem(jar));
        RefreshVisibleJars();
        ShowRoomCommand = new RelayCommand(_ => ActiveSection = "Memory Room");
        ShowCapsulesCommand = new AsyncRelayCommand(_ => ShowCapsulesAsync());
        ShowMemoriesCommand = new AsyncRelayCommand(_ => ShowMemoriesAsync());
        ShowSakuraCommand = new AsyncRelayCommand(OpenSakuraAsync);
        CreateJarCommand = new RelayCommand(_ => BeginCreateJar());
        SaveNewJarCommand = new AsyncRelayCommand(_ => SaveNewJarAsync());
        CancelNewJarCommand = new RelayCommand(_ => IsJarEditorOpen = false);
        PreviousShelfPageCommand = new RelayCommand(_ => { if (CurrentShelfPage > 0) CurrentShelfPage--; });
        NextShelfPageCommand = new RelayCommand(_ => { if (HasNextShelfPage) CurrentShelfPage++; });
        AddMemoryCommand = new RelayCommand(_ => BeginNewMemory());
        SaveMemoryCommand = new AsyncRelayCommand(_ => SaveMemoryAsync());
        CancelEditorCommand = new RelayCommand(_ => { if (Editor.IsDirty) IsCancelConfirmOpen = true; else IsEditorOpen = false; });
        ConfirmCancelCommand = new RelayCommand(_ => { IsCancelConfirmOpen = false; IsEditorOpen = false; Editor.MarkClean(); });
        ContinueEditingCommand = new RelayCommand(_ => IsCancelConfirmOpen = false);
        OpenMemoryCommand = new RelayCommand(parameter => OpenMemory(parameter as Memory));
        EditMemoryCommand = new RelayCommand(parameter => BeginEdit(parameter as Memory ?? SelectedMemory));
        DeleteMemoryCommand = new RelayCommand(parameter => BeginDelete(parameter as Memory ?? SelectedMemory));
        ConfirmDeleteCommand = new AsyncRelayCommand(_ => ConfirmDeleteAsync());
        CancelDeleteCommand = new RelayCommand(_ => { PendingDelete = null; IsDeleteConfirmOpen = false; });
        CloseDetailCommand = new RelayCommand(_ => IsDetailOpen = false);
        ToggleSortCommand = new RelayCommand(_ => { SortDescending = !SortDescending; RefreshVisibleMemories(); });
        OpenMemoryJarCommand = new AsyncRelayCommand(OpenSakuraAsync);
        OpenSpiritProfileCommand = new RelayCommand(_ => IsSpiritProfileOpen = true);
        SaveSpiritProfileCommand = new AsyncRelayCommand(_ => SaveSpiritProfileAsync());
        CloseSpiritProfileCommand = new RelayCommand(_ => IsSpiritProfileOpen = false);
        CreateCapsuleCommand = new RelayCommand(_ => BeginCreateCapsule());
        SaveCapsuleCommand = new AsyncRelayCommand(_ => SaveCapsuleAsync());
        CloseCapsuleEditorCommand = new RelayCommand(_ => IsCapsuleEditorOpen = false);
        OpenCapsuleCommand = new AsyncRelayCommand(parameter => OpenCapsuleAsync(parameter as TimeCapsule));
        DeleteCapsuleCommand = new AsyncRelayCommand(parameter => DeleteCapsuleAsyncForUi(parameter as TimeCapsule));
        CloseCapsuleDetailCommand = new RelayCommand(_ => IsCapsuleDetailOpen = false);
        RevisitMemoryRainCommand = new AsyncRelayCommand(_ => RevisitMemoryRainAsync());
        MaybeLaterMemoryRainCommand = new RelayCommand(_ => IsMemoryRainOpen = false);
        ExcludeMemoryRainCommand = new AsyncRelayCommand(_ => ExcludeMemoryRainAsync());
        ManualMemoryRainCommand = new AsyncRelayCommand(_ => ShowMemoryRainAsync(false));
        OpenSettingsCommand = new RelayCommand(_ => IsSettingsOpen = true);
        SaveSettingsCommand = new AsyncRelayCommand(_ => SaveSettingsAsync());
        CloseSettingsCommand = new RelayCommand(_ => IsSettingsOpen = false);
        RestoreDefaultSettingsCommand = new AsyncRelayCommand(_ => RestoreDefaultSettingsAsync());
        BackupNowCommand = new RelayCommand(_ => BackupNowRequested?.Invoke(this, EventArgs.Empty));
        RestoreBackupCommand = new RelayCommand(_ => RestoreBackupRequested?.Invoke(this, EventArgs.Empty));
        OpenBackupFolderCommand = new RelayCommand(_ => OpenBackupFolderRequested?.Invoke(this, EventArgs.Empty));
        ShareJarCommand = new RelayCommand(_ => ShareJarRequested?.Invoke(this, EventArgs.Empty));
        ImportJarCommand = new RelayCommand(_ => ImportJarRequested?.Invoke(this, EventArgs.Empty));
        _lastWorldTimePeriod = _services.WorldTime.GetPeriod(_services.Settings);
        _ = RefreshBackupInfoAsync();
    }

    public async Task ExportJarAsync(string archivePath, JarShareOptions options, CancellationToken cancellationToken = default)
    {
        var jar = CurrentJar ?? Jars.FirstOrDefault()?.Jar ?? throw new InvalidDataException("Choose a jar to share first.");
        var memories = CurrentJar?.Id == jar.Id ? CurrentMemories.ToList() : (await _services.Memories.LoadAsync(jar, cancellationToken)).ToList();
        var capsules = CurrentJar?.Id == jar.Id ? CurrentCapsules.ToList() : (await _services.Capsules.LoadAsync(jar, cancellationToken)).ToList();
        await _services.Sharing.ExportAsync(jar, memories, capsules, archivePath, options, cancellationToken);
    }

    public async Task<JarSharePreview> PreviewSharedJarAsync(string archivePath, CancellationToken cancellationToken = default) => await _services.Sharing.PreviewAsync(archivePath, cancellationToken);

    public async Task ImportJarAsync(JarSharePreview preview, string requestedName, CancellationToken cancellationToken = default)
    {
        var occupied = Jars.Select(item => (item.Page, item.Slot)).ToHashSet();
        var page = 0; var slot = 0;
        for (; ; page++) { var found = false; for (slot = 0; slot < ShelfLayout.SlotsPerPage; slot++) if (!occupied.Contains((page, slot))) { found = true; break; } if (found) break; }
        var name = requestedName.Trim(); if (string.IsNullOrWhiteSpace(name)) name = preview.Manifest.JarName;
        var baseName = name; var suffix = 2; while (Jars.Any(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) name = $"{baseName} ({suffix++})";
        var imported = await _services.Sharing.ImportAsync(preview, name, page, slot, cancellationToken);
        _services.RegisterImportedJar(imported.Jar); Jars.Insert(0, new JarShelfItem(imported.Jar)); CurrentShelfPage = imported.Jar.ShelfPage;
        OnPropertyChanged(nameof(HasJars)); OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(HasNextShelfPage)); OnPropertyChanged(nameof(JarSummary)); RefreshVisibleJars();
    }

    private void BeginCreateJar()
    {
        JarNameDraft = "Sakura Garden";
        JarThemeDraft = JarTheme.Sakura;
        IsJarEditorOpen = true;
    }

    public void SelectJarTheme(JarTheme theme)
    {
        JarThemeDraft = ThemeOptions.Any(option => option.Theme == theme) ? theme : JarTheme.Sakura;
        if (string.IsNullOrWhiteSpace(JarNameDraft) || JarNameDraft is "Sakura Garden" or "Galaxy World" or "Ocean Jar" or "Enchanted Forest")
            JarNameDraft = JarThemeDraft switch
            {
                JarTheme.Galaxy => "Galaxy World",
                JarTheme.Ocean => "Ocean Jar",
                JarTheme.Forest => "Enchanted Forest",
                _ => "Sakura Garden"
            };
    }

    private async Task SaveNewJarAsync()
    {
        var jar = await _services.CreateJarAsync(JarNameDraft, JarThemeDraft);
        Jars.Insert(0, new JarShelfItem(jar));
        CurrentShelfPage = jar.ShelfPage;
        IsJarEditorOpen = false;
        OnPropertyChanged(nameof(JarSummary)); OnPropertyChanged(nameof(HasJars)); OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(HasNextShelfPage));
        RefreshVisibleJars();
    }

    public async Task MoveJarAsync(JarShelfItem source, JarShelfItem target)
    {
        if (source.Jar.Id == target.Jar.Id) return;
        var sourcePage = source.Page; var sourceSlot = source.Slot;
        source.SetPosition(target.Page, target.Slot);
        target.SetPosition(sourcePage, sourceSlot);
        await _services.UpdateJarAsync(source.Jar);
        await _services.UpdateJarAsync(target.Jar);
        RefreshVisibleJars();
    }

    public async Task DeleteJarAsync(JarShelfItem item)
    {
        await _services.DeleteJarAsync(item.Jar);
        Jars.Remove(item);
        if (CurrentJar?.Id == item.Jar.Id)
        {
            CurrentJar = null;
            CurrentCapsules.Clear();
            ActiveSection = "Memory Room";
        }
        if (CurrentShelfPage > 0 && !Jars.Any(jar => jar.Page == CurrentShelfPage)) CurrentShelfPage--;
        RefreshVisibleJars();
        OnPropertyChanged(nameof(HasJars));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasNextShelfPage));
        OnPropertyChanged(nameof(JarSummary));
    }

    public async Task MoveMemoryAsync(Memory memory, double originalX, double originalY)
    {
        var jar = _services.Jars.FirstOrDefault(item => item.Id == memory.JarId);
        if (jar is null) throw new InvalidDataException("The memory's jar could not be found.");
        try
        {
            await _services.Memories.MoveAsync(jar, memory, memory.WorldX, memory.WorldY);
        }
        catch
        {
            memory.WorldX = originalX;
            memory.WorldY = originalY;
            throw;
        }
    }

    private void RefreshVisibleJars()
    {
        VisibleJars.Clear();
        foreach (var jar in Jars.Where(item => item.Page == CurrentShelfPage).OrderBy(item => item.Slot)) VisibleJars.Add(jar);
    }

    private async Task OpenSakuraAsync(object? parameter)
    {
        var jar = parameter switch { JarShelfItem item => item.Jar, Jar direct => direct, Memory memory => _services.Jars.FirstOrDefault(item => item.Id == memory.JarId), _ => Jars.FirstOrDefault()?.Jar };
        if (jar is null) return;
        CurrentJar = jar;
        CurrentMemories.Clear();
        CurrentCapsules.Clear();
        foreach (var memory in await _services.Memories.LoadAsync(jar)) CurrentMemories.Add(memory);
        await LoadCurrentCapsulesAsync(jar);
        RefreshVisibleMemories(); OnPropertyChanged(nameof(GrowthText));
        ActiveSection = "Sakura Jar";
        _services.Audio.SwitchTheme(WorldThemeRegistry.Get(jar.Theme), _services.Settings);
        _services.Audio.PlayEffect("Audio/Interactions/jar_open.wav", _services.Settings);
    }

    public Task OpenFirstJarForProfilingAsync(JarTheme theme)
    {
        var jar = Jars.FirstOrDefault(item => item.Jar.Theme == theme)?.Jar;
        return jar is null ? Task.CompletedTask : OpenSakuraAsync(jar);
    }

    private async Task LoadCurrentCapsulesAsync(Jar jar)
    {
        CurrentCapsules.Clear();
        foreach (var capsule in await _services.Capsules.LoadAsync(jar))
        {
            if (capsule.WorldX is < 0 or > 1 || capsule.WorldY is < 0 or > 1)
            {
                var position = FindCapsulePosition(CurrentCapsules);
                capsule.WorldX = position.X;
                capsule.WorldY = position.Y;
                await _services.Capsules.SaveAsync(jar, capsule);
            }
            CurrentCapsules.Add(capsule);
        }
    }

    private static (double X, double Y) FindCapsulePosition(IEnumerable<TimeCapsule> existing)
    {
        var candidates = new[] { (0.72, 0.78), (0.82, 0.80), (0.62, 0.82), (0.52, 0.78), (0.88, 0.86) };
        foreach (var candidate in candidates)
            if (existing.All(item => Math.Pow(item.WorldX - candidate.Item1, 2) + Math.Pow(item.WorldY - candidate.Item2, 2) > .01)) return candidate;
        return (0.72, 0.78);
    }

    private async Task ShowMemoriesAsync()
    {
        var all = new List<Memory>();
        foreach (var jar in _services.Jars) all.AddRange(await _services.Memories.LoadAsync(jar));
        CurrentMemories.Clear(); foreach (var memory in all) CurrentMemories.Add(memory);
        RefreshVisibleMemories(); ActiveSection = "Memories";
    }

    private async Task ShowCapsulesAsync()
    {
        Capsules.Clear();
        foreach (var jar in _services.Jars)
            foreach (var capsule in await _services.Capsules.LoadAsync(jar)) Capsules.Add(capsule);
        ActiveSection = "Time Capsules";
    }

    private void BeginCreateCapsule()
    {
        var jar = CurrentJar ?? _services.Jars.FirstOrDefault();
        if (jar is null) return;
        _capsuleJarId = jar.Id;
        CapsuleTitleDraft = string.Empty;
        CapsuleContentDraft = string.Empty;
        CapsuleUnlockDateDraft = DateTime.Today.AddDays(30);
        _capsulePhotoDraft = null;
        IsCapsuleEditorOpen = true;
    }

    public void SetCapsulePhoto(string? path) { _capsulePhotoDraft = path; OnPropertyChanged(nameof(CapsulePhotoDraft)); }

    private async Task SaveCapsuleAsync()
    {
        var jar = _services.Jars.FirstOrDefault(item => item.Id == _capsuleJarId) ?? CurrentJar;
        if (jar is null) throw new InvalidDataException("Choose a jar for this capsule.");
        var capsule = new TimeCapsule { JarId = jar.Id, Title = CapsuleTitleDraft.Trim(), Content = CapsuleContentDraft.Trim(), UnlockDateLocal = CapsuleUnlockDateDraft };
        var position = FindCapsulePosition(CurrentCapsules);
        capsule.WorldX = position.X;
        capsule.WorldY = position.Y;
        var saved = await _services.Capsules.SaveAsync(jar, capsule, _capsulePhotoDraft);
        var existing = Capsules.FirstOrDefault(item => item.Id == saved.Id);
        if (existing is null) Capsules.Add(saved); else Capsules[Capsules.IndexOf(existing)] = saved;
        if (CurrentJar?.Id == jar.Id) CurrentCapsules.Add(saved);
        IsCapsuleEditorOpen = false;
    }

    private async Task OpenCapsuleAsync(TimeCapsule? capsule)
    {
        if (capsule is null) return;
        if (!capsule.IsUnlocked && capsule.OpenedAtUtc is null) throw new InvalidOperationException($"This capsule is sealed until {capsule.UnlockDateLocal:d MMM yyyy}.");
        var jar = _services.Jars.FirstOrDefault(item => item.Id == capsule.JarId);
        if (jar is null) throw new InvalidDataException("The capsule's jar could not be found.");
        if (capsule.ConvertedMemoryId is null)
        {
            var sourcePhoto = _services.Capsules.GetPhotoPath(capsule);
            var memory = new Memory
            {
                JarId = jar.Id,
                Title = capsule.Title,
                Content = capsule.Content,
                EventDate = capsule.CreatedAtUtc.ToLocalTime().Date,
                Emotion = MemoryEmotion.Neutral,
                Tags = ["Time Capsule"],
                VisualObject = MemoryRepository.ObjectFor(jar.Theme, MemoryEmotion.Neutral),
                WorldX = -1,
                WorldY = -1
            };
            var converted = await _services.Memories.CreateOrUpdateAsync(jar, memory, sourcePhoto);
            capsule.ConvertedMemoryId = converted.Id;
        }
        capsule.OpenedAtUtc ??= DateTime.UtcNow;
        await _services.Capsules.SaveAsync(jar, capsule);
        _services.Audio.PlayEffect("Audio/Interactions/capsule_open.wav", _services.Settings);
        SelectedCapsule = capsule;
        IsCapsuleDetailOpen = true;
    }

    public async Task DeleteCapsuleAsyncForUi(TimeCapsule? capsule)
    {
        if (capsule is null) return;
        var jar = _services.Jars.FirstOrDefault(item => item.Id == capsule.JarId);
        if (jar is null) return;
        await _services.Capsules.DeleteAsync(jar, capsule.Id);
        Capsules.Remove(capsule);
        CurrentCapsules.Remove(capsule);
        if (SelectedCapsule?.Id == capsule.Id) { SelectedCapsule = null; IsCapsuleDetailOpen = false; }
    }

    public string CapsuleStatus(TimeCapsule capsule)
    {
        if (capsule.OpenedAtUtc is not null) return "Opened";
        if (capsule.IsUnlocked) return "Unlocked — open capsule";
        var days = Math.Max(1, (capsule.UnlockDateLocal.Date - DateTime.Now.Date).Days);
        return $"Sealed · {days} day{(days == 1 ? "" : "s")} remaining";
    }

    public async Task ShowMemoryRainAsync(bool automatic)
    {
        if (IsEditorOpen || IsCapsuleEditorOpen || IsSettingsOpen || IsDeleteConfirmOpen) return;
        var all = new List<Memory>();
        foreach (var jar in _services.Jars) all.AddRange(await _services.Memories.LoadAsync(jar));
        MemoryRainCandidate = new MemoryRainService().SelectCandidate(all, _services.Settings, DateTime.Now.Date, automatic);
        MemoryRainNotice = MemoryRainCandidate is null && !automatic
            ? "No memory is ready to revisit yet. Create another memory or choose one from an earlier date."
            : string.Empty;
        if (MemoryRainCandidate is not null || !automatic)
        {
            if (automatic && MemoryRainCandidate is not null)
            {
                // Reserve today's automatic suggestion when it is shown, so
                // dismissing it does not cause repeated popups on activation.
                _services.Settings.LastMemoryRainLocalDate = DateTime.Now.Date;
                await _services.SaveSettingsAsync();
            }
            IsMemoryRainOpen = true;
        }
    }

    private async Task RevisitMemoryRainAsync()
    {
        if (MemoryRainCandidate is null) return;
        var memory = MemoryRainCandidate;
        var jar = _services.Jars.FirstOrDefault(item => item.Id == memory.JarId);
        if (jar is null) return;
        memory.LastResurfacedLocalDate = DateTime.Now.Date;
        memory.ResurfaceCount++;
        _services.Settings.LastMemoryRainLocalDate = DateTime.Now.Date;
        await _services.Memories.CreateOrUpdateAsync(jar, memory);
        await _services.SaveSettingsAsync();
        _services.Audio.PlayEffect("Audio/Interactions/memory_rain.wav", _services.Settings);
        IsMemoryRainOpen = false;
        OpenMemory(memory);
    }

    private async Task ExcludeMemoryRainAsync()
    {
        if (MemoryRainCandidate is null) return;
        var memory = MemoryRainCandidate;
        var jar = _services.Jars.FirstOrDefault(item => item.Id == memory.JarId);
        if (jar is null) return;
        memory.ExcludeFromMemoryRain = true;
        await _services.Memories.CreateOrUpdateAsync(jar, memory);
        IsMemoryRainOpen = false;
    }

    private async Task SaveSettingsAsync()
    {
        _services.Audio.ApplySettings(_services.Settings);
        await _services.SaveSettingsAsync();
        RefreshWorldTime();
        IsSettingsOpen = false;
    }

    public async Task CreateBackupAsync(string path)
    {
        BackupStatus = "Creating backup…";
        var manifest = await _services.Backup.CreateAsync(path, BackupType.Manual, true);
        BackupStatus = $"Backup created · {manifest.JarCount} jars · {manifest.MemoryCount} memories.";
        await RefreshBackupInfoAsync();
    }

    public async Task RestoreBackupAsync(string path)
    {
        var preview = await _services.Backup.PreviewAsync(path);
        var result = MessageBox.Show($"Restore {preview.Manifest.JarCount} jars and {preview.Manifest.MemoryCount} memories from this backup?\n\nCurrent data will be replaced after a safety backup is created.", "Restore backup", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;
        BackupStatus = "Restoring backup…";
        await _services.Backup.RestoreAsync(path);
        await _services.ReloadAsync();
        Jars.Clear(); foreach (var jar in _services.Jars) Jars.Add(new JarShelfItem(jar));
        CurrentShelfPage = 0; CurrentJar = null; CurrentMemories.Clear(); CurrentCapsules.Clear(); ActiveSection = "Memory Room";
        RefreshVisibleJars();
        BackupStatus = "Backup restored successfully.";
        await RefreshBackupInfoAsync();
    }

    private async Task RefreshBackupInfoAsync()
    {
        try
        {
            var directory = string.IsNullOrWhiteSpace(BackupDestinationSetting) ? Path.Combine(_services.DataRoot, "backups") : BackupDestinationSetting;
            var history = await _services.Backup.GetManagedHistoryAsync(directory);
            BackupHistoryText = history.Count == 0 ? "No managed backups found." : string.Join(Environment.NewLine, history.Take(8).Select(item => $"{Path.GetFileName(item.ArchivePath)} · {item.Manifest.BackupType} · {new FileInfo(item.ArchivePath).Length / 1024d:0.0} KB · {item.Manifest.JarCount} jars · verified"));
            PersistentDataSizeText = FormatBytes(await CalculateDataSizeAsync(_services.DataRoot));
        }
        catch (Exception ex) { BackupStatus = $"Backup information unavailable: {ex.Message}"; }
    }

    private static async Task<long> CalculateDataSizeAsync(string root)
    {
        if (!Directory.Exists(root)) return 0;
        return await Task.Run(() => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(path => !path.Contains(Path.DirectorySeparatorChar + "backups" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).Sum(path => new FileInfo(path).Length));
    }
    private static string FormatBytes(long value) => value switch { < 1024 => $"{value} B", < 1024 * 1024 => $"{value / 1024d:0.0} KB", < 1024L * 1024 * 1024 => $"{value / 1024d / 1024d:0.0} MB", _ => $"{value / 1024d / 1024d / 1024d:0.0} GB" };

    private async Task RestoreDefaultSettingsAsync()
    {
        _services.RestoreDefaultSettings();
        OnPropertyChanged(nameof(EnableAutomaticMemoryRainSetting));
        OnPropertyChanged(nameof(WorldTimeModeSetting));
        OnPropertyChanged(nameof(IsWorldTimeVisualsEnabled));
        OnPropertyChanged(nameof(FixedWorldTimePeriodSetting));
        OnPropertyChanged(nameof(TargetFpsSetting));
        OnPropertyChanged(nameof(ReducedMotionSetting));
        OnPropertyChanged(nameof(MasterVolumeSetting));
        OnPropertyChanged(nameof(MusicVolumeSetting));
        OnPropertyChanged(nameof(AmbientVolumeSetting));
        OnPropertyChanged(nameof(EffectsVolumeSetting));
        OnPropertyChanged(nameof(GlobalMuteSetting));
        OnPropertyChanged(nameof(PauseAudioWhenMinimizedSetting));
        OnPropertyChanged(nameof(AutomaticBackupsEnabledSetting));
        OnPropertyChanged(nameof(AutomaticBackupFrequencySetting));
        OnPropertyChanged(nameof(AutomaticBackupRetentionSetting));
        OnPropertyChanged(nameof(BackupDestinationSetting));
        await _services.SaveSettingsAsync();
        RefreshWorldTime();
    }

    private void QueueSettingsSave()
    {
        _settingsSaveCts?.Cancel();
        _settingsSaveCts = new CancellationTokenSource();
        _ = DebouncedSettingsSaveAsync(_settingsSaveCts.Token);
    }

    private async Task DebouncedSettingsSaveAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(450, token);
            await _services.SaveSettingsAsync();
        }
        catch (OperationCanceledException) { }
    }

    public void RefreshWorldTime()
    {
        var period = _services.WorldTime.GetPeriod(_services.Settings);
        if (_lastWorldTimePeriod == period) return;
        _lastWorldTimePeriod = period;
        OnPropertyChanged(nameof(WorldPeriodText));
        OnPropertyChanged(nameof(CurrentWorldTimePeriod));
    }

    private void BeginNewMemory()
    {
        if (CurrentJar is null) return;
        SelectedMemory = null; Editor.Reset(CurrentJar.Id, CurrentJar.Theme); IsDetailOpen = false; IsEditorOpen = true;
    }

    private void BeginEdit(Memory? memory)
    {
        if (memory is null) return;
        var owner = _services.Jars.FirstOrDefault(jar => jar.Id == memory.JarId);
        SelectedMemory = memory; Editor.Load(memory, owner?.Theme ?? CurrentJar?.Theme ?? JarTheme.Sakura); IsDetailOpen = false; IsEditorOpen = true;
    }

    private async Task SaveMemoryAsync()
    {
        var jar = _services.Jars.FirstOrDefault(item => item.Id == Editor.JarId) ?? CurrentJar;
        if (jar is null) return;
        if (!Editor.Validate(out var error)) { Editor.ValidationMessage = error; return; }
        var isNew = SelectedMemory is null;
        var previousPhotoPath = SelectedMemory is null ? null : _services.Memories.GetPhotoPath(SelectedMemory);
        var model = Editor.ToModel(jar.Id, SelectedMemory, jar.Theme);
        var saved = await _services.Memories.CreateOrUpdateAsync(jar, model, Editor.SelectedPhotoPath);
        _services.Photos.Invalidate(previousPhotoPath);
        _services.Photos.Invalidate(_services.Memories.GetPhotoPath(saved));
        if (isNew)
        {
            await _services.AwardMemoryCreatedAsync(jar);
            OnPropertyChanged(nameof(CurrentSpirit));
            OnPropertyChanged(nameof(BondText));
            OnPropertyChanged(nameof(SpiritStatsText));
            SpiritReactionRequested?.Invoke(this, new SpiritReactionEventArgs(SpiritActivity.Celebrate));
            _services.Audio.PlayEffect("Audio/Interactions/memory_create.wav", _services.Settings);
        }
        var existing = CurrentMemories.FirstOrDefault(memory => memory.Id == saved.Id);
        if (existing is null) CurrentMemories.Add(saved); else CurrentMemories[CurrentMemories.IndexOf(existing)] = saved;
        SelectedMemory = saved; Editor.ValidationMessage = string.Empty; IsEditorOpen = false;
        RefreshVisibleMemories(); OnPropertyChanged(nameof(GrowthText));
    }

    private async Task SaveSpiritProfileAsync()
    {
        if (CurrentJar is null || CurrentSpirit is null) return;
        await _services.UpdateSpiritAsync(CurrentJar, SpiritNameDraft, SpiritPersonalityDraft);
        IsSpiritProfileOpen = false;
        OnPropertyChanged(nameof(CurrentSpirit));
        OnPropertyChanged(nameof(SpiritActivityText));
        OnPropertyChanged(nameof(SpiritStatsText));
    }

    public async Task InteractWithSpiritAsync()
    {
        if (CurrentJar is null || CurrentSpirit is null) return;
        if (!await _services.InteractWithSpiritAsync(CurrentJar)) return;
        CurrentSpirit.CurrentActivity = SpiritActivity.Happy;
        OnPropertyChanged(nameof(BondText));
        OnPropertyChanged(nameof(SpiritActivityText));
        SpiritReactionRequested?.Invoke(this, new SpiritReactionEventArgs(SpiritActivity.Happy));
        _services.Audio.PlaySpiritSound(WorldThemeRegistry.Get(CurrentJar.Theme), _services.Settings);
        _services.Audio.PlayEffect("Audio/Interactions/spirit_interaction.wav", _services.Settings);
    }

    public void NotifySpiritActivityChanged()
    {
        OnPropertyChanged(nameof(SpiritActivityText));
    }

    private void OpenMemory(Memory? memory) { if (memory is null) return; SelectedMemory = memory; IsDetailOpen = true; }

    private async Task LoadSelectedMemoryPhotoAsync(Memory? memory)
    {
        _photoLoadCts?.Cancel();
        _photoLoadCts?.Dispose();
        _photoLoadCts = memory is null ? null : new CancellationTokenSource();
        _selectedMemoryPhoto = null;
        OnPropertyChanged(nameof(SelectedMemoryPhotoPath));
        if (memory is null || _photoLoadCts is null) return;
        var request = _photoLoadCts;
        try
        {
            var path = _services.Memories.GetPhotoPath(memory);
            var image = await _services.Photos.LoadThumbnailAsync(path, 640, 480, request.Token);
            if (!request.IsCancellationRequested && ReferenceEquals(SelectedMemory, memory))
            {
                _selectedMemoryPhoto = image;
                OnPropertyChanged(nameof(SelectedMemoryPhotoPath));
            }
        }
        catch (OperationCanceledException) { }
    }

    private void BeginDelete(Memory? memory) { if (memory is null) return; PendingDelete = memory; IsDeleteConfirmOpen = true; }

    private async Task ConfirmDeleteAsync()
    {
        if (PendingDelete is null) return;
        var deleting = PendingDelete; var jar = _services.Jars.FirstOrDefault(item => item.Id == deleting.JarId) ?? CurrentJar;
        if (jar is null) throw new InvalidDataException("The memory's jar could not be found.");
        try
        {
            var deletedPhotoPath = _services.Memories.GetPhotoPath(deleting);
            await _services.Memories.DeleteAsync(jar, deleting.Id);
            _services.Photos.Invalidate(deletedPhotoPath);
            if (SelectedMemory?.Id == deleting.Id) { SelectedMemory = null; IsDetailOpen = false; }
            PendingDelete = null; IsDeleteConfirmOpen = false;
            await ReloadVisibleMemorySourceAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"The memory could not be deleted: {ex.Message}", ex);
        }
    }

    private async Task ReloadVisibleMemorySourceAsync()
    {
        CurrentMemories.Clear();
        if (ActiveSection == "Memories")
        {
            foreach (var jar in _services.Jars)
                foreach (var memory in await _services.Memories.LoadAsync(jar)) CurrentMemories.Add(memory);
        }
        else if (CurrentJar is not null)
        {
            foreach (var memory in await _services.Memories.LoadAsync(CurrentJar)) CurrentMemories.Add(memory);
        }
        RefreshVisibleMemories();
        OnPropertyChanged(nameof(GrowthText));
    }

    private void RefreshVisibleMemories()
    {
        EnsureMemorySearchIndex();
        var query = SearchText.Trim();
        IEnumerable<Memory> filtered = CurrentMemories.Where(memory =>
            (string.Equals(SelectedEmotionFilter, "All emotions", StringComparison.Ordinal) || memory.Emotion.ToString().Equals(SelectedEmotionFilter, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(query) || (_memorySearchIndex.TryGetValue(memory.Id, out var entry) && (entry.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || entry.Content.Contains(query, StringComparison.OrdinalIgnoreCase) || entry.Tags.Contains(query, StringComparison.OrdinalIgnoreCase)))))
            .OrderBy(memory => memory.EventDate);
        if (SortDescending) filtered = filtered.Reverse();
        VisibleMemories.Clear(); foreach (var memory in filtered) VisibleMemories.Add(new MemoryListItem(memory, _services.Jars.FirstOrDefault(jar => jar.Id == memory.JarId)?.Name ?? "Sakura Garden"));
        OnPropertyChanged(nameof(HasVisibleMemories)); OnPropertyChanged(nameof(IsMemoryListEmpty));
    }

    private void EnsureMemorySearchIndex()
    {
        if (_memorySearchIndex.Count == CurrentMemories.Count && CurrentMemories.All(memory => _memorySearchIndex.TryGetValue(memory.Id, out var entry) && ReferenceEquals(entry.Memory, memory))) return;
        _memorySearchIndex.Clear();
        foreach (var memory in CurrentMemories)
            _memorySearchIndex[memory.Id] = new MemorySearchEntry(memory, memory.Title, memory.Content, string.Join('\n', memory.Tags));
    }

    public void SetHoveredMemory(Memory? memory) => HoveredMemory = memory;
    public void OpenMemoryFromWorld(Memory memory) => OpenMemory(memory);

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Dispose()
    {
        _photoLoadCts?.Cancel();
        _photoLoadCts?.Dispose();
        _settingsSaveCts?.Cancel();
        _settingsSaveCts?.Dispose();
    }
    public event EventHandler<SpiritReactionEventArgs>? SpiritReactionRequested;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public sealed class SpiritReactionEventArgs(SpiritActivity activity) : EventArgs
{
    public SpiritActivity Activity { get; } = activity;
}

public sealed class JarShelfItem : INotifyPropertyChanged
{
    public Jar Jar { get; }
    public string Name => Jar.Name;
    public string ThemeDisplayName => WorldThemeRegistry.Get(Jar.Theme).DisplayName;
    public int Page => Jar.ShelfPage;
    public int Slot => Jar.ShelfSlot;
    public double CanvasLeft => ShelfLayout.PositionFor(Slot).X * 1600;
    public double CanvasTop => ShelfLayout.PositionFor(Slot).Y * 900;
    public JarShelfItem(Jar jar) { Jar = jar; }
    public void SetPosition(int page, int slot) { Jar.ShelfPage = page; Jar.ShelfSlot = slot; OnPropertyChanged(nameof(Page)); OnPropertyChanged(nameof(Slot)); OnPropertyChanged(nameof(CanvasLeft)); OnPropertyChanged(nameof(CanvasTop)); }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public sealed class MemoryListItem
{
    public Memory Memory { get; }
    public string JarName { get; }
    public string Title => Memory.Title;
    public string DateLabel => Memory.EventDate.ToString("d MMM yyyy");
    public string EmotionLabel => Memory.Emotion.ToString();
    public string Preview => Memory.Content.Length > 130 ? Memory.Content[..130] + "…" : Memory.Content;
    public MemoryListItem(Memory memory, string jarName) { Memory = memory; JarName = jarName; }
}

public sealed record MemorySearchEntry(Memory Memory, string Title, string Content, string Tags);

public sealed record EmotionOption(MemoryEmotion Value, string Label);

public sealed class MemoryDraftViewModel : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string _content = string.Empty;
    private DateTime _eventDate = DateTime.Today;
    private MemoryEmotion _emotion = MemoryEmotion.Neutral;
    private string _tags = string.Empty;
    private string _validationMessage = string.Empty;
    private bool _suppressDirty;
    private bool _isDirty;
    private JarTheme _theme = JarTheme.Sakura;
    public Guid JarId { get; private set; }
    public Guid MemoryId { get; private set; }
    public JarTheme Theme { get => _theme; private set { _theme = value; OnPropertyChanged(); OnPropertyChanged(nameof(ObjectPreviewLabel)); } }
    private string? _selectedPhotoPath;
    public string? SelectedPhotoPath { get => _selectedPhotoPath; private set { _selectedPhotoPath = value; OnPropertyChanged(); OnPropertyChanged(nameof(PhotoLabel)); } }
    public bool IsDirty { get => _isDirty; private set { _isDirty = value; OnPropertyChanged(); } }
    public string Title { get => _title; set { _title = value; MarkDirty(); OnPropertyChanged(); } }
    public string Content { get => _content; set { _content = value; MarkDirty(); OnPropertyChanged(); } }
    public DateTime EventDate { get => _eventDate; set { _eventDate = value; MarkDirty(); OnPropertyChanged(); } }
    public MemoryEmotion Emotion { get => _emotion; set { _emotion = value; OnPropertyChanged(); OnPropertyChanged(nameof(ObjectPreviewLabel)); } }
    public string Tags { get => _tags; set { _tags = value; MarkDirty(); OnPropertyChanged(); } }
    public string ValidationMessage { get => _validationMessage; set { _validationMessage = value; OnPropertyChanged(); } }
    public string PhotoLabel => string.IsNullOrWhiteSpace(SelectedPhotoPath) ? "No photo selected" : Path.GetFileName(SelectedPhotoPath);
    public string ObjectPreviewLabel => WorldThemeRegistry.Get(Theme).ObjectDisplayNameFor(Emotion);
    public IReadOnlyList<EmotionOption> Emotions { get; } = [new(MemoryEmotion.Happiness, "Happiness"), new(MemoryEmotion.Love, "Love"), new(MemoryEmotion.Peace, "Peace"), new(MemoryEmotion.Sadness, "Sadness"), new(MemoryEmotion.Hope, "Hope"), new(MemoryEmotion.Gratitude, "Gratitude"), new(MemoryEmotion.Neutral, "Neutral")];
    public void Reset(Guid jarId, JarTheme theme = JarTheme.Sakura) { _suppressDirty = true; JarId = jarId; Theme = theme; MemoryId = Guid.Empty; Title = string.Empty; Content = string.Empty; EventDate = DateTime.Today; Emotion = MemoryEmotion.Neutral; Tags = string.Empty; SelectedPhotoPath = null; ValidationMessage = string.Empty; _suppressDirty = false; MarkClean(); }
    public void Load(Memory memory, JarTheme theme = JarTheme.Sakura) { _suppressDirty = true; JarId = memory.JarId; Theme = theme; MemoryId = memory.Id; Title = memory.Title; Content = memory.Content; EventDate = memory.EventDate; Emotion = memory.Emotion; Tags = string.Join(", ", memory.Tags); SelectedPhotoPath = null; ValidationMessage = string.Empty; _suppressDirty = false; MarkClean(); }
    public void SetPhoto(string? path) { SelectedPhotoPath = path; MarkDirty(); }
    public void MarkClean() => IsDirty = false;
    private void MarkDirty() { if (!_suppressDirty) IsDirty = true; }
    public bool Validate(out string error) { if (string.IsNullOrWhiteSpace(Title)) { error = "Give this memory a title."; return false; } if (string.IsNullOrWhiteSpace(Content)) { error = "Write a few words for this memory."; return false; } error = string.Empty; return true; }
    public Memory ToModel(Guid jarId, Memory? existing, JarTheme theme = JarTheme.Sakura) => new() { Id = MemoryId == Guid.Empty ? Guid.NewGuid() : MemoryId, JarId = jarId, Title = Title.Trim(), Content = Content.Trim(), EventDate = EventDate, CreatedAtUtc = existing?.CreatedAtUtc ?? DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow, Emotion = Emotion, Tags = Tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), PhotoFileName = existing?.PhotoFileName ?? existing?.ImageFileName, VisualObject = MemoryRepository.ObjectFor(theme, Emotion), WorldX = existing?.WorldX ?? -1, WorldY = existing?.WorldY ?? -1 };
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public sealed class AsyncRelayCommand(Func<object?, Task> execute) : ICommand
{
    private bool _running;
    public bool CanExecute(object? parameter) => !_running;
    public async void Execute(object? parameter)
    {
        if (_running) return;
        _running = true;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try { await execute(parameter); }
        catch (Exception ex)
        {
            if (Application.Current?.MainWindow is Window owner)
                MessageBox.Show(owner, ex.Message, "Memory Jar", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { _running = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    }
    public event EventHandler? CanExecuteChanged;
}

public sealed class RelayCommand(Action<object?> execute) : ICommand
{
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => execute(parameter);
    public event EventHandler? CanExecuteChanged { add { } remove { } }
}

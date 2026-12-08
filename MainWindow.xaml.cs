using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using MemoryJar.Models;
using MemoryJar.Controls;
using MemoryJar.Rendering;
using MemoryJar.Services;
using MemoryJar.ViewModels;
using MemoryJar.Worlds;

namespace MemoryJar;

public partial class MainWindow : Window
{
    private Point _jarDragStart;
    private JarShelfItem? _jarDragSource;
    private UIElement? _jarDragElement;
    private bool _jarDragging;
    private bool _jarWasDragged;
    private Grid? _roomArtwork;
    private readonly HashSet<Button> _wiredJarButtons = [];
    private readonly Dictionary<Guid, Button> _jarDeleteButtons = [];
    private SakuraJarWorldControl? _world;
    private Grid? _capsulesView;
    private StackPanel? _capsuleListPanel;
    private Button? _capsulesNavButton;
    public MainWindow(AppServices services)
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel(services);
        ApplyThemeIdentityBindings();
        ConfigureHeaderDockPanels();
        ApplyRoomVisualPolish();
        var viewModel = (MainWindowViewModel)DataContext;
        if ((Content as Border)?.Child is Grid rootGrid) BuildPhase5Ui(rootGrid, viewModel);
        if (FindVisualChild<SakuraJarWorldControl>(SakuraView) is { } world)
        {
            _world = world;
            world.SetBinding(SakuraJarWorldControl.IsActiveProperty, new Binding(nameof(MainWindowViewModel.IsSakuraActive)));
            world.SetBinding(SakuraJarWorldControl.ThemeProperty, new Binding(nameof(MainWindowViewModel.CurrentJarTheme)));
            world.SetBinding(SakuraJarWorldControl.SpiritProperty, new Binding(nameof(MainWindowViewModel.CurrentSpirit)));
            world.SetBinding(SakuraJarWorldControl.CapsulesProperty, new Binding(nameof(MainWindowViewModel.CurrentCapsules)));
            world.SetBinding(SakuraJarWorldControl.WorldTimePeriodProperty, new Binding(nameof(MainWindowViewModel.CurrentWorldTimePeriod)));
            world.SetBinding(SakuraJarWorldControl.UsePeriodLayersProperty, new Binding(nameof(MainWindowViewModel.IsWorldTimeVisualsEnabled)));
            world.SetBinding(SakuraJarWorldControl.ReducedMotionProperty, new Binding(nameof(MainWindowViewModel.ReducedMotionSetting)));
            world.SetBinding(SakuraJarWorldControl.IsMemoryRainOpenProperty, new Binding(nameof(MainWindowViewModel.IsMemoryRainOpen)));
            world.MemoryMoved += World_MemoryMoved;
            world.CapsuleHovered += World_CapsuleHovered;
            world.CapsuleClicked += World_CapsuleClicked;
            world.SpiritClicked += World_SpiritClicked;
            world.SpiritActivityChanged += World_SpiritActivityChanged;
            BuildSpiritPanel(world, viewModel);
        }
        if (FindVisualChildren<MemoryObjectPreviewControl>(this).FirstOrDefault() is { } preview)
            preview.SetBinding(MemoryObjectPreviewControl.ThemeProperty, new Binding("Editor.Theme"));
        if (FindVisualChild<Viewbox>(RoomView)?.Child is Grid roomArtwork)
        {
            _roomArtwork = roomArtwork;
            var lantern = new AnimatedSpriteOverlay
            {
                AssetPath = AssetCatalog.LanternGlowSheet,
                FrameWidth = 256,
                FrameHeight = 256,
                FrameCount = 4,
                FramesPerSecond = 4,
                Width = 256,
                Height = 256,
                // The supplied room composite moved the lantern center to
                // approximately (838,265) in the 1600x900 artwork space.
                // Margin is the sprite's top-left, so subtract half a frame.
                Margin = new Thickness(710, 137, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Opacity = 0.72
            };
            lantern.SetBinding(AnimatedSpriteOverlay.IsActiveProperty, new Binding(nameof(MainWindowViewModel.IsRoomActive)));
            roomArtwork.Children.Add(lantern);
        }
        services.AnimationClock.TargetFps = services.Settings.TargetFps;
        services.AnimationClock.Frame += (_, _) => viewModel.RefreshWorldTime();
        StateChanged += (_, _) =>
        {
            var minimized = WindowState == WindowState.Minimized;
            services.AnimationClock.IsPaused = minimized;
            services.Audio.SetMinimized(minimized, services.Settings);
            if (!minimized) viewModel.RefreshWorldTime();
        };
        ((MainWindowViewModel)DataContext).PropertyChanged += ViewModel_PropertyChanged;
        viewModel.SpiritReactionRequested += ViewModel_SpiritReactionRequested;
        viewModel.BackupNowRequested += async (_, _) => await HandleBackupNowAsync(viewModel);
        viewModel.RestoreBackupRequested += async (_, _) => await HandleRestoreBackupAsync(viewModel);
        viewModel.OpenBackupFolderRequested += (_, _) => OpenBackupFolder(viewModel.BackupDestinationSetting);
        viewModel.ShareJarRequested += async (_, _) => await HandleShareJarAsync(viewModel);
        viewModel.ImportJarRequested += async (_, _) => await HandleImportJarAsync(viewModel);
        viewModel.Capsules.CollectionChanged += (_, _) => Dispatcher.BeginInvoke(RenderCapsules, System.Windows.Threading.DispatcherPriority.Loaded);
        viewModel.VisibleMemories.CollectionChanged += (_, _) => Dispatcher.BeginInvoke(AddMemoryDeleteButtons, System.Windows.Threading.DispatcherPriority.Loaded);
        viewModel.VisibleJars.CollectionChanged += (_, _) =>
        {
            Dispatcher.BeginInvoke(WireJarButtons, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(AddJarDeleteButtons, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(ApplyThemeThumbnails, System.Windows.Threading.DispatcherPriority.Loaded);
        };
        Loaded += (_, _) =>
        {
            BuildThemeGallery((MainWindowViewModel)DataContext);
            _roomArtwork ??= FindVisualChild<Viewbox>(RoomView)?.Child as Grid;
            WireJarButtons();
            ApplyThemeThumbnails();
            Dispatcher.BeginInvoke(AddJarDeleteButtons, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(AddMemoryDeleteButtons, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(ApplyMemoryDialogActions, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(RenderCapsules, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(ApplyRoomVisualPolish, System.Windows.Threading.DispatcherPriority.Loaded);
            _ = ShowAutomaticMemoryRainAsync(viewModel);
        };
        AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new System.Windows.Input.MouseButtonEventHandler(GlobalJarMouseDown), true);
        AddHandler(UIElement.PreviewMouseMoveEvent, new System.Windows.Input.MouseEventHandler(GlobalJarMouseMove), true);
        AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, new System.Windows.Input.MouseButtonEventHandler(GlobalJarMouseUp), true);
    }

    public void EnableRetainedPrototype() => _world?.EnableRetainedStaticPrototype();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    private async Task ShowAutomaticMemoryRainAsync(MainWindowViewModel viewModel)
    {
        await Task.Delay(700);
        if (IsVisible) await viewModel.ShowMemoryRainAsync(true);
    }
    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Window_DragMove(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left) DragMove();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainWindowViewModel.ActiveSection)) return;
        var section = ((MainWindowViewModel)DataContext).ActiveSection;
        var sakura = section == "Sakura Jar";
        var memories = section == "Memories";
        RoomView.Visibility = section == "Memory Room" ? Visibility.Visible : Visibility.Collapsed;
        SakuraView.Visibility = sakura ? Visibility.Visible : Visibility.Collapsed;
        MemoriesView.Visibility = memories ? Visibility.Visible : Visibility.Collapsed;
        if (_capsulesView is not null) _capsulesView.Visibility = ((MainWindowViewModel)DataContext).IsCapsulesActive ? Visibility.Visible : Visibility.Collapsed;
        if (_capsulesNavButton is not null) _capsulesNavButton.Visibility = section is "Memory Room" or "Memories" ? Visibility.Visible : Visibility.Collapsed;
        if (memories) Dispatcher.BeginInvoke(AddMemoryDeleteButtons, System.Windows.Threading.DispatcherPriority.Loaded);
        Dispatcher.BeginInvoke(ApplyMemoryDialogActions, System.Windows.Threading.DispatcherPriority.Loaded);
        if (!sakura && !memories)
        {
            Dispatcher.BeginInvoke(WireJarButtons, System.Windows.Threading.DispatcherPriority.Loaded);
            Dispatcher.BeginInvoke(AddJarDeleteButtons, System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    private void AttachPhotoButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp", Title = "Choose a memory photo" };
        if (dialog.ShowDialog(this) == true) ((MainWindowViewModel)DataContext).Editor.SetPhoto(dialog.FileName);
    }

    private void AttachCapsulePhotoButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp", Title = "Choose a capsule photo" };
        if (dialog.ShowDialog(this) == true) ((MainWindowViewModel)DataContext).SetCapsulePhoto(dialog.FileName);
    }

    private void BuildPhase5Ui(Grid root, MainWindowViewModel vm)
    {
        _capsulesView = new Grid { Visibility = Visibility.Collapsed, Background = new SolidColorBrush(Color.FromRgb(33, 22, 45)) };
        _capsulesView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(68) });
        _capsulesView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _capsulesView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
        Panel.SetZIndex(_capsulesView, 18);
        var header = new Border { Background = new SolidColorBrush(Color.FromRgb(43, 28, 56)), Padding = new Thickness(26, 0, 26, 0) };
        var headerGrid = new Grid(); headerGrid.ColumnDefinitions.Add(new ColumnDefinition()); headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var back = new Button { Content = "Memory Room", Style = (Style)FindResource("BackButton"), Command = vm.ShowRoomCommand, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(12, 6, 12, 6), MinWidth = 118 };
        SetChromeHitTest(back);
        var headerLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        headerLeft.Children.Add(back);
        headerLeft.Children.Add(new TextBlock { Text = "TIME CAPSULES", Foreground = (Brush)FindResource("GoldBrush"), FontSize = 11, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) });
        Grid.SetColumn(headerLeft, 0); headerGrid.Children.Add(headerLeft);
        var headerActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var create = new Button { Content = "New capsule", Style = (Style)FindResource("WarmButton"), Command = vm.CreateCapsuleCommand, Margin = new Thickness(0, 0, 10, 0) };
        SetChromeHitTest(create);
        headerActions.Children.Add(create); AddChromeButtons(headerActions);
        Grid.SetColumn(headerActions, 1); headerGrid.Children.Add(headerActions); header.Child = headerGrid;
        Grid.SetRow(header, 0); _capsulesView.Children.Add(header);

        var contentBorder = new Border { Padding = new Thickness(30, 22, 30, 22), Background = new SolidColorBrush(Color.FromRgb(23, 26, 42)) };
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _capsuleListPanel = new StackPanel(); scroll.Content = _capsuleListPanel; contentBorder.Child = scroll;
        Grid.SetRow(contentBorder, 1); _capsulesView.Children.Add(contentBorder);
        var footer = new Border { Background = new SolidColorBrush(Color.FromRgb(43, 28, 56)), Padding = new Thickness(26, 0, 26, 0) };
        var footerText = new TextBlock { Text = "Date-based locks are not encryption or tamper-resistant security.", Foreground = (Brush)FindResource("MutedInkBrush"), VerticalAlignment = VerticalAlignment.Center };
        footer.Child = footerText; Grid.SetRow(footer, 2); _capsulesView.Children.Add(footer);
        root.Children.Add(_capsulesView);
        _capsulesNavButton = new Button
        {
            Content = "Capsules",
            Style = (Style)FindResource("FooterButton"),
            Command = vm.ShowCapsulesCommand,
            ToolTip = "Create and open time capsules"
        };
        var roomMemoryButton = FindVisualChildren<Button>(RoomView)
            .FirstOrDefault(button => string.Equals(button.Content?.ToString(), "Memories", StringComparison.Ordinal));
        if (roomMemoryButton?.Parent is StackPanel footerNavigation)
            footerNavigation.Children.Add(_capsulesNavButton);
        else
            root.Children.Add(_capsulesNavButton);

        BuildCapsuleEditor(root, vm);
        BuildCapsuleDetail(root, vm);
        BuildMemoryRainPanel(root, vm);
        BuildSettingsPanel(root, vm);
        var sharingActions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(28, 0, 0, 72) };
        sharingActions.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsRoomActive)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") });
        var share = new Button { Content = "Share jar", Style = (Style)FindResource("SecondaryButton"), Command = vm.ShareJarCommand, Margin = new Thickness(0, 0, 8, 0), ToolTip = "Export the selected jar as an offline .memoryjar file" };
        var import = new Button { Content = "Import jar", Style = (Style)FindResource("SecondaryButton"), Command = vm.ImportJarCommand, ToolTip = "Import an offline .memoryjar file" };
        SetChromeHitTest(share); SetChromeHitTest(import); sharingActions.Children.Add(share); sharingActions.Children.Add(import); Panel.SetZIndex(sharingActions, 20); root.Children.Add(sharingActions);
    }

    private async Task HandleShareJarAsync(MainWindowViewModel vm)
    {
        var jar = vm.CurrentJar ?? vm.Jars.FirstOrDefault()?.Jar;
        if (jar is null) { MessageBox.Show(this, "Create or open a jar before sharing it.", "Share jar", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var options = ShowShareOptions(vm, jar);
        if (options is null) return;
        var dialog = new SaveFileDialog { Filter = "Memory Jar (*.memoryjar)|*.memoryjar", AddExtension = true, DefaultExt = ".memoryjar", OverwritePrompt = true, FileName = $"{SanitizeFileName(jar.Name)}-{DateTime.Now:yyyyMMdd-HHmmss}.memoryjar" };
        if (dialog.ShowDialog(this) != true) return;
        try { await vm.ExportJarAsync(dialog.FileName, options); MessageBox.Show(this, "The Memory Jar package was exported successfully. It is portable JSON data, not encryption.", "Jar exported", MessageBoxButton.OK, MessageBoxImage.Information); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not export jar", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async Task HandleImportJarAsync(MainWindowViewModel vm)
    {
        var dialog = new OpenFileDialog { Filter = "Memory Jar (*.memoryjar)|*.memoryjar", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var preview = await vm.PreviewSharedJarAsync(dialog.FileName);
            var gift = preview.Manifest.Gift;
            var summary = $"{preview.Manifest.JarName}\nTheme: {preview.Manifest.Theme}\nMemories: {preview.Manifest.MemoryCount}\nPhotos: {preview.AttachmentCount}\nOpened capsules: {preview.Manifest.CapsuleCount}";
            if (gift is not null) summary += $"\n\nGift from {gift.SenderDisplayName}:\n{gift.PersonalMessage}";
            summary += "\n\nImport this offline package?";
            if (MessageBox.Show(this, summary, gift is null ? "Preview Memory Jar" : "Gift Memory Jar", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes) return;
            await vm.ImportJarAsync(preview, preview.Manifest.JarName);
            MessageBox.Show(this, gift is null ? "Jar imported successfully." : "Gift unwrapped successfully.", "Import complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not import jar", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private JarShareOptions? ShowShareOptions(MainWindowViewModel vm, Jar jar)
    {
        var window = new Window { Owner = this, Title = "Share Memory Jar", Width = 430, Height = 520, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, Background = (Brush)FindResource("CreamBrush") };
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = $"Share {jar.Name}", FontSize = 22, Foreground = (Brush)FindResource("PlumBrush"), FontWeight = FontWeights.SemiBold });
        var mode = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 16, 0, 8), ItemsSource = Enum.GetValues<JarShareMode>() }; mode.SelectedItem = JarShareMode.EntireJar; stack.Children.Add(mode);
        var photos = new CheckBox { Content = "Include local photos", IsChecked = true, Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 5, 0, 5) }; stack.Children.Add(photos);
        var spirit = new CheckBox { Content = "Include Memory Spirit", IsChecked = true, Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 5, 0, 5) }; stack.Children.Add(spirit);
        var capsules = new CheckBox { Content = "Include opened Time Capsules", IsChecked = true, Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 5, 0, 12) }; stack.Children.Add(capsules);
        var memoryChecks = new List<(Guid Id, CheckBox Check)>();
        var selectedPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 10) };
        selectedPanel.Children.Add(new TextBlock { Text = "Memories to include", Foreground = (Brush)FindResource("PlumBrush"), Margin = new Thickness(0, 0, 0, 4) });
        foreach (var memory in vm.CurrentMemories.Where(item => item.JarId == jar.Id)) { var check = new CheckBox { Content = memory.Title, IsChecked = true, Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 2, 0, 2) }; memoryChecks.Add((memory.Id, check)); selectedPanel.Children.Add(check); }
        stack.Children.Add(selectedPanel);
        var sender = new TextBox { Style = (Style)FindResource("DialogTextBox"), ToolTip = "Sender name", Text = "A friend" }; var recipient = new TextBox { Style = (Style)FindResource("DialogTextBox"), ToolTip = "Recipient name" }; var message = new TextBox { Style = (Style)FindResource("DialogTextBox"), AcceptsReturn = true, Height = 72, TextWrapping = TextWrapping.Wrap, ToolTip = "Personal message" };
        var giftFields = new StackPanel { Visibility = Visibility.Collapsed }; giftFields.Children.Add(new TextBlock { Text = "Gift details", Foreground = (Brush)FindResource("PlumBrush") }); giftFields.Children.Add(sender); giftFields.Children.Add(recipient); giftFields.Children.Add(message); stack.Children.Add(giftFields);
        mode.SelectionChanged += (_, _) => { giftFields.Visibility = mode.SelectedItem is JarShareMode.Gift ? Visibility.Visible : Visibility.Collapsed; selectedPanel.Visibility = mode.SelectedItem is JarShareMode.SelectedMemories ? Visibility.Visible : Visibility.Collapsed; };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) }; var cancel = new Button { Content = "Cancel", Style = (Style)FindResource("SecondaryButton"), Margin = new Thickness(0, 0, 8, 0) }; cancel.Click += (_, _) => window.DialogResult = false; var export = new Button { Content = "Continue", Style = (Style)FindResource("PrimaryButton") }; export.Click += (_, _) => window.DialogResult = true; actions.Children.Add(cancel); actions.Children.Add(export); stack.Children.Add(actions); window.Content = stack;
        if (window.ShowDialog() != true) return null;
        var selectedMode = mode.SelectedItem is JarShareMode value ? value : JarShareMode.EntireJar;
        return new JarShareOptions { Mode = selectedMode, SelectedMemoryIds = memoryChecks.Where(item => item.Check.IsChecked == true).Select(item => item.Id).ToList(), IncludePhotos = photos.IsChecked == true, IncludeSpirit = spirit.IsChecked == true, IncludeOpenedCapsules = capsules.IsChecked == true, Gift = selectedMode == JarShareMode.Gift ? new GiftMetadata { SenderDisplayName = sender.Text.Trim(), RecipientDisplayName = recipient.Text.Trim(), PersonalMessage = message.Text.Trim() } : null };
    }

    private static string SanitizeFileName(string value) { foreach (var invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_'); return string.IsNullOrWhiteSpace(value) ? "memoryjar" : value; }

    private bool _themeGalleryBuilt;
    private void BuildThemeGallery(MainWindowViewModel vm)
    {
        if (_themeGalleryBuilt) return;
        var heading = FindVisualChildren<TextBlock>(this).FirstOrDefault(text => text.Text == "Create a new jar");
        var dialogStack = heading is null ? null : FindVisualParent<StackPanel>(heading);
        if (dialogStack is null) return;

        var gallery = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 4) };
        var cards = new List<Button>();
        var suppressGalleryClick = false;
        foreach (var definition in vm.ThemeOptions)
        {
            var card = new Button
            {
                Tag = definition.Theme,
                Width = 108,
                Height = 168,
                Margin = new Thickness(0, 0, 2, 0),
                Padding = new Thickness(4),
                Style = (Style)FindResource("SecondaryButton"),
                ToolTip = definition.Description
            };
            var content = new StackPanel();
            if (PrepareThumbnail(new AssetLoader().Load(definition.ThumbnailPath)) is { } thumbnail)
                content.Children.Add(new Image { Source = thumbnail, Width = 76, Height = 92, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center });
            else
                content.Children.Add(new Border { Width = 76, Height = 92, Background = new SolidColorBrush(Color.FromRgb(28, 27, 64)), Child = new TextBlock { Text = "Artwork pending", Foreground = (Brush)FindResource("MutedInkBrush"), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
            content.Children.Add(new TextBlock { Text = definition.DisplayName, Foreground = (Brush)FindResource("CreamBrush"), FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, Margin = new Thickness(0, 3, 0, 0) });
            content.Children.Add(new TextBlock { Text = definition.Description, Foreground = (Brush)FindResource("MutedInkBrush"), FontSize = 8.5, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxHeight = 24 });
            card.Content = content;
            card.Click += (_, _) =>
            {
                if (suppressGalleryClick) { suppressGalleryClick = false; return; }
                vm.SelectJarTheme((JarTheme)card.Tag);
                foreach (var other in cards) other.BorderBrush = (JarTheme)other.Tag == vm.JarThemeDraft ? (Brush)FindResource("GoldBrush") : (Brush)FindResource("LavenderBrush");
            };
            cards.Add(card);
            gallery.Children.Add(card);
        }
        var galleryScroll = new ScrollViewer
        {
            Width = 440,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = false,
            PanningMode = PanningMode.HorizontalOnly,
            PanningDeceleration = 0.001,
            PanningRatio = 1.15,
            Margin = new Thickness(0, 0, 0, 6),
            Content = gallery
        };
        var pointerDown = new Point();
        var startingOffset = 0d;
        var draggingGallery = false;
        galleryScroll.PreviewMouseLeftButtonDown += (_, e) =>
        {
            pointerDown = e.GetPosition(galleryScroll);
            startingOffset = galleryScroll.HorizontalOffset;
            draggingGallery = false;
        };
        galleryScroll.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed) return;
            var current = e.GetPosition(galleryScroll);
            var distance = current.X - pointerDown.X;
            if (!draggingGallery && Math.Abs(distance) < SystemParameters.MinimumHorizontalDragDistance) return;
            if (!draggingGallery)
            {
                draggingGallery = true;
                galleryScroll.CaptureMouse();
            }
            galleryScroll.ScrollToHorizontalOffset(startingOffset - distance);
            e.Handled = true;
        };
        galleryScroll.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (!draggingGallery) return;
            suppressGalleryClick = true;
            draggingGallery = false;
            galleryScroll.ReleaseMouseCapture();
            e.Handled = true;
        };
        dialogStack.Children.Insert(Math.Min(3, dialogStack.Children.Count), galleryScroll);
        _themeGalleryBuilt = true;
        foreach (var card in cards) card.BorderBrush = (JarTheme)card.Tag == vm.JarThemeDraft ? (Brush)FindResource("GoldBrush") : (Brush)FindResource("LavenderBrush");
    }

    private void ApplyThemeThumbnails()
    {
        var loader = new AssetLoader();
        foreach (var button in FindVisualChildren<Button>(RoomView))
        {
            if (button.DataContext is not JarShelfItem item) continue;
            var image = FindVisualChildren<Image>(button).FirstOrDefault();
            if (image is not null)
            {
                image.Width = ShelfLayout.JarThumbnailWidth;
                image.Height = ShelfLayout.JarThumbnailHeightPixels;
                image.Source = PrepareThumbnail(loader.Load(WorldThemeRegistry.Get(item.Jar.Theme).ThumbnailPath));
            }
            button.Width = ShelfLayout.JarContainerWidth;
            button.SetBinding(ToolTipProperty, new Binding(nameof(JarShelfItem.ThemeDisplayName)));
            var themeLabel = FindVisualChildren<TextBlock>(button).FirstOrDefault(text => text.Text == "Sakura garden");
            if (themeLabel is not null) themeLabel.Visibility = Visibility.Collapsed;
        }
    }

    private void ApplyRoomVisualPolish()
    {
        var viewbox = FindVisualChild<Viewbox>(RoomView);
        if (viewbox is null) return;
        RenderOptions.SetBitmapScalingMode(viewbox, BitmapScalingMode.NearestNeighbor);
        if (FindVisualParent<Grid>(viewbox) is { } scene)
            scene.Background = new SolidColorBrush(Color.FromRgb(33, 22, 45));

        foreach (var text in FindVisualChildren<TextBlock>(RoomView))
        {
            if (text.Text is not ("A quiet place for the moments you keep" or "Choose a jar to step inside its little world.")) continue;
            if (FindVisualParent<StackPanel>(text) is { } header)
            {
                header.Background = new SolidColorBrush(Color.FromArgb(235, 43, 28, 56));
            }
        }
    }

    private static BitmapSource? PrepareThumbnail(ImageSource? source)
    {
        if (source is not BitmapSource bitmap || bitmap.PixelWidth == 0 || bitmap.PixelHeight == 0) return null;
        var bytesPerPixel = Math.Max(1, bitmap.Format.BitsPerPixel / 8);
        if (bytesPerPixel < 4) return bitmap;
        var stride = bitmap.PixelWidth * bytesPerPixel;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        var minX = bitmap.PixelWidth;
        var minY = bitmap.PixelHeight;
        var maxX = -1;
        var maxY = -1;
        for (var y = 0; y < bitmap.PixelHeight; y++)
        {
            for (var x = 0; x < bitmap.PixelWidth; x++)
            {
                if (pixels[y * stride + x * bytesPerPixel + bytesPerPixel - 1] <= 8) continue;
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
        }
        if (maxX < minX || maxY < minY) return bitmap;
        var cropped = new CroppedBitmap(bitmap, new Int32Rect(minX, minY, maxX - minX + 1, maxY - minY + 1));
        cropped.Freeze();
        return cropped;
    }

    private void AddChromeButtons(Panel panel)
    {
        var min = new Button { ToolTip = "Minimize", Style = (Style)FindResource("ChromeButton"), Content = "—" };
        min.Click += MinimizeButton_Click;
        var max = new Button { ToolTip = "Maximize", Style = (Style)FindResource("ChromeButton"), Content = "□" };
        max.Click += MaximizeButton_Click;
        var close = new Button { ToolTip = "Close", Style = (Style)FindResource("CloseButton"), Content = "×" };
        SetChromeHitTest(min);
        SetChromeHitTest(max);
        SetChromeHitTest(close);
        close.Click += CloseButton_Click;
        panel.Children.Add(min); panel.Children.Add(max); panel.Children.Add(close);
    }

    private static void SetChromeHitTest(Button button) =>
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(button, true);

    private Border OverlayBorder(double width)
    {
        return new Border { Width = width, MaxHeight = 680, Background = (Brush)FindResource("CreamBrush"), BorderBrush = new SolidColorBrush(Color.FromRgb(207, 167, 176)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(24), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    }

    private void BuildCapsuleEditor(Grid root, MainWindowViewModel vm)
    {
        var overlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(245, 20, 12, 28)), Visibility = Visibility.Collapsed };
        overlay.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsCapsuleEditorOpen)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") });
        Panel.SetZIndex(overlay, 30);
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "Seal a time capsule", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 24, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock { Text = "The date lock is a gentle ritual, not encryption.", Foreground = new SolidColorBrush(Color.FromRgb(129, 118, 143)), Margin = new Thickness(0, 5, 0, 18) });
        stack.Children.Add(new TextBlock { Text = "TITLE", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 10, FontWeight = FontWeights.Bold });
        var title = new TextBox { Style = (Style)FindResource("DialogTextBox"), Margin = new Thickness(0, 5, 0, 12) }; title.SetBinding(TextBox.TextProperty, new Binding(nameof(MainWindowViewModel.CapsuleTitleDraft)) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }); stack.Children.Add(title);
        stack.Children.Add(new TextBlock { Text = "UNLOCK DATE", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 10, FontWeight = FontWeights.Bold });
        var date = new DatePicker { Style = (Style)FindResource("CozyDatePicker"), Margin = new Thickness(0, 5, 0, 12) }; date.SetBinding(DatePicker.SelectedDateProperty, new Binding(nameof(MainWindowViewModel.CapsuleUnlockDateDraft)) { Mode = BindingMode.TwoWay }); stack.Children.Add(date);
        stack.Children.Add(new TextBlock { Text = "LETTER", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 10, FontWeight = FontWeights.Bold });
        var content = new TextBox { Style = (Style)FindResource("DialogTextBox"), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 150, Margin = new Thickness(0, 5, 0, 12) }; content.SetBinding(TextBox.TextProperty, new Binding(nameof(MainWindowViewModel.CapsuleContentDraft)) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }); stack.Children.Add(content);
        var photo = new Button { Content = "Choose photo (optional)", Style = (Style)FindResource("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Left }; photo.Click += AttachCapsulePhotoButton_Click; stack.Children.Add(photo);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        actions.Children.Add(new Button { Content = "Cancel", Style = (Style)FindResource("SecondaryButton"), Command = vm.CloseCapsuleEditorCommand, Margin = new Thickness(0, 0, 8, 0) });
        actions.Children.Add(new Button { Content = "Seal capsule", Style = (Style)FindResource("PrimaryButton"), Command = vm.SaveCapsuleCommand }); stack.Children.Add(actions);
        var border = OverlayBorder(650); border.Child = stack; overlay.Children.Add(border); root.Children.Add(overlay);
    }

    private void BuildCapsuleDetail(Grid root, MainWindowViewModel vm)
    {
        var overlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(245, 20, 12, 28)), Visibility = Visibility.Collapsed };
        overlay.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsCapsuleDetailOpen)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") }); Panel.SetZIndex(overlay, 29);
        var stack = new StackPanel();
        var title = new TextBlock { Foreground = (Brush)FindResource("PlumBrush"), FontSize = 25, FontWeight = FontWeights.SemiBold }; title.SetBinding(TextBlock.TextProperty, new Binding("SelectedCapsule.Title")); stack.Children.Add(title);
        var status = new TextBlock { Foreground = (Brush)FindResource("PinkBrush"), Margin = new Thickness(0, 5, 0, 18) }; status.SetBinding(TextBlock.TextProperty, new Binding("SelectedCapsule.UnlockDateLocal") { StringFormat = "Unlock date: {0:d MMM yyyy}" }); stack.Children.Add(status);
        var content = new TextBlock { Foreground = (Brush)FindResource("InkBrush"), TextWrapping = TextWrapping.Wrap, FontSize = 15, LineHeight = 24 }; content.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.SelectedCapsuleContent))); stack.Children.Add(content);
        var close = new Button { Content = "Close", Style = (Style)FindResource("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0), Command = vm.CloseCapsuleDetailCommand }; stack.Children.Add(close);
        var border = OverlayBorder(650); border.Child = stack; overlay.Children.Add(border); root.Children.Add(overlay);
    }

    private void BuildMemoryRainPanel(Grid root, MainWindowViewModel vm)
    {
        var overlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(210, 20, 12, 28)), Visibility = Visibility.Collapsed };
        overlay.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsMemoryRainOpen)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") }); Panel.SetZIndex(overlay, 28);
        var stack = new StackPanel(); stack.Children.Add(new TextBlock { Text = "A memory is drifting back", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 23, FontWeight = FontWeights.SemiBold });
        var title = new TextBlock { Foreground = (Brush)FindResource("PinkBrush"), FontSize = 17, Margin = new Thickness(0, 12, 0, 4) }; title.SetBinding(TextBlock.TextProperty, new Binding("MemoryRainCandidate.Title")); stack.Children.Add(title);
        var notice = new TextBlock { Foreground = (Brush)FindResource("InkBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 12) };
        notice.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.MemoryRainNotice)));
        stack.Children.Add(notice);
        var date = new TextBlock { Foreground = (Brush)FindResource("MutedInkBrush"), FontSize = 11 }; date.SetBinding(TextBlock.TextProperty, new Binding("MemoryRainCandidate.EventDate") { StringFormat = "{0:d MMM yyyy}" }); stack.Children.Add(date);
        var preview = new TextBlock { Foreground = (Brush)FindResource("InkBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 18) }; preview.SetBinding(TextBlock.TextProperty, new Binding("MemoryRainCandidate.Content")); stack.Children.Add(preview);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(new Button { Content = "Visit random memory", Style = (Style)FindResource("PrimaryButton"), Command = vm.RevisitMemoryRainCommand, Margin = new Thickness(0, 0, 8, 0) });
        actions.Children.Add(new Button { Content = "Maybe later", Style = (Style)FindResource("SecondaryButton"), Command = vm.MaybeLaterMemoryRainCommand, Margin = new Thickness(0, 0, 8, 0) });
        actions.Children.Add(new Button { Content = "Do not resurface", Style = (Style)FindResource("SecondaryButton"), Command = vm.ExcludeMemoryRainCommand }); stack.Children.Add(actions);
        var border = OverlayBorder(560); border.Child = stack; overlay.Children.Add(border); root.Children.Add(overlay);
    }

    private void BuildSettingsPanel(Grid root, MainWindowViewModel vm)
    {
        var settingsButton = new Button { Content = "Settings", Style = (Style)FindResource("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 30, 70), Command = vm.OpenSettingsCommand };
        settingsButton.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsRoomActive)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") });
        Panel.SetZIndex(settingsButton, 19); root.Children.Add(settingsButton);
        var overlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(245, 20, 12, 28)), Visibility = Visibility.Collapsed };
        overlay.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsSettingsOpen)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") }); Panel.SetZIndex(overlay, 31);
        var stack = new StackPanel(); stack.Children.Add(new TextBlock { Text = "Settings", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 24, FontWeight = FontWeights.SemiBold });
        var rain = new CheckBox { Content = "Enable automatic Memory Rain", Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 18, 0, 12) }; rain.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(MainWindowViewModel.EnableAutomaticMemoryRainSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(rain);
        stack.Children.Add(new TextBlock { Text = "World time mode", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var mode = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 4, 0, 10) }; mode.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainWindowViewModel.WorldTimeModes))); mode.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(MainWindowViewModel.WorldTimeModeSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(mode);
        stack.Children.Add(new TextBlock { Text = "Fixed period", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var period = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 4, 0, 10) }; period.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainWindowViewModel.WorldTimePeriods))); period.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(MainWindowViewModel.FixedWorldTimePeriodSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(period);
        stack.Children.Add(new TextBlock { Text = "Animation FPS", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var fps = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 4, 0, 10) }; fps.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainWindowViewModel.FpsOptions))); fps.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(MainWindowViewModel.TargetFpsSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(fps);
        var reduced = new CheckBox { Content = "Reduced motion", Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 4, 0, 10) }; reduced.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(MainWindowViewModel.ReducedMotionSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(reduced);
        stack.Children.Add(new TextBlock { Text = "Audio", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
        AddVolumeControl(stack, "Master volume", nameof(MainWindowViewModel.MasterVolumeSetting), vm);
        AddVolumeControl(stack, "Music volume", nameof(MainWindowViewModel.MusicVolumeSetting), vm);
        AddVolumeControl(stack, "Ambient volume", nameof(MainWindowViewModel.AmbientVolumeSetting), vm);
        AddVolumeControl(stack, "Sound effects volume", nameof(MainWindowViewModel.EffectsVolumeSetting), vm);
        var mute = new CheckBox { Content = "Mute all audio", Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 4, 0, 6) }; mute.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(MainWindowViewModel.GlobalMuteSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(mute);
        var pauseAudio = new CheckBox { Content = "Pause audio when minimized", Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 0, 0, 14) }; pauseAudio.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(MainWindowViewModel.PauseAudioWhenMinimizedSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(pauseAudio);
        stack.Children.Add(new TextBlock { Text = "Backup & restore", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
        var backupActions = new StackPanel { Orientation = Orientation.Horizontal };
        backupActions.Children.Add(new Button { Content = "Backup now", Style = (Style)FindResource("PrimaryButton"), Command = vm.BackupNowCommand, Margin = new Thickness(0, 0, 8, 0) });
        backupActions.Children.Add(new Button { Content = "Restore backup", Style = (Style)FindResource("SecondaryButton"), Command = vm.RestoreBackupCommand, Margin = new Thickness(0, 0, 8, 0) });
        backupActions.Children.Add(new Button { Content = "Open folder", Style = (Style)FindResource("SecondaryButton"), Command = vm.OpenBackupFolderCommand }); stack.Children.Add(backupActions);
        stack.Children.Add(new TextBlock { Text = "Automatic backups", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11, Margin = new Thickness(0, 10, 0, 2) });
        var autoBackup = new CheckBox { Content = "Enable automatic backups", Foreground = (Brush)FindResource("InkBrush"), Margin = new Thickness(0, 0, 0, 4) }; autoBackup.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(MainWindowViewModel.AutomaticBackupsEnabledSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(autoBackup);
        stack.Children.Add(new TextBlock { Text = "Frequency", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var frequency = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 2, 0, 6) }; frequency.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainWindowViewModel.AutomaticBackupFrequencies))); frequency.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(MainWindowViewModel.AutomaticBackupFrequencySetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(frequency);
        stack.Children.Add(new TextBlock { Text = "Retention count", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var retention = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 2, 0, 6) }; retention.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainWindowViewModel.BackupRetentionOptions))); retention.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(MainWindowViewModel.AutomaticBackupRetentionSetting)) { Mode = BindingMode.TwoWay }); stack.Children.Add(retention);
        stack.Children.Add(new TextBlock { Text = "Backup destination", Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var destination = new TextBox { Style = (Style)FindResource("DialogTextBox"), Margin = new Thickness(0, 2, 0, 4) }; destination.SetBinding(TextBox.TextProperty, new Binding(nameof(MainWindowViewModel.BackupDestinationSetting)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }); stack.Children.Add(destination);
        var settingsHintBrush = new SolidColorBrush(Color.FromRgb(96, 70, 111));
        var size = new TextBlock { Foreground = settingsHintBrush, FontSize = 11, Margin = new Thickness(0, 2, 0, 2) }; size.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.PersistentDataSizeText))); stack.Children.Add(size);
        var status = new TextBlock { Foreground = settingsHintBrush, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) }; status.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.BackupStatus))); stack.Children.Add(status);
        var history = new TextBlock { Foreground = settingsHintBrush, FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 14) }; history.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.BackupHistoryText))); stack.Children.Add(history);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(new Button { Content = "Restore defaults", Style = (Style)FindResource("SecondaryButton"), Command = vm.RestoreDefaultSettingsCommand, Margin = new Thickness(0, 0, 8, 0) });
        actions.Children.Add(new Button { Content = "Cancel", Style = (Style)FindResource("SecondaryButton"), Command = vm.CloseSettingsCommand, Margin = new Thickness(0, 0, 8, 0) });
        actions.Children.Add(new Button { Content = "Save settings", Style = (Style)FindResource("PrimaryButton"), Command = vm.SaveSettingsCommand }); stack.Children.Add(actions);
        foreach (var checkBox in stack.Children.OfType<CheckBox>()) checkBox.Style = (Style)FindResource("CozyCheckBox");
        var border = OverlayBorder(560); border.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack }; overlay.Children.Add(border); root.Children.Add(overlay);
    }

    private void AddVolumeControl(StackPanel stack, string label, string propertyName, MainWindowViewModel vm)
    {
        stack.Children.Add(new TextBlock { Text = label, Foreground = (Brush)FindResource("PlumBrush"), FontSize = 11 });
        var slider = new Slider { Minimum = 0, Maximum = 1, TickFrequency = .1, IsSnapToTickEnabled = false, Margin = new Thickness(0, 2, 0, 6), Height = 24 };
        slider.SetBinding(Slider.ValueProperty, new Binding(propertyName) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        stack.Children.Add(slider);
    }

    private async Task HandleBackupNowAsync(MainWindowViewModel vm)
    {
        var dialog = new SaveFileDialog { Filter = "Memory backup (*.memorybackup)|*.memorybackup", AddExtension = true, DefaultExt = ".memorybackup", OverwritePrompt = true, FileName = $"memoryjar-{DateTime.Now:yyyyMMdd-HHmmss}.memorybackup", InitialDirectory = vm.BackupDestinationSetting };
        if (dialog.ShowDialog(this) == true) await vm.CreateBackupAsync(dialog.FileName);
    }

    private async Task HandleRestoreBackupAsync(MainWindowViewModel vm)
    {
        var dialog = new OpenFileDialog { Filter = "Memory backup (*.memorybackup)|*.memorybackup", CheckFileExists = true, InitialDirectory = vm.BackupDestinationSetting };
        if (dialog.ShowDialog(this) == true) await vm.RestoreBackupAsync(dialog.FileName);
    }

    private static void OpenBackupFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }

    private void RenderCapsules()
    {
        if (_capsuleListPanel is null) return;
        var vm = (MainWindowViewModel)DataContext;
        _capsuleListPanel.Children.Clear();
        if (vm.Capsules.Count == 0)
        {
            _capsuleListPanel.Children.Add(new TextBlock { Text = "No time capsules yet", FontSize = 26, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("CreamBrush"), HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 150, 0, 0) });
            _capsuleListPanel.Children.Add(new TextBlock { Text = "Seal a small letter for a future version of you.", FontSize = 14, Foreground = (Brush)FindResource("MutedInkBrush"), HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 10, 0, 24) });
            var emptyCreate = new Button { Content = "Create your first capsule", Style = (Style)FindResource("WarmButton"), Command = vm.CreateCapsuleCommand, HorizontalAlignment = HorizontalAlignment.Center };
            SetChromeHitTest(emptyCreate);
            _capsuleListPanel.Children.Add(emptyCreate);
            return;
        }
        foreach (var capsule in vm.Capsules.OrderByDescending(item => item.CreatedAtUtc))
        {
            var row = new Border { Background = new SolidColorBrush(Color.FromRgb(53, 38, 66)), BorderBrush = new SolidColorBrush(Color.FromRgb(115, 87, 126)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 10) };
            var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new StackPanel(); text.Children.Add(new TextBlock { Text = capsule.Title, FontSize = 17, FontWeight = FontWeights.SemiBold });
            text.Children.Add(new TextBlock { Text = vm.CapsuleStatus(capsule), Foreground = (Brush)FindResource("GoldBrush"), Margin = new Thickness(0, 5, 0, 0) });
            Grid.SetColumn(text, 0); grid.Children.Add(text);
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var open = new Button { Content = capsule.IsUnlocked ? "Open" : "Sealed", Style = (Style)FindResource(capsule.IsUnlocked ? "PrimaryButton" : "SecondaryButton"), Command = vm.OpenCapsuleCommand, CommandParameter = capsule, Margin = new Thickness(0, 0, 8, 0) };
            var delete = new Button { Content = "Delete", Style = (Style)FindResource("DeleteActionButton"), Tag = capsule };
            delete.Click += CapsuleDeleteButton_Click;
            actions.Children.Add(open); actions.Children.Add(delete); Grid.SetColumn(actions, 1); grid.Children.Add(actions); row.Child = grid; _capsuleListPanel.Children.Add(row);
        }
    }

    private async void CapsuleDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not TimeCapsule capsule) return;
        if (MessageBox.Show(this, $"Delete '{capsule.Title}'?", "Delete capsule", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { await ((MainWindowViewModel)DataContext).DeleteCapsuleAsyncForUi(capsule); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not delete capsule", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void AddJarDeleteButtons()
    {
        if (_roomArtwork is null) return;
        var layer = _roomArtwork.Children.OfType<Canvas>().FirstOrDefault(canvas => canvas.Tag as string == "JarDeleteLayer");
        if (layer is null)
        {
            layer = new Canvas
            {
                Tag = "JarDeleteLayer",
                IsHitTestVisible = true,
                IsEnabled = true,
                Width = 1600,
                Height = 900,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            Panel.SetZIndex(layer, 1000);
            _roomArtwork.Children.Add(layer);
        }
        layer.Children.Clear();
        _jarDeleteButtons.Clear();
        var viewModel = (MainWindowViewModel)DataContext;
        foreach (var item in viewModel.VisibleJars)
        {
            var slot = ShelfLayout.PositionFor(item.Slot);
            var button = new Button
            {
                Tag = "RuntimeJarDelete",
                Content = "×",
                Width = 28,
                Height = 28,
                Padding = new Thickness(0),
                ToolTip = $"Delete {item.Name}",
                Style = (Style)FindResource("JarDeleteIconButton"),
                DataContext = item,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(button, 1001);
            button.Click += DeleteJarButton_Click;
            button.MouseEnter += JarDeleteButton_MouseEnter;
            button.MouseLeave += JarDeleteButton_MouseLeave;
            Canvas.SetLeft(button, slot.X * 1600 + 132);
            Canvas.SetTop(button, slot.Y * 900 + 6);
            layer.Children.Add(button);
            _jarDeleteButtons[item.Jar.Id] = button;
        }
    }

    private void AddMemoryDeleteButtons()
    {
        var viewModel = (MainWindowViewModel)DataContext;
        foreach (var itemButton in FindVisualChildren<Button>(MemoriesView).Where(button => button.DataContext is MemoryListItem))
        {
            var actionPanel = FindVisualParent<StackPanel>(itemButton);
            if (actionPanel is null || actionPanel.Children.OfType<Button>().Any(button => Equals(button.Tag, "RuntimeMemoryDelete"))) continue;
            var deleteButton = new Button
            {
                Tag = "RuntimeMemoryDelete",
                Content = "Delete",
                Margin = new Thickness(0, 0, 6, 0),
                Style = (Style)FindResource("DeleteActionButton"),
                Command = viewModel.DeleteMemoryCommand,
                CommandParameter = ((MemoryListItem)itemButton.DataContext).Memory
            };
            actionPanel.Children.Add(deleteButton);
        }
    }

    private void ApplyMemoryDialogActions()
    {
        var viewModel = (MainWindowViewModel)DataContext;
        foreach (var textBlock in FindVisualChildren<TextBlock>(this))
        {
            var binding = BindingOperations.GetBinding(textBlock, TextBlock.TextProperty);
            if (binding?.Path?.Path == "SelectedMemory.Tags")
                textBlock.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.SelectedMemoryTags)) { StringFormat = "Tags: {0}" });
        }
        foreach (var button in FindVisualChildren<Button>(this))
        {
            if (ReferenceEquals(button.Command, viewModel.DeleteMemoryCommand) || string.Equals(button.Content?.ToString(), "Delete memory", StringComparison.OrdinalIgnoreCase))
            {
                button.Style = (Style)FindResource("DeleteActionButton");
                button.MinWidth = 100;
            }
            else if (ReferenceEquals(button.Command, viewModel.CloseDetailCommand))
            {
                button.Content = "Close memory";
                button.Style = (Style)FindResource("SecondaryButton");
                button.Width = 120;
                button.Height = 34;
                button.HorizontalAlignment = HorizontalAlignment.Right;
                button.Padding = new Thickness(12, 7, 12, 7);
            }
        }
    }

    private void WireJarButtons()
    {
        foreach (var button in FindVisualChildren<Button>(RoomView).Where(item => item.DataContext is JarShelfItem && !ReferenceEquals(item, _jarDragElement)))
        {
            if (!_wiredJarButtons.Add(button)) continue;
            button.PreviewMouseLeftButtonUp += Jar_MouseLeftButtonUp;
            button.MouseEnter += JarButton_MouseEnter;
            button.MouseLeave += JarButton_MouseLeave;
        }
    }

    private void JarButton_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is JarShelfItem item && _jarDeleteButtons.TryGetValue(item.Jar.Id, out var deleteButton))
            deleteButton.Visibility = Visibility.Visible;
    }

    private void JarButton_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is JarShelfItem item)
            ScheduleJarDeleteVisibility(item);
    }

    private void JarDeleteButton_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is UIElement element) element.Visibility = Visibility.Visible;
    }

    private void JarDeleteButton_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is JarShelfItem item)
            ScheduleJarDeleteVisibility(item);
    }

    private void ScheduleJarDeleteVisibility(JarShelfItem item)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!_jarDeleteButtons.TryGetValue(item.Jar.Id, out var deleteButton)) return;
            var jarButton = FindVisualChildren<Button>(RoomView).FirstOrDefault(button => ReferenceEquals(button.DataContext, item) && !Equals(button.Tag, "RuntimeJarDelete"));
            if (jarButton is null || (!jarButton.IsMouseOver && !deleteButton.IsMouseOver)) deleteButton.Visibility = Visibility.Collapsed;
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private async void DeleteJarButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not JarShelfItem item) return;
        var answer = MessageBox.Show(this, $"Delete '{item.Name}' and all memories inside it?", "Delete jar", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;
        try { await ((MainWindowViewModel)DataContext).DeleteJarAsync(item); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not delete jar", MessageBoxButton.OK, MessageBoxImage.Error); }
        e.Handled = true;
    }

    private void World_MemoryHovered(object sender, MemoryInteractionEventArgs e) => ((MainWindowViewModel)DataContext).SetHoveredMemory(e.Memory);
    private void World_MemoryClicked(object sender, MemoryInteractionEventArgs e) { if (e.Memory is not null) ((MainWindowViewModel)DataContext).OpenMemoryFromWorld(e.Memory); }
    private void World_CapsuleHovered(object? sender, CapsuleInteractionEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        element.ToolTip = e.Capsule is null ? null : $"{e.Capsule.Title}\n{((MainWindowViewModel)DataContext).CapsuleStatus(e.Capsule)}";
    }
    private void World_CapsuleClicked(object? sender, CapsuleInteractionEventArgs e)
    {
        if (e.Capsule is not null) ((MainWindowViewModel)DataContext).OpenCapsuleCommand.Execute(e.Capsule);
    }

    private async void World_SpiritClicked(object? sender, EventArgs e)
    {
        try { await ((MainWindowViewModel)DataContext).InteractWithSpiritAsync(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Spirit interaction", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void World_SpiritActivityChanged(object? sender, EventArgs e) => ((MainWindowViewModel)DataContext).NotifySpiritActivityChanged();
    private void ViewModel_SpiritReactionRequested(object? sender, SpiritReactionEventArgs e) => _world?.TriggerSpiritReaction(e.Activity);

    private void BuildSpiritPanel(SakuraJarWorldControl world, MainWindowViewModel viewModel)
    {
        var host = FindVisualParent<Grid>(world);
        if (host is null) return;
        var spiritButton = new Button
        {
            Content = "Spirit profile",
            Style = (Style)FindResource("SpiritProfileButton"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 22, 22),
            Command = viewModel.OpenSpiritProfileCommand
        };
        Panel.SetZIndex(spiritButton, 8);
        host.Children.Add(spiritButton);

        var worldTime = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(220, 38, 27, 53)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(137, 106, 141)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 6, 10, 6),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(22, 0, 0, 22)
        };
        var worldTimeText = new TextBlock { Foreground = (Brush)FindResource("CreamBrush"), FontSize = 11 };
        worldTimeText.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.WorldPeriodText)));
        worldTime.Child = worldTimeText;
        Panel.SetZIndex(worldTime, 8);

        var rainButton = new Button
        {
            Content = "Visit random memory",
            Style = (Style)FindResource("SecondaryButton"),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(22, 70, 0, 0),
            Command = viewModel.ManualMemoryRainCommand
        };
        Panel.SetZIndex(rainButton, 8);
        host.Children.Add(rainButton);

        var profile = new Border
        {
            Width = 360,
            Background = new SolidColorBrush(Color.FromArgb(244, 48, 36, 61)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(242, 199, 125)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(18),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 70, 22, 0),
            Visibility = Visibility.Collapsed
        };
        profile.SetBinding(VisibilityProperty, new Binding(nameof(MainWindowViewModel.IsSpiritProfileOpen)) { Converter = (BooleanToVisibilityConverter)FindResource("BoolToVisibility") });
        Panel.SetZIndex(profile, 20);
        var stack = new StackPanel();
        var portrait = new Image { Width = 72, Height = 72, Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left };
        if (new AssetLoader().Load(AssetCatalog.RabbitSheet) is BitmapSource sheet)
        {
            var crop = new CroppedBitmap(sheet, new Int32Rect(0, 0, 192, 192));
            crop.Freeze(); portrait.Source = crop;
        }
        stack.Children.Add(portrait);
        stack.Children.Add(new TextBlock { Text = "MEMORY SPIRIT", Foreground = (Brush)FindResource("GoldBrush"), FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 0) });
        var name = new TextBlock { Foreground = (Brush)FindResource("CreamBrush"), FontSize = 22, FontWeight = FontWeights.SemiBold };
        name.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.SpiritNameDraft)));
        stack.Children.Add(name);
        var activity = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(231, 160, 165)), Margin = new Thickness(0, 3, 0, 8) };
        activity.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.SpiritActivityText)) { StringFormat = "Activity: {0}" });
        stack.Children.Add(activity);
        var species = new TextBlock { Foreground = (Brush)FindResource("CreamBrush"), Margin = new Thickness(0, 0, 0, 8) };
        species.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.SpiritSpeciesText)) { StringFormat = "Species: {0}" });
        stack.Children.Add(species);
        stack.Children.Add(new TextBlock { Text = "Name", Foreground = (Brush)FindResource("CreamBrush"), FontSize = 11 });
        var nameBox = new TextBox { Style = (Style)FindResource("DialogTextBox"), Margin = new Thickness(0, 4, 0, 9) };
        nameBox.SetBinding(TextBox.TextProperty, new Binding(nameof(MainWindowViewModel.SpiritNameDraft)) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        stack.Children.Add(nameBox);
        stack.Children.Add(new TextBlock { Text = "Personality", Foreground = (Brush)FindResource("CreamBrush"), FontSize = 11 });
        var personality = new ComboBox { Style = (Style)FindResource("CozyComboBox"), Margin = new Thickness(0, 4, 0, 9) };
        personality.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainWindowViewModel.SpiritPersonalities)));
        personality.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(MainWindowViewModel.SpiritPersonalityDraft)) { Mode = BindingMode.TwoWay });
        stack.Children.Add(personality);
        var bond = new TextBlock { Foreground = (Brush)FindResource("CreamBrush"), Margin = new Thickness(0, 2, 0, 12) };
        bond.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.BondText)));
        stack.Children.Add(bond);
        var stats = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(216, 185, 199)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        stats.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.SpiritStatsText)));
        stack.Children.Add(stats);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var close = new Button { Content = "Close", Style = (Style)FindResource("SecondaryButton"), Margin = new Thickness(0, 0, 8, 0), Command = viewModel.CloseSpiritProfileCommand };
        var save = new Button { Content = "Save", Style = (Style)FindResource("PrimaryButton"), Command = viewModel.SaveSpiritProfileCommand };
        buttons.Children.Add(close); buttons.Children.Add(save); stack.Children.Add(buttons);
        profile.Child = stack;
        host.Children.Add(profile);
    }

    private void ApplyThemeIdentityBindings()
    {
        var viewModel = (MainWindowViewModel)DataContext;
        foreach (var text in FindVisualChildren<TextBlock>(SakuraView))
        {
            if (text.Text == "SAKURA GARDEN")
            {
                text.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.CurrentThemeDisplayName)));
                text.TextTrimming = TextTrimming.CharacterEllipsis;
            }
            else if (text.Text == "A small world made from the moments you keep")
            {
                text.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.CurrentThemeDescription)));
                text.TextTrimming = TextTrimming.CharacterEllipsis;
            }
            else if (text.Text == "SAKURA JAR")
            {
                text.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainWindowViewModel.CurrentThemeDisplayName)));
                text.TextTrimming = TextTrimming.CharacterEllipsis;
            }
        }
        foreach (var button in FindVisualChildren<Button>(RoomView))
            if (button.Content?.ToString() == "Create a Sakura Jar") button.Content = "Create a Jar";
        foreach (var text in FindVisualChildren<TextBlock>(RoomView))
            if (text.Text == "Sakura garden") text.SetBinding(TextBlock.TextProperty, new Binding(nameof(JarShelfItem.ThemeDisplayName)));

        var emotionTemplate = new DataTemplate(typeof(EmotionOption));
        var emotionText = new FrameworkElementFactory(typeof(TextBlock));
        emotionText.SetBinding(TextBlock.TextProperty, new Binding(nameof(EmotionOption.Label)));
        emotionText.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(255, 244, 232)));
        emotionText.SetValue(TextBlock.PaddingProperty, new Thickness(2, 1, 2, 1));
        emotionTemplate.VisualTree = emotionText;
        foreach (var combo in FindVisualChildren<ComboBox>(this))
        {
            var binding = BindingOperations.GetBinding(combo, ItemsControl.ItemsSourceProperty);
            if (binding?.Path?.Path == "Editor.Emotions") combo.ItemTemplate = emotionTemplate;
        }

        foreach (var text in FindVisualChildren<TextBlock>(this))
            if (text.Text == "This memory will be planted at a safe, persistent place in the garden.")
                text.Text = "This memory becomes an object in this world at a safe, persistent place.";
    }

    private void Jar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _jarDragStart = e.GetPosition(RoomView);
        _jarDragSource = (sender as FrameworkElement)?.DataContext as JarShelfItem;
        _jarDragElement = sender as UIElement;
        _jarDragging = false;
        _jarWasDragged = false;
        (sender as UIElement)?.CaptureMouse();
        e.Handled = true;
    }

    private void GlobalJarMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        var button = FindVisualParent<Button>(source);
        if (button?.DataContext is not JarShelfItem || Equals(button.Tag, "RuntimeJarDelete")) return;
        if (_jarDragSource is not null) return;
        Jar_MouseLeftButtonDown(button, e);
    }

    private void GlobalJarMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_jarDragSource is null || e.LeftButton != System.Windows.Input.MouseButtonState.Pressed) return;
        Jar_MouseMove(_jarDragElement ?? this, e);
    }

    private void GlobalJarMouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_jarDragSource is null) return;
        Jar_MouseLeftButtonUp(sender, e);
    }

    private void Jar_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed || _jarDragSource is null || _jarDragging) return;
        var point = e.GetPosition(RoomView);
        if (Math.Abs(point.X - _jarDragStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(point.Y - _jarDragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _jarDragging = true;
        _jarWasDragged = true;
        if (_jarDragElement is not null) _jarDragElement.Opacity = 0.62;
        e.Handled = true;
    }

    private async void Jar_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_jarDragSource is null) return;
        var source = _jarDragSource;
        var wasDragging = _jarDragging;
        var wasDragged = _jarWasDragged;
        var roomPoint = e.GetPosition(RoomView);
        _jarDragElement?.ReleaseMouseCapture();
        if (_jarDragElement is not null) _jarDragElement.Opacity = 1;
        _jarDragSource = null;
        _jarDragElement = null;
        _jarDragging = false;
        _jarWasDragged = false;
        if (!wasDragging && !wasDragged)
            ((MainWindowViewModel)DataContext).ShowSakuraCommand.Execute(source);
        else if (wasDragged)
        {
            var viewModel = (MainWindowViewModel)DataContext;
            var target = viewModel.VisibleJars
                .Where(item => item.Jar.Id != source.Jar.Id)
                .Select(item =>
                {
                    var button = FindVisualChildren<Button>(RoomView)
                        .FirstOrDefault(candidate => ReferenceEquals(candidate.DataContext, item) && !Equals(candidate.Tag, "RuntimeJarDelete"));
                    if (button is null) return (Item: item, Distance: double.MaxValue);
                    var bounds = button.TransformToVisual(RoomView).TransformBounds(new Rect(0, 0, button.ActualWidth, button.ActualHeight));
                    var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
                    return (Item: item, Distance: bounds.Contains(roomPoint) ? 0 : (center - roomPoint).Length);
                })
                .Where(candidate => candidate.Distance <= 180)
                .OrderBy(candidate => candidate.Distance)
                .Select(candidate => candidate.Item)
                .FirstOrDefault();
            if (target is not null)
            {
                try { await viewModel.MoveJarAsync(source, target); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not move jar", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
        }
        e.Handled = true;
    }

    private void Jar_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(JarShelfItem)) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Jar_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(JarShelfItem)) is not JarShelfItem source || (sender as FrameworkElement)?.DataContext is not JarShelfItem target) return;
        try { await ((MainWindowViewModel)DataContext).MoveJarAsync(source, target); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not move jar", MessageBoxButton.OK, MessageBoxImage.Warning); }
        e.Handled = true;
    }

    private async void World_MemoryMoved(object? sender, MemoryMovedEventArgs e)
    {
        try { await ((MainWindowViewModel)DataContext).MoveMemoryAsync(e.Memory, e.OriginalX, e.OriginalY); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not move memory", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        if (child is T self) return self;
        var parent = VisualTreeHelper.GetParent(child);
        while (parent is not null)
        {
            if (parent is T match) return match;
            parent = VisualTreeHelper.GetParent(parent);
        }
        return null;
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;
            if (FindVisualChild<T>(child) is { } nested) return nested;
        }
        return null;
    }

    private void ConfigureHeaderDockPanels()
    {
        // The artwork views use a fixed composition surface, while these header rows must
        // keep their controls in a right-aligned auto-sized group at every window width.
        foreach (var dock in FindVisualChildren<DockPanel>(this))
        {
            dock.LastChildFill = false;
            foreach (var child in FindVisualChildren<UIElement>(dock))
            {
                if (DockPanel.GetDock(child) == Dock.Right) child.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Right);
            }
        }
    }

    public Task ProfileFirstJarAsync(JarTheme theme)
    {
        if (DataContext is not MainWindowViewModel viewModel) return Task.CompletedTask;
        return viewModel.OpenFirstJarForProfilingAsync(theme);
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in FindVisualChildren<T>(child)) yield return nested;
        }
    }
}

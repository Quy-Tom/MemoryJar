using System.Windows;
using MemoryJar.Services;
using MemoryJar.ViewModels;

namespace MemoryJar;

public partial class App : Application
{
    public AppServices Services { get; private set; } = null!;
    private async void OnStartup(
    object sender, StartupEventArgs e)
    {
        try
        {
            var options = RuntimeOptions.Parse(e.Args);
            Services = new AppServices(options.DataRoot, options.ProfileOutput, options.ProfileWarmupSeconds, options.ProfileSampleSeconds);

            await Services.LoadAsync();

            var window = new MainWindow(Services);

            MainWindow = window;

            window.Show();
            if (options.ProfileTheme is { } profileTheme)
                await window.ProfileFirstJarAsync(profileTheme);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.ToString(),
                "MemoryJar Startup Error");

            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Services?.Performance.Write();
        if (MainWindow?.DataContext is MainWindowViewModel viewModel) viewModel.Dispose();
        Services?.DisposePhotoCache();
        Services?.Audio.Dispose();
        Services?.AnimationClock.Dispose();
        base.OnExit(e);
    }
}

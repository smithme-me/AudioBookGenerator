using AudioBookGenerator.App.Views;
using AudioBookGenerator.Platform;
using AudioBookGenerator.ViewModels;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;

namespace AudioBookGenerator.App;

internal sealed class App : Application
{
    // The platform implementation is chosen at build time (build/Platform.targets).
    private IPlatform Platform { get; } = PlatformProvider.Create(AppServices.DefaultPaths);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            LogCrashes(Platform.ErrorLog);
            WindowTheming.TransparencyEffects = () => Platform.TransparencyEffects;
            var window = new MainWindow();
            var main = new MainViewModel(new AppServices(Platform, ReadNarratorVoice), new Dialogs(window, Platform.ErrorLog));
            AppTheming.Follow(this, main.Settings);
            window.DataContext = main;
            window.Opened += (_, _) => main.StartCommand.Execute(null);
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    internal static byte[] ReadNarratorVoice()
    {
        using Stream asset = AssetLoader.Open(new Uri("avares://AudioBookGenerator.App/Assets/narrator.wav"));
        using var copy = new MemoryStream();
        asset.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>A crash is written down before the app ends; an exception of a task that nothing awaited only is.</summary>
    private static void LogCrashes(IErrorLog log)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            log.Write("Crash", e.ExceptionObject as Exception ?? new InvalidOperationException($"{e.ExceptionObject}"));

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            log.Write("Task that nothing awaited", e.Exception);
            e.SetObserved();
        };
    }
}

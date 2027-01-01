using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AudioBookGenerator.App.Tests.TestAppBuilder))]

namespace AudioBookGenerator.App.Tests;

/// <summary>The real app, with its styles and converters, on the headless platform.</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

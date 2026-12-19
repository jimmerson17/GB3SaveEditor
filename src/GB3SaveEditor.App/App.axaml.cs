using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace GB3SaveEditor.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            lifetime.MainWindow = new MainWindow();

            // Headless smoke test hook used by the AppImage build (GB3_SMOKE=1 under Xvfb).
            if (Environment.GetEnvironmentVariable("GB3_SMOKE") == "1")
                Avalonia.Threading.Dispatcher.UIThread.Post(() => lifetime.Shutdown());
        }

        base.OnFrameworkInitializationCompleted();
    }
}

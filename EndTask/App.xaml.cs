using System.Windows;
using EndTask.Services;
using EndTask.Services.Interfaces;
using EndTask.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EndTask;

/// <summary>
/// Application entry point.
/// Wires up dependency injection and creates the main window.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _services = BuildServices();

        var mainWindow = _services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider BuildServices()
    {
        var sc = new ServiceCollection();

        // Infrastructure
        sc.AddSingleton<IIconExtractorService, IconExtractorService>();
        sc.AddSingleton<IProcessMonitorService, ProcessMonitorService>();

        // ViewModels
        sc.AddTransient<MainViewModel>();

        // Views
        sc.AddTransient<MainWindow>();

        return sc.BuildServiceProvider();
    }
}

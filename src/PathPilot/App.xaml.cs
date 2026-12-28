using System.Windows;
using System.Windows.Threading;
using System.IO;

namespace PathPilot;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        base.OnStartup(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogException(e.Exception);
        MessageBox.Show(
            "PathPilot столкнулся с неожиданной ошибкой. Подробности сохранены в локальном журнале.",
            "PathPilot",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            LogException(exception);
        }
    }

    private static void LogException(Exception exception)
    {
        try
        {
            var root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Tesselware",
                "PathPilot");
            Directory.CreateDirectory(root);
            var path = Path.Combine(root, "errors.log");
            File.AppendAllText(path, $"[{DateTime.UtcNow:O}] {exception}\n\n");
        }
        catch
        {
            // Logging must not throw over the original exception.
        }
    }
}

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using LocalFit.Lib.DataBase;
using LocalFit.Lang;
using LocalFit.ViewModels;
using LocalFit.Views;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace LocalFit;

public partial class App : Application
{
    private const string AppDataFolderName = "LocalFit";
    private const string LogDirectoryName = "logs";
    private const string LogFileName = "log-.txt";
    private const int RetainedLogFileCount = 7;

    public override void Initialize()
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppDataFolderName,
            LogDirectoryName);
        Directory.CreateDirectory(logDirectory);

        Log.Logger = new LoggerConfiguration()
               .MinimumLevel.Information()
               .WriteTo.Console()
               .WriteTo.File(
                   Path.Combine(logDirectory, LogFileName),
                   rollingInterval: RollingInterval.Day,
                   retainedFileCountLimit: RetainedLogFileCount)
               .CreateLogger();

        Log.Information("Application starting");
        SetupGlobalExceptionHandlers();
        EnsureDatabaseMigrated();
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Lang.Resources.Culture = CultureInfo.CurrentUICulture;
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Exit += (_, _) => Log.CloseAndFlush();
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel()
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activityLifetime)
        {
            activityLifetime.MainViewFactory = () => new MainView
            {
                DataContext = new MainViewModel()
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = new MainViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void SetupGlobalExceptionHandlers()
    {
        TaskScheduler.UnobservedTaskException += (sender, e) =>
        {
            Log.Error(e.Exception, "Unobserved task exception occurred");
            e.SetObserved();
        };

        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Log.Fatal(e.Exception, "Unhandled UI exception");
            Log.CloseAndFlush();
        };

        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                Log.Fatal(ex, "Unhandled exception occurred. Application will terminate: {IsTerminating}", e.IsTerminating);
            }
            else
            {
                Log.Fatal("Unhandled exception occurred (non-Exception object): {ExceptionObject}. Application will terminate: {IsTerminating}",
                    e.ExceptionObject, e.IsTerminating);
            }
        };
    }

    private static void EnsureDatabaseMigrated()
    {
        try
        {
            using var db = new UserContext();
            db.Database.Migrate();
            Log.Information("Database migrations applied successfully");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error applying database migrations");
        }
    }
}
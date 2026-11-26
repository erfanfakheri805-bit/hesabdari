using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using AccountingERP.Infrastructure;
using AccountingERP.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace AccountingERP.Presentation.Wpf;

// "System.Windows.Application" is written out because the solution also has an AccountingERP.Application namespace.
public partial class App : System.Windows.Application
{
    private const MessageBoxOptions RtlOptions = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;

    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        try
        {
            var paths = AppPaths.Resolve();
            paths.EnsureDirectories();
            AppLog.Initialize(paths.LogDirectory);
            AppLog.Info("startup", "Application starting.");

            var services = new ServiceCollection();
            services.AddAccountingPersistence(paths.DatabaseFile);
            _services = services.BuildServiceProvider();

            await using (var scope = _services.CreateAsyncScope())
            {
                var database = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
                await AccountingDatabaseInitializer.InitializeAsync(database);
            }

            AppLog.Info("database", "Database is ready.");

            var window = new MainWindow(CreateViewModel(paths));
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            AppLog.Error("startup", "Startup failed.", exception);
            MessageBox.Show(
                "برنامه اجرا نشد. جزئیات فنی در گزارش خطا ثبت شده است.",
                "خطا",
                MessageBoxButton.OK,
                MessageBoxImage.Error,
                MessageBoxResult.OK,
                RtlOptions);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static MainViewModel CreateViewModel(AppPaths paths)
    {
        var assembly = typeof(App).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "0.0.0";
        var plus = version.IndexOf('+');
        if (plus > 0)
        {
            version = version.Substring(0, plus);
        }

        return new MainViewModel(
            "نرم\u200Cافزار حسابداری",
            version,
            paths.Root,
            paths.DatabaseFile,
            "آماده (ساختار و محافظ\u200Cهای جامعیت داده نصب شد)",
            paths.LogDirectory,
            "آماده");
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Error("ui", "Unhandled UI exception.", e.Exception);
        MessageBox.Show(
            "خطای غیرمنتظره\u200Cای رخ داد. جزئیات فنی در گزارش خطا ثبت شده است.",
            "خطا",
            MessageBoxButton.OK,
            MessageBoxImage.Error,
            MessageBoxResult.OK,
            RtlOptions);
        e.Handled = true;
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        AppLog.Error("unhandled", "Unhandled exception.", e.ExceptionObject as Exception);
    }
}

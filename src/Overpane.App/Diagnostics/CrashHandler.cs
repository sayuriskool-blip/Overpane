using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using Overpane.Core.Startup;

namespace Overpane.App.Diagnostics;

/// <summary>
/// Global exception handling (SHELL-083, NFR-010).
/// <list type="bullet">
/// <item>UI-thread exceptions are logged, written to a crash report and shown in <see cref="ErrorDialog"/>; the app keeps running.</item>
/// <item>A burst of UI-thread exceptions, or any exception that terminates the process, is treated as fatal: targets are
/// restored first (the watchdog is the backstop if even that fails).</item>
/// <item>Unobserved task exceptions are logged and marked observed.</item>
/// </list>
/// </summary>
internal sealed class CrashHandler(Application app, AppPaths paths, ILogger logger, Action restoreTargets) : IDisposable
{
    private const int FatalBurstCount = 5;
    private static readonly TimeSpan FatalBurstWindow = TimeSpan.FromSeconds(10);

    private readonly Queue<DateTime> _recentErrors = new();
    private bool _dialogOpen;

    public void Install()
    {
        app.DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    public void Dispose()
    {
        app.DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        var reportPath = WriteReport(e.Exception, fatal: false);
        logger.LogError(e.Exception, "Unhandled UI exception (report: {ReportPath})", reportPath);

        if (IsFatalBurst())
        {
            logger.LogCritical("{Count} errors within {Window}; restoring targets and exiting", FatalBurstCount, FatalBurstWindow);
            TryRestoreTargets();
            app.Shutdown(1);
            return;
        }

        if (_dialogOpen)
        {
            return;
        }

        _dialogOpen = true;
        try
        {
            new ErrorDialog(e.Exception.ToString(), reportPath).ShowDialog();
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception ?? new InvalidOperationException($"Non-exception thrown: {e.ExceptionObject}");
        var reportPath = WriteReport(exception, fatal: e.IsTerminating);
        logger.LogCritical(exception, "Unhandled exception (terminating: {Terminating}, report: {ReportPath})", e.IsTerminating, reportPath);

        if (e.IsTerminating)
        {
            TryRestoreTargets();
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        logger.LogError(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }

    private bool IsFatalBurst()
    {
        var now = DateTime.UtcNow;
        _recentErrors.Enqueue(now);
        while (_recentErrors.Count > 0 && now - _recentErrors.Peek() > FatalBurstWindow)
        {
            _recentErrors.Dequeue();
        }

        return _recentErrors.Count >= FatalBurstCount;
    }

    private void TryRestoreTargets()
    {
        try
        {
            restoreTargets();
        }
#pragma warning disable CA1031 // Last-chance path: any failure here is logged; the watchdog is the backstop.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogCritical(ex, "Restoring targets after a fatal error failed");
        }
    }

    private string? WriteReport(Exception exception, bool fatal)
    {
        try
        {
            Directory.CreateDirectory(paths.CrashReportDirectory);
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
            var path = Path.Combine(paths.CrashReportDirectory, $"crash-{stamp}.txt");
            File.WriteAllText(path, BuildReport(exception, fatal));
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "Could not write crash report");
            return null;
        }
    }

    private static string BuildReport(Exception exception, bool fatal) => new StringBuilder()
        .AppendLine(CultureInfo.InvariantCulture, $"Overpane {AppHost.Version} {(fatal ? "fatal error" : "error")}")
        .AppendLine(CultureInfo.InvariantCulture, $"Time (UTC):   {DateTime.UtcNow:O}")
        .AppendLine(CultureInfo.InvariantCulture, $"OS:           {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})")
        .AppendLine(CultureInfo.InvariantCulture, $"Process:      {RuntimeInformation.ProcessArchitecture}, {RuntimeInformation.FrameworkDescription}")
        .AppendLine()
        .AppendLine(exception.ToString())
        .ToString();
}

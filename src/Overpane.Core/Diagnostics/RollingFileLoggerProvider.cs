using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Overpane.Core.Diagnostics;

/// <summary>
/// Minimal size-rolling file logger (NFR-010). Every line is flushed immediately so the log survives crashes.
/// Files: <c>{prefix}.log</c> (current), <c>{prefix}.1.log</c> … <c>{prefix}.{retained}.log</c> (older).
/// </summary>
public sealed class RollingFileLoggerProvider : ILoggerProvider
{
    private readonly Lock _gate = new();
    private readonly string _directory;
    private readonly string _prefix;
    private readonly long _maxFileBytes;
    private readonly int _retainedFiles;
    private readonly LogLevel _minimumLevel;
    private readonly TimeProvider _time;
    private StreamWriter? _writer;
    private bool _disposed;

    /// <param name="directory">Folder for log files; created on first write.</param>
    /// <param name="prefix">File-name prefix.</param>
    /// <param name="maxFileBytes">Roll the current file once it reaches this size.</param>
    /// <param name="retainedFiles">How many rolled files to keep.</param>
    /// <param name="minimumLevel">Lowest level written.</param>
    /// <param name="time">Clock (tests).</param>
    public RollingFileLoggerProvider(
        string directory,
        string prefix = "overpane",
        long maxFileBytes = 2 * 1024 * 1024,
        int retainedFiles = 5,
        LogLevel minimumLevel = LogLevel.Information,
        TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(prefix);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFileBytes, 1024);
        ArgumentOutOfRangeException.ThrowIfNegative(retainedFiles);

        _directory = directory;
        _prefix = prefix;
        _maxFileBytes = maxFileBytes;
        _retainedFiles = retainedFiles;
        _minimumLevel = minimumLevel;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Path of the file currently being written.</summary>
    public string CurrentFilePath => Path.Combine(_directory, $"{_prefix}.log");

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new RollingFileLogger(this, categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _writer?.Dispose();
            _writer = null;
        }
    }

    internal bool IsEnabled(LogLevel level) => level != LogLevel.None && level >= _minimumLevel;

    internal void Write(LogLevel level, string category, string message, Exception? exception)
    {
        var line = new StringBuilder(128)
            .Append(_time.GetUtcNow().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture))
            .Append(" [").Append(LevelTag(level)).Append("] ")
            .Append(category).Append(": ")
            .Append(message);
        if (exception is not null)
        {
            line.AppendLine().Append(exception);
        }

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                var writer = _writer ??= OpenWriter();
                writer.WriteLine(line);
                writer.Flush();
                if (writer.BaseStream.Length >= _maxFileBytes)
                {
                    Roll();
                }
            }
            catch (IOException)
            {
                // Logging must never take the app down; drop the line.
                _writer?.Dispose();
                _writer = null;
            }
            catch (UnauthorizedAccessException)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }
    }

    private StreamWriter OpenWriter()
    {
        Directory.CreateDirectory(_directory);
        var stream = new FileStream(CurrentFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        return new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private void Roll()
    {
        _writer?.Dispose();
        _writer = null;

        var oldest = RolledPath(_retainedFiles);
        if (File.Exists(oldest))
        {
            File.Delete(oldest);
        }

        for (var i = _retainedFiles - 1; i >= 1; i--)
        {
            var source = RolledPath(i);
            if (File.Exists(source))
            {
                File.Move(source, RolledPath(i + 1), overwrite: true);
            }
        }

        if (_retainedFiles > 0)
        {
            File.Move(CurrentFilePath, RolledPath(1), overwrite: true);
        }
        else
        {
            File.Delete(CurrentFilePath);
        }
    }

    private string RolledPath(int index) =>
        Path.Combine(_directory, string.Create(CultureInfo.InvariantCulture, $"{_prefix}.{index}.log"));

    private static string LevelTag(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "CRT",
        _ => "???",
    };

    private sealed class RollingFileLogger(RollingFileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            ArgumentNullException.ThrowIfNull(formatter);
            provider.Write(logLevel, category, formatter(state, exception), exception);
        }
    }
}

using System;
using Microsoft.Extensions.Logging;

namespace TextBoxRepeaterUnload;

/// <summary>
/// Counts Error-level log entries whose exception is the ItemsRepeater re-entrancy guard,
/// so the page can show how many were swallowed by the binding engine.
/// </summary>
public sealed class ReproLogProvider : ILoggerProvider
{
    public static int CollectionChangeErrors;
    public static event Action? Changed;

    public ILogger CreateLogger(string categoryName) => new Logger();
    public void Dispose() { }

    private sealed class Logger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel < LogLevel.Error) return;
            var text = formatter(state, exception) + " " + exception;
            if (!text.Contains("Cannot run layout in the middle of a collection change")) return;
            System.Threading.Interlocked.Increment(ref CollectionChangeErrors);
            Console.WriteLine($"REPRO: caught #{CollectionChangeErrors}: {formatter(state, exception)}");
            Changed?.Invoke();
        }
    }
}

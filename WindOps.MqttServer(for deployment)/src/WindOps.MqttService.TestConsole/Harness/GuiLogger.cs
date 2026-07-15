using Microsoft.Extensions.Logging;

namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>
/// A logging provider that forwards every log line from the running service to the UI's live
/// log panel, so the operator sees exactly what the pipeline is doing (connections, routing
/// decisions, alerts, errors) as it happens.
/// </summary>
public sealed class GuiLoggerProvider : ILoggerProvider
{
    private readonly Action<string> _sink;
    public GuiLoggerProvider(Action<string> sink) => _sink = sink;

    public ILogger CreateLogger(string categoryName) => new GuiLogger(categoryName, _sink);

    public void Dispose() { }

    private sealed class GuiLogger : ILogger
    {
        private readonly string _category;
        private readonly Action<string> _sink;
        public GuiLogger(string category, Action<string> sink)
        {
            // Show only the short class name, not the full namespace, to keep the log readable.
            int dot = category.LastIndexOf('.');
            _category = dot >= 0 ? category[(dot + 1)..] : category;
            _sink = sink;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            string level = logLevel switch
            {
                LogLevel.Critical => "CRIT",
                LogLevel.Error => "ERR ",
                LogLevel.Warning => "WARN",
                LogLevel.Information => "INFO",
                _ => "    ",
            };
            string line = $"{DateTime.Now:HH:mm:ss} {level} {_category}: {formatter(state, exception)}";
            if (exception is not null) line += $"  ({exception.Message})";
            _sink(line);
        }
    }
}

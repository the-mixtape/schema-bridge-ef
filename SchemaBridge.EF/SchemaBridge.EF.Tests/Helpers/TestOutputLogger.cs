using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace SchemaBridge.EF.Tests.Helpers;

public class TestOutputLogger<T> : ILogger<T>
{
    private readonly ITestOutputHelper _output;

    public TestOutputLogger(ITestOutputHelper output)
    {
        _output = output;
    }

    public IDisposable BeginScope<TState>(TState state) => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _output.WriteLine(
            $"[{DateTime.Now:HH:mm:ss}] {logLevel,-11} {formatter(state, exception)}");

        if (exception != null)
            _output.WriteLine(exception.ToString());
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
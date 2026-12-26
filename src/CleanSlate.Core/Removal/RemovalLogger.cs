namespace CleanSlate.Core.Removal;

public sealed class RemovalLogger : IDisposable
{
    private readonly StreamWriter _writer;

    public string LogPath { get; }

    public RemovalLogger(string? logDirectory = null)
    {
        var dir = logDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanSlate", "logs");
        Directory.CreateDirectory(dir);
        LogPath = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss}.log");
        _writer = new StreamWriter(LogPath, append: true) { AutoFlush = true };
    }

    public void LogLine(string message) => _writer.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");

    public void Dispose() => _writer.Dispose();
}

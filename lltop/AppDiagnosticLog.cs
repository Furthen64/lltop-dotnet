internal static class AppDiagnosticLog
{
    private static readonly object Gate = new();
    internal static string PathName => Path.Combine(Path.GetDirectoryName(AppConfig.ConfigPath)!, "lltop-diagnostic.log");

    internal static void Write(string message, Exception? error = null)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
                File.AppendAllText(PathName, $"{DateTimeOffset.Now:O} pid={Environment.ProcessId} {message}{(error is null ? "" : Environment.NewLine + error)}{Environment.NewLine}");
            }
        }
        catch { /* Logging must not prevent the application from running. */ }
    }
}

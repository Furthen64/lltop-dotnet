internal static class AppDiagnosticLog
{
    private static readonly object Gate = new();
    internal static string PathName => Path.Combine(Path.GetDirectoryName(AppConfig.ConfigPath)!, "lltop-diagnostic.log");

    internal static void ReportCrash(string path, string message, object error)
    {
        string notice;
        try
        {
            lock (Gate)
            {
                var term = Environment.GetEnvironmentVariable("TERM") ?? "(unset)";
                var report = $"{DateTimeOffset.Now:O} pid={Environment.ProcessId} {message}{Environment.NewLine}" +
                    $"lltop {typeof(AppDiagnosticLog).Assembly.GetName().Version}, .NET {Environment.Version}, {Environment.OSVersion}{Environment.NewLine}" +
                    $"TERM={term}, SSH={Environment.GetEnvironmentVariable("SSH_TTY") is not null}{Environment.NewLine}" +
                    $"{error}{Environment.NewLine}{Environment.NewLine}";
                File.AppendAllText(path, report);
            }
            notice = $"lltop stopped after an unexpected error. Crash report saved to {path}";
        }
        catch (Exception writeError)
        {
            notice = $"lltop could not write the crash report to {path} ({writeError.Message}).{Environment.NewLine}{error}";
        }

        if (error is Exception exception) Write(message, exception);
        try { Console.Error.WriteLine(notice); }
        catch { /* The terminal may already be disconnected. */ }
    }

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

using System.Diagnostics;

static class ServerProcess
{
    public static ProcessStartInfo Create(string executable, IEnumerable<string> arguments, string script)
    {
        var info = new ProcessStartInfo(script.Length == 0 ? executable : "/bin/bash")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
        };
        if (script.Length > 0)
        {
            info.ArgumentList.Add("-c");
            // Source with no positional arguments so setvars does not parse server options.
            info.ArgumentList.Add("""lltop_script=$1; shift; lltop_source() { source "$lltop_script" >/dev/null; }; lltop_source && exec "$@" """);
            info.ArgumentList.Add("lltop");
            info.ArgumentList.Add(script);
            info.ArgumentList.Add(executable);
        }
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return info;
    }
}

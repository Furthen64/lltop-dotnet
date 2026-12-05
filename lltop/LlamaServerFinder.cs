internal static class LlamaServerFinder
{
    internal static IReadOnlyList<string> Find(string root, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(root)) return [];

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        var matches = new List<string>();
        foreach (var path in Directory.EnumerateFiles(root, "*", options))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = Path.GetFileName(path);
            if (name.Equals("llama-server", comparison) ||
                (OperatingSystem.IsWindows() && name.Equals("llama-server.exe", comparison)))
                matches.Add(Path.GetFullPath(path));
        }
        return matches.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
    }
}

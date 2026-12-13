// Resolves which llama-server binary a profile should actually launch.
// A profile can carry a path copied from another machine; when that file is
// missing, the backend binary chosen in Settings must take over so the launch
// can still proceed with the configured hardware backend.
static class ProfileRuntime
{
    public static string ExecutableFor(Profile profile, AppConfig cfg)
    {
        var profileServer = string.IsNullOrWhiteSpace(profile.LlamaServer) ? "" : AppConfig.Expand(profile.LlamaServer);
        if (profileServer.Length > 0 && File.Exists(profileServer)) return profileServer;
        return string.IsNullOrWhiteSpace(cfg.LlamaServer) ? "" : AppConfig.Expand(cfg.LlamaServer);
    }
}

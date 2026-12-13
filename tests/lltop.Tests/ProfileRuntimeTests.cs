using Xunit;

public sealed class ProfileRuntimeTests : IDisposable
{
    readonly string root = Path.Combine(Path.GetTempPath(), "lltop-profile-runtime-tests-" + Guid.NewGuid().ToString("N"));

    public ProfileRuntimeTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        try { Directory.Delete(root, true); } catch { }
    }

    [Fact]
    public void UsesConfiguredServerWhenProfileServerIsMissing()
    {
        var configured = Path.Combine(root, "intel-llama-server");
        File.WriteAllText(configured, "");
        var cfg = new AppConfig { LlamaServer = configured, HardwareBackend = "intel" };
        var profile = new Profile { Name = "qwen4", LlamaServer = Path.Combine(root, "missing", "llama-server") };

        Assert.Equal(configured, ProfileRuntime.ExecutableFor(profile, cfg));
    }

    [Fact]
    public void PrefersValidProfileServer()
    {
        var configured = Path.Combine(root, "intel-llama-server");
        var profileServer = Path.Combine(root, "profile-llama-server");
        File.WriteAllText(configured, "");
        File.WriteAllText(profileServer, "");
        var cfg = new AppConfig { LlamaServer = configured };
        var profile = new Profile { Name = "qwen4", LlamaServer = profileServer };

        Assert.Equal(profileServer, ProfileRuntime.ExecutableFor(profile, cfg));
    }

    [Fact]
    public void UsesConfiguredServerWhenProfileServerIsEmpty()
    {
        var configured = Path.Combine(root, "intel-llama-server");
        File.WriteAllText(configured, "");
        var cfg = new AppConfig { LlamaServer = configured };
        var profile = new Profile { Name = "qwen4" };

        Assert.Equal(configured, ProfileRuntime.ExecutableFor(profile, cfg));
    }

    [Fact]
    public void Validate_AcceptsResolvedServerWhenProfilePathIsStale()
    {
        var configured = Path.Combine(root, "intel-llama-server");
        File.WriteAllText(configured, "");
        var profile = new Profile
        {
            Name = "qwen4",
            LlamaServer = Path.Combine(root, "missing", "llama-server"),
            Model = Path.Combine(root, "model.gguf")
        };
        File.WriteAllText(profile.Model, "");
        var cfg = new AppConfig { LlamaServer = configured };
        var resolved = ProfileRuntime.ExecutableFor(profile, cfg);

        Assert.Throws<FileNotFoundException>(() => profile.Validate(true, cfg));
        profile.Validate(true, cfg, resolved);
    }

    [Fact]
    public void MissingProfileServer_ProducesWarningPlanWithoutCompatibilityError()
    {
        // This is why the Enter-key failure looked like a no-op: the status pane kept
        // showing "Unsupported options removed", which outranked the launch message.
        var cfg = new AppConfig();
        var profile = new Profile
        {
            Name = "qwen4",
            Model = "/models/qwen4.gguf",
            LlamaServer = Path.Combine(root, "missing", "llama-server")
        };
        var unavailable = new ServerCapabilityRecord
        {
            BinaryPath = profile.LlamaServer,
            DetectionIncomplete = true,
            ProbeMessage = "llama-server was not found."
        };

        var plan = ServerRunner.BuildLaunchPlanOrGetError(profile.LlamaServer, profile, unavailable, out var error);

        Assert.Null(error);
        Assert.NotNull(plan);
        Assert.True(plan!.RemovedArguments.Count > 0);
    }
}

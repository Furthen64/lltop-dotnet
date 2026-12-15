using System.Globalization;
using System.Text;

sealed class Profile
{
    public const int DefaultReasoningBudget = 4096;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Favorite { get; set; }
    public List<string> Tags { get; set; } = [];
    public string LlamaServer { get; set; } = "";
    public string Model { get; set; } = "";
    public bool Vision { get; set; }
    public string Mmproj { get; set; } = "";
    public int ImageMinTokens { get; set; }
    public string Host { get; set; } = "0.0.0.0";
    public int Port { get; set; } = 8080;
    // Long prompt reprocessing can take several minutes before the first SSE token.
    // Keep the server deadline above typical client defaults for local workloads.
    public int Timeout { get; set; } = 3600;
    public int Verbosity { get; set; } = 4;
    public string Alias { get; set; } = "";
    public int Ctx { get; set; } = 65536;
    public int Ngl { get; set; } = 99;
    public string CacheK { get; set; } = "q4_0";
    public string CacheV { get; set; } = "q4_0";
    public double Temp { get; set; } = .1;
    public double TopP { get; set; } = .95;
    public int TopK { get; set; } = 40;
    public double MinP { get; set; } = .05;
    public double RepeatPenalty { get; set; } = 1.10;
    public int RepeatLastN { get; set; } = 256;
    public double PresencePenalty { get; set; } = 0.0;
    public double FrequencyPenalty { get; set; } = 0.0;
    public int Batch { get; set; } = 512;
    public int UBatch { get; set; } = 256;
    public int Parallel { get; set; } = 1;
    public int CtxCheckpoints { get; set; } = 4;
    public int Threads { get; set; }
    public string FlashAttn { get; set; } = "auto";
    public bool Jinja { get; set; } = true;
    public bool Metrics { get; set; } = true;
    public bool NoMmap { get; set; } = true;
    // Empty mode is reserved for older profiles that used ChatTemplate directly.
    public string ChatTemplateMode { get; set; } = "";
    public string ChatTemplate { get; set; } = "";
    public string ChatTemplateFile { get; set; } = "";
    public string DiscoveredChatTemplateFile { get; set; } = "";
    public string Reasoning { get; set; } = "auto";
    public int ReasoningBudget { get; set; } = DefaultReasoningBudget;
    public string ReasoningEffort { get; set; } = "";
    public bool Mtp { get; set; }
    public int MtpDraftTokens { get; set; }
    // Read legacy speculative-decoding keys so existing profiles migrate on their next save.
    public string SpecType { get; set; } = "";
    public int SpecDraftNMax { get; set; }
    public List<string> ExtraArgs { get; set; } = [];
    public string SourcePath { get; set; } = "";

    public static Profile CreateDefault(AppConfig cfg, string name) => new()
    {
        Name = name,
        LlamaServer = cfg.LlamaServer,
        Host = cfg.DefaultHost,
        Port = cfg.DefaultPort
    };

    // Keep model-specific details intact while restoring the settings that work well
    // for a typical GPU-backed llama-server profile.
    public void ApplyRecommendedSettings()
    {
        Ctx = 65536;
        Ngl = 99;
        CacheK = "q8_0";
        CacheV = "q8_0";
        Temp = .1;
        TopP = .95;
        TopK = 40;
        MinP = .05;
        RepeatPenalty = 1.10;
        RepeatLastN = 256;
        PresencePenalty = 0;
        FrequencyPenalty = 0;
        Batch = 512;
        UBatch = 256;
        Parallel = 1;
        CtxCheckpoints = 4;
        Threads = 0;
        FlashAttn = "auto";
        Jinja = true;
        Metrics = true;
        NoMmap = true;
        Reasoning = "auto";
        ReasoningBudget = DefaultReasoningBudget;
        ReasoningEffort = "";
        Timeout = 3600;
        Verbosity = 4;
        Mtp = false;
        MtpDraftTokens = 0;
    }

    public Profile Copy(string name) => new()
    {
        Name = name, Description = Description, Favorite = Favorite, Tags = [.. Tags], LlamaServer = LlamaServer, Model = Model,
        Vision = Vision, Mmproj = Mmproj, ImageMinTokens = ImageMinTokens,
        Host = Host, Port = Port, Timeout = Timeout, Verbosity = Verbosity, Alias = Alias, Ctx = Ctx, Ngl = Ngl,
        CacheK = CacheK, CacheV = CacheV, Temp = Temp, TopP = TopP, TopK = TopK,
        MinP = MinP, RepeatPenalty = RepeatPenalty, RepeatLastN = RepeatLastN,
        PresencePenalty = PresencePenalty, FrequencyPenalty = FrequencyPenalty,
        Batch = Batch, UBatch = UBatch, Parallel = Parallel, CtxCheckpoints = CtxCheckpoints, Threads = Threads,
        FlashAttn = FlashAttn, Jinja = Jinja, Metrics = Metrics, NoMmap = NoMmap,
        ChatTemplateMode = ChatTemplateMode, ChatTemplate = ChatTemplate, ChatTemplateFile = ChatTemplateFile,
        DiscoveredChatTemplateFile = DiscoveredChatTemplateFile,
        Reasoning = Reasoning, ReasoningBudget = ReasoningBudget, ReasoningEffort = ReasoningEffort,
        Mtp = Mtp, MtpDraftTokens = MtpDraftTokens,
        ExtraArgs = [.. ExtraArgs], SourcePath = SourcePath
    };

    public void Validate(bool forLaunch = false, AppConfig? cfg = null, string? serverOverride = null)
    {
        if (string.IsNullOrWhiteSpace(Name)) throw new InvalidOperationException("Profile name is required.");
        if (Port is < 1 or > 65535) throw new InvalidOperationException("Port must be between 1 and 65535.");
        if (Timeout < 1) throw new InvalidOperationException("Server timeout must be at least one second.");
        if (Verbosity < 0) throw new InvalidOperationException("Verbosity cannot be negative.");
        if (!new[] { "", "auto", "on", "off" }.Contains(FlashAttn, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Flash attention must be auto, on, or off.");
        if (!new[] { "", "auto", "on", "off" }.Contains(Reasoning, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Reasoning must be auto, on, or off.");
        if (ReasoningBudget < 0) throw new InvalidOperationException("Reasoning budget must be zero or greater.");
        if (!new[] { "", "default", "minimal", "low", "medium", "high", "xhigh", "max" }.Contains(ReasoningEffort, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Effort must be blank, default, minimal, low, medium, high, xhigh, or max; model support varies.");
        if (Mtp && MtpDraftTokens < 1) throw new InvalidOperationException("MTP draft tokens must be at least 1 when MTP is on.");
        if (!new[] { "", "auto", "embedded", "custom", "legacy" }.Contains(ChatTemplateMode, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Template mode must be Auto, Embedded, or Custom.");
        if (ChatTemplateMode.Equals("custom", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(ChatTemplateFile))
            throw new InvalidOperationException("Custom template mode requires a Jinja file path.");
        if (RepeatPenalty < 0) throw new InvalidOperationException("Repeat penalty cannot be negative.");
        if (RepeatLastN < -1) throw new InvalidOperationException("Repeat last N must be -1 or greater.");
        if (ImageMinTokens < 0) throw new InvalidOperationException("Image minimum tokens cannot be negative.");
        if (Vision)
        {
            if (string.IsNullOrWhiteSpace(Mmproj))
                throw new InvalidOperationException("Vision requires an mmproj path.");
            if (!VisionProjectorResolver.SupportsModel(Model))
                throw new InvalidOperationException("Vision requires a supported Qwen model GGUF with image-token metadata.");
            if (!VisionProjectorResolver.IsExpectedProjector(Mmproj))
                throw new InvalidOperationException("Vision requires an mmproj*.gguf projector from the same model family.");
        }
        if (!forLaunch) return;
        var server = string.IsNullOrWhiteSpace(serverOverride)
            ? (string.IsNullOrWhiteSpace(LlamaServer) ? cfg?.LlamaServer : LlamaServer)
            : serverOverride;
        if (string.IsNullOrWhiteSpace(server)) throw new InvalidOperationException("llama-server path is required.");
        if (!File.Exists(server)) throw new FileNotFoundException("llama-server was not found.", server);
        if (string.IsNullOrWhiteSpace(Model)) throw new InvalidOperationException("Model path is required.");
        if (!File.Exists(Model)) throw new FileNotFoundException("Model was not found.", Model);
        if (Vision && !File.Exists(Mmproj)) throw new FileNotFoundException("Vision projector was not found.", Mmproj);
        if (ChatTemplateMode.Equals("custom", StringComparison.OrdinalIgnoreCase) && !File.Exists(AppConfig.Expand(ChatTemplateFile)))
            throw new FileNotFoundException("Custom chat template was not found.", ChatTemplateFile);
        if (Ctx <= 0 || Batch <= 0 || UBatch <= 0 || Parallel <= 0)
            throw new InvalidOperationException("Context, batch, micro-batch, and parallel values must be greater than zero.");
        if (CtxCheckpoints <= 0) throw new InvalidOperationException("Context checkpoints must be greater than zero.");
        if (Ngl < 0) throw new InvalidOperationException("GPU layers cannot be negative.");
    }
}

sealed record ProfileLoadResult(List<Profile> Profiles, List<string> Errors);

sealed class ProfileStore(string directory)
{
    public ProfileLoadResult LoadAll()
    {
        Directory.CreateDirectory(directory);
        var profiles = new List<Profile>();
        var errors = new List<string>();
        foreach (var path in Directory.EnumerateFiles(directory, "*.toml").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var profile = new Profile();
                Toml.ReadInto(path, profile);
                MigrateLegacyMtpSettings(profile);
                if (profile.ReasoningBudget == -1) profile.ReasoningBudget = Profile.DefaultReasoningBudget;
                if (string.IsNullOrWhiteSpace(profile.Name)) profile.Name = Path.GetFileNameWithoutExtension(path);
                profile.Model = AppConfig.Expand(profile.Model);
                profile.Mmproj = AppConfig.Expand(profile.Mmproj);
                profile.LlamaServer = AppConfig.Expand(profile.LlamaServer);
                profile.ChatTemplateFile = AppConfig.Expand(profile.ChatTemplateFile);
                profile.DiscoveredChatTemplateFile = AppConfig.Expand(profile.DiscoveredChatTemplateFile);
                profile.SourcePath = path;
                profile.Validate();
                profiles.Add(profile);
            }
            catch (Exception ex) { errors.Add($"{Path.GetFileName(path)}: {ex.Message}"); }
        }
        return new(profiles.OrderByDescending(p => p.Favorite).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList(), errors);
    }

    public void Save(Profile profile)
    {
        profile.Validate();
        Directory.CreateDirectory(directory);
        var oldPath = profile.SourcePath;
        var path = Path.Combine(directory, Slugify(profile.Name) + ".toml");
        if (string.IsNullOrEmpty(oldPath) && File.Exists(path))
            throw new IOException($"A profile file named {Path.GetFileName(path)} already exists.");
        if (!string.IsNullOrEmpty(oldPath) && !Path.GetFullPath(oldPath).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase) && File.Exists(path))
            throw new IOException($"A profile file named {Path.GetFileName(path)} already exists.");
        var temp = path + ".tmp";
        File.WriteAllText(temp, Serialize(profile));
        File.Move(temp, path, true);
        if (!string.IsNullOrEmpty(oldPath) && !Path.GetFullPath(oldPath).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)) File.Delete(oldPath);
        profile.SourcePath = path;
    }

    public void Delete(Profile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.SourcePath)) throw new InvalidOperationException("Profile has no source file.");
        File.Delete(profile.SourcePath);
    }

    public string UniqueName(string requested)
    {
        var loaded = LoadAll().Profiles;
        if (!loaded.Any(p => p.Name.Equals(requested, StringComparison.OrdinalIgnoreCase))) return requested;
        for (var i = 2; ; i++)
        {
            var candidate = $"{requested}-{i}";
            if (!loaded.Any(p => p.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase))) return candidate;
        }
    }

    public static string Slugify(string value)
    {
        var chars = value.Trim().ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(slug) ? "profile" : slug;
    }

    static string Serialize(Profile p)
    {
        var b = new StringBuilder();
        void S(string key, string value) => b.Append(key).Append(" = ").AppendLine(Toml.Quote(value));
        void I(string key, int value) => b.Append(key).Append(" = ").AppendLine(value.ToString(CultureInfo.InvariantCulture));
        void D(string key, double value) => b.Append(key).Append(" = ").AppendLine(value.ToString("0.###", CultureInfo.InvariantCulture));
        void B(string key, bool value) => b.Append(key).Append(" = ").AppendLine(value ? "true" : "false");
        S("name", p.Name); S("description", p.Description); B("favorite", p.Favorite);
        b.Append("tags = [").Append(string.Join(", ", p.Tags.Select(Toml.Quote))).AppendLine("]");
        if (!string.IsNullOrWhiteSpace(p.LlamaServer)) S("llama_server", p.LlamaServer);
        S("model", p.Model); B("vision", p.Vision); S("mmproj", p.Mmproj); I("image_min_tokens", p.ImageMinTokens);
        S("host", p.Host); I("port", p.Port); I("timeout", p.Timeout); I("verbosity", p.Verbosity); S("alias", p.Alias);
        I("ctx", p.Ctx); I("ngl", p.Ngl); S("cache_k", p.CacheK); S("cache_v", p.CacheV);
        D("temp", p.Temp); D("top_p", p.TopP); I("top_k", p.TopK); D("min_p", p.MinP);
        D("repeat_penalty", p.RepeatPenalty); I("repeat_last_n", p.RepeatLastN);
        D("presence_penalty", p.PresencePenalty); D("frequency_penalty", p.FrequencyPenalty);
        I("batch", p.Batch); I("ubatch", p.UBatch); I("parallel", p.Parallel); I("ctx_checkpoints", p.CtxCheckpoints); I("threads", p.Threads);
        S("flash_attn", p.FlashAttn); B("jinja", p.Jinja); B("metrics", p.Metrics); B("no_mmap", p.NoMmap);
        S("chat_template_mode", p.ChatTemplateMode); S("chat_template", p.ChatTemplate);
        S("chat_template_file", p.ChatTemplateFile); S("discovered_chat_template_file", p.DiscoveredChatTemplateFile);
        S("reasoning", p.Reasoning); I("reasoning_budget", p.ReasoningBudget);
        S("reasoning_effort", p.ReasoningEffort);
        B("mtp", p.Mtp); I("mtp_draft_tokens", p.MtpDraftTokens);
        b.Append("extra_args = [").Append(string.Join(", ", p.ExtraArgs.Select(Toml.Quote))).AppendLine("]");
        return b.ToString();
    }

    static void MigrateLegacyMtpSettings(Profile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.SpecType)) return;
        if (!profile.SpecType.Equals("draft-mtp", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Legacy speculative decoding type must be draft-mtp.");
        profile.Mtp = true;
        profile.MtpDraftTokens = profile.SpecDraftNMax > 0 ? profile.SpecDraftNMax : 3;
        profile.SpecType = "";
        profile.SpecDraftNMax = 0;
    }
}

static class Toml
{
    public static void ReadInto<T>(string path, T target)
    {
        foreach (var raw in File.ReadLines(path))
        {
            var line = StripComment(raw).Trim();
            if (line.Length == 0 || line.StartsWith('[')) continue;
            var equals = line.IndexOf('=');
            if (equals < 1) throw new FormatException($"Invalid TOML line: {raw.Trim()}");
            var key = Normalize(line[..equals]);
            var value = line[(equals + 1)..].Trim();
            var prop = typeof(T).GetProperties().FirstOrDefault(p => Normalize(p.Name) == key);
            if (prop is null || !prop.CanWrite) continue;
            try
            {
                object parsed = prop.PropertyType == typeof(string) ? Unquote(value)
                    : prop.PropertyType == typeof(int) ? int.Parse(value, CultureInfo.InvariantCulture)
                    : prop.PropertyType == typeof(double) ? double.Parse(value, CultureInfo.InvariantCulture)
                    : prop.PropertyType == typeof(bool) ? bool.Parse(value)
                    : prop.PropertyType == typeof(List<string>) ? ParseArray(value)
                    : throw new NotSupportedException();
                prop.SetValue(target, parsed);
            }
            catch (Exception ex) { throw new FormatException($"Invalid value for '{line[..equals].Trim()}': {ex.Message}"); }
        }
    }

    static string Normalize(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static string StripComment(string line)
    {
        var quote = '\0';
        for (var i = 0; i < line.Length; i++)
        {
            if (quote == '\0' && line[i] is '\'' or '"') quote = line[i];
            else if (line[i] == quote && (i == 0 || line[i - 1] != '\\')) quote = '\0';
            else if (line[i] == '#' && quote == '\0') return line[..i];
        }
        return line;
    }
    static List<string> ParseArray(string value)
    {
        value = value.Trim();
        if (!value.StartsWith('[') || !value.EndsWith(']')) throw new FormatException("Expected an array.");
        var values = new List<string>();
        var content = value[1..^1];
        if (string.IsNullOrWhiteSpace(content)) return values;
        var start = 0;
        var quote = '\0';
        var escaped = false;
        for (var i = 0; i <= content.Length; i++)
        {
            if (i == content.Length || (content[i] == ',' && quote == '\0'))
            {
                var item = content[start..i].Trim();
                if (item.Length == 0) throw new FormatException("Array contains an empty value.");
                values.Add(Unquote(item));
                start = i + 1;
                continue;
            }

            var current = content[i];
            if (escaped) { escaped = false; continue; }
            if (current == '\\') { escaped = true; continue; }
            if (quote == '\0' && current is '\'' or '"') quote = current;
            else if (current == quote) quote = '\0';
        }
        if (quote != '\0') throw new FormatException("Array contains an unmatched quote.");
        return values;
    }
    static string Unquote(string value)
    {
        value = value.Trim();
        if (value.Length >= 2 && value[0] == value[^1] && value[0] is '\'' or '"') value = value[1..^1];
        return value.Replace("\\\"", "\"").Replace("\\\\", "\\");
    }
    public static string Quote(string value) => $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
}

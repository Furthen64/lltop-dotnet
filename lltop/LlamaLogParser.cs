using System.Globalization;
using System.Text.RegularExpressions;

internal sealed class ParsedLogLine
{
    public double PromptEvalMs { get; init; }
    public int PromptTokens { get; init; }
    public double PromptMsPerToken { get; init; }
    public double PromptTokensPerSecond { get; init; }
    public double EvalMs { get; init; }
    public int EvalTokens { get; init; }
    public double EvalMsPerToken { get; init; }
    public double EvalTokensPerSecond { get; init; }
    public int DecodedTokens { get; init; }
    public double GenerationTokensPerSecond { get; init; }
    public double GenerationTokensPerSecond3s { get; init; }
    public double TotalMs { get; init; }
    public int TotalTokens { get; init; }
    public int OffloadedLayers { get; init; }
    public int TotalLayers { get; init; }
    public int PromptProgressTokens { get; init; }
    public double Progress { get; init; }
    public double PromptProgressTokensPerSecond { get; init; }
    public bool IsRootRequestStart { get; init; }
    public int CachedPromptTokens { get; init; }
    public bool IsRequestEnd { get; init; }
    public bool AreAllSlotsIdle { get; init; }
    public string ChatFormat { get; init; } = "";
    public int ContextSlotSize { get; init; }
    public int ContextPromptTokens { get; init; }
    public (int Slot, int Task)? SlotTask { get; init; }
    public bool IsContextShift { get; init; }
    public int GpuTotalMiB { get; init; }
    public int GpuFreeMiB { get; init; }
    public int GpuModelMiB { get; init; }
    public int GpuContextMiB { get; init; }
    public int GpuComputeMiB { get; init; }
    public string RuntimeBackend { get; init; } = "";
    public string RuntimeGpuName { get; init; } = "";
    public bool Cancelled { get; init; }
    public string ErrorKind { get; init; } = "";
    public string ErrorMessage { get; init; } = "";
    public string HintKind { get; init; } = "";
    public string HintMessage { get; init; } = "";
    public bool IsError => ErrorKind.Length > 0;
}

internal static partial class LlamaLogParser
{
    internal static ParsedLogLine Parse(string line)
    {
        var prompt = PromptEval().Match(line);
        var eval = Eval().Match(line);
        var generation = GenerationProgress().Match(line);
        var total = Total().Match(line);
        var offload = Offload().Match(line);
        var progress = Progress().Match(line);
        var requestStart = RequestStart().Match(line);
        var cached = CachedPromptTokens().Match(line);
        var requestEnd = RequestEnd().Match(line);
        var chat = ChatFormat().Match(line);
        var context = Context().Match(line);
        var slotTask = SlotTaskPrefix().Match(line);
        var memory = Memory().Match(line);
        var runtimeDevice = RuntimeDevice().Match(line);
        var lower = line.ToLowerInvariant();
        var hint = lower.Contains("failed to fit params to free device memory") && lower.Contains("n_gpu_layers already set by user");
        var errorKind = hint ? "" : lower switch
        {
            var s when s.Contains("cuda out of memory") => "cuda_oom",
            var s when s.Contains("failed to load model") => "load_model",
            var s when s.Contains("failed to bind") => "bind",
            var s when s.Contains("unknown argument") => "unknown_argument",
            var s when s.Contains("invalid argument") => "invalid_argument",
            var s when s.Contains("cannot open model") => "open_model",
            _ => ""
        };

        return new ParsedLogLine
        {
            PromptEvalMs = D(prompt, 1), PromptTokens = I(prompt, 2), PromptMsPerToken = D(prompt, 3), PromptTokensPerSecond = D(prompt, 4),
            EvalMs = D(eval, 1), EvalTokens = I(eval, 2), EvalMsPerToken = D(eval, 3), EvalTokensPerSecond = D(eval, 4),
            DecodedTokens = I(generation, 1), GenerationTokensPerSecond = D(generation, 2), GenerationTokensPerSecond3s = D(generation, 3),
            TotalMs = D(total, 1), TotalTokens = I(total, 2), OffloadedLayers = I(offload, 1), TotalLayers = I(offload, 2),
            PromptProgressTokens = I(progress, 1), Progress = D(progress, 2), PromptProgressTokensPerSecond = D(progress, 3),
            IsRootRequestStart = requestStart.Success && I(requestStart, 1) == 0,
            CachedPromptTokens = I(cached, 1), IsRequestEnd = requestEnd.Success,
            AreAllSlotsIdle = line.Contains("all slots are idle", StringComparison.OrdinalIgnoreCase),
            ChatFormat = chat.Success ? chat.Groups[1].Value.Trim() : "", ContextSlotSize = I(context, 1),
            ContextPromptTokens = I(context, 3),
            SlotTask = slotTask.Success ? (I(slotTask, 1), I(slotTask, 2)) : null,
            IsContextShift = lower.Contains("context shift"),
            GpuTotalMiB = I(memory, 2), GpuFreeMiB = I(memory, 3), GpuModelMiB = I(memory, 4), GpuContextMiB = I(memory, 5), GpuComputeMiB = I(memory, 6),
            RuntimeBackend = runtimeDevice.Success ? runtimeDevice.Groups[1].Value.ToUpperInvariant() : "",
            RuntimeGpuName = runtimeDevice.Success ? runtimeDevice.Groups[2].Value.Trim() : "",
            Cancelled = line.Contains("stop: cancel task", StringComparison.Ordinal), ErrorKind = errorKind,
            ErrorMessage = errorKind.Length > 0 ? line.Trim() : "",
            HintKind = hint ? "gpu_layers_autofit_skipped" : "",
            HintMessage = hint ? "GPU auto-fit was skipped because n_gpu_layers was explicitly configured." : ""
        };
    }

    static double D(Match m, int group) => m.Success && double.TryParse(m.Groups[group].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;
    static int I(Match m, int group) => m.Success && int.TryParse(m.Groups[group].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;

    [GeneratedRegex(@"prompt eval time =\s+(\d+\.\d+) ms /\s+(\d+) tokens.*?(\d+\.\d+) ms per token.*?(\d+\.\d+) tokens per second")]
    private static partial Regex PromptEval();
    [GeneratedRegex(@"(?<!prompt )eval time =\s+(\d+\.\d+) ms /\s+(\d+) tokens.*?(\d+\.\d+) ms per token.*?(\d+\.\d+) tokens per second")]
    private static partial Regex Eval();
    // llama-server omits tg_3s at higher verbosity levels.  Keep accepting the
    // older, more detailed form, but do not discard the primary generation rate
    // when that optional rolling-window metric is absent.
    [GeneratedRegex(@"n_decoded\s*=\s*(\d+),\s*tg\s*=\s*(\d+(?:\.\d+)?)\s*t/s(?:,\s*tg_3s\s*=\s*(\d+(?:\.\d+)?)\s*t/s)?")]
    private static partial Regex GenerationProgress();
    [GeneratedRegex(@"total time =\s+(\d+\.\d+) ms /\s+(\d+) tokens")]
    private static partial Regex Total();
    [GeneratedRegex(@"load_tensors: offloaded (\d+)/(\d+) layers to GPU")]
    private static partial Regex Offload();
    [GeneratedRegex(@"prompt processing(?: progress)?, n_tokens\s*=\s*(\d+),(?:\s*batch\.n_tokens\s*=\s*\d+,)?\s*progress\s*=\s*(\d+(?:\.\d+)?)(?:,\s*t\s*=\s*[\d.]+\s*s\s*/\s*([\d.]+)\s*tokens per second)?")]
    private static partial Regex Progress();
    [GeneratedRegex(@"processing task, is_child\s*=\s*(\d+)")]
    private static partial Regex RequestStart();
    [GeneratedRegex(@"cached n_tokens\s*=\s*(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex CachedPromptTokens();
    [GeneratedRegex(@"stop processing:\s*n_tokens\s*=\s*\d+,\s*truncated\s*=\s*\d+", RegexOptions.IgnoreCase)]
    private static partial Regex RequestEnd();
    [GeneratedRegex(@"params_from_.*?Chat format: (.+)")]
    private static partial Regex ChatFormat();
    [GeneratedRegex(@"new prompt, n_ctx_slot = (\d+), n_keep = (\d+), task\.n_tokens = (\d+)")]
    private static partial Regex Context();
    [GeneratedRegex(@"\bid\s+(\d+)\s*\|\s*task\s+(\d+)\s*\|")]
    private static partial Regex SlotTaskPrefix();
    [GeneratedRegex(@"llama_memory_breakdown_print.*?\((.+?)\).*?\|\s+(\d+)\s*=\s*(\d+)\s+\+.*?\(\s*(\d+)\s+\+\s+(\d+)\s+\+\s+(\d+)\)")]
    private static partial Regex Memory();
    [GeneratedRegex(@"\s-\s*(CUDA|HIP|VULKAN|METAL|OPENCL|SYCL)\d*\s*:\s*([^\r\n(]+?)(?:\s*\(|$)", RegexOptions.IgnoreCase)]
    private static partial Regex RuntimeDevice();
}

internal sealed class ServerStats
{
    private const int ReadingRateWindowMinutes = 5;
    private static readonly TimeSpan TelemetryQuietAfter = TimeSpan.FromSeconds(10);
    readonly List<double> initialGenerationSamples = [];
    readonly List<PromptProgressSample> promptProgressSamples = [];
    DateTimeOffset? requestStartedAt;
    DateTimeOffset? requestUpdatedAt;
    DateTimeOffset? requestCompletedAt;
    RequestPhase requestPhase = RequestPhase.Ready;
    readonly Dictionary<int, (int Task, int Prompt, int Capacity)> slotContexts = [];
    (int Used, int Capacity)? generationContext;
    int requestNumber;
    bool sawIngest;
    bool sawOutput;
    public double PromptTokensPerSecond { get; private set; }
    public double EvalTokensPerSecond { get; private set; }
    public double GenerationTokensPerSecond3s { get; private set; }
    public int PromptTokens { get; private set; }
    public int GeneratedTokens { get; private set; }
    public int OffloadedLayers { get; private set; }
    public int TotalLayers { get; private set; }
    public int PromptProgressTokens { get; private set; }
    public double Progress { get; private set; }
    public double PromptProgressTokensPerSecond { get; private set; }
    public PromptReadingProgress? ActivePromptReading
    {
        get
        {
            if (Progress is not (> 0 and < 1) || PromptProgressTokens <= 0) return null;

            var latest = promptProgressSamples.LastOrDefault();
            var first = promptProgressSamples.FirstOrDefault();
            var sampleDuration = latest.Timestamp - first.Timestamp;
            var sampledTokens = latest.Tokens - first.Tokens;
            var sampledRate = sampleDuration > TimeSpan.Zero && sampledTokens > 0
                ? sampledTokens / sampleDuration.TotalSeconds
                : 0;
            var rate = sampledRate > 0 ? sampledRate : PromptProgressTokensPerSecond;
            var estimatedTotalTokens = (int)Math.Ceiling(PromptProgressTokens / Progress);
            var remainingTokens = Math.Max(0, estimatedTotalTokens - PromptProgressTokens);
            TimeSpan? remaining = rate > 0 ? TimeSpan.FromSeconds(remainingTokens / rate) : null;

            return new PromptReadingProgress(
                Progress,
                PromptProgressTokens,
                estimatedTotalTokens,
                rate,
                remaining,
                sampleDuration,
                sampledRate > 0);
        }
    }
    public double InitialGenerationTokensPerSecond => initialGenerationSamples.Count == 0 ? 0 : initialGenerationSamples.Average();
    public string ChatFormat { get; private set; } = "";
    public int ContextSlotSize { get; private set; }
    public int GpuTotalMiB { get; private set; }
    public int GpuFreeMiB { get; private set; }
    public int GpuModelMiB { get; private set; }
    public int GpuContextMiB { get; private set; }
    public int GpuComputeMiB { get; private set; }
    public string RuntimeBackend { get; private set; } = "";
    public string RuntimeGpuName { get; private set; } = "";
    public string LastError { get; private set; } = "";
    public string LastHint { get; private set; } = "";
    public List<RunIssue> Issues { get; } = [];

    public RequestActivity RequestActivityAt(DateTimeOffset observedAt) => new(
        requestPhase,
        requestStartedAt is not null && requestCompletedAt is null,
        requestStartedAt,
        requestUpdatedAt,
        requestCompletedAt,
        requestNumber,
        sawIngest,
        sawOutput,
        requestStartedAt is not null && requestCompletedAt is null && requestUpdatedAt is { } updated && observedAt - updated >= TelemetryQuietAfter,
        requestStartedAt is null ? TimeSpan.Zero : observedAt - requestStartedAt.Value,
        requestUpdatedAt is null ? TimeSpan.Zero : observedAt - requestUpdatedAt.Value,
        requestPhase == RequestPhase.Generating ? generationContext : null);

    public void Consume(string line, DateTimeOffset? startedAt = null, DateTimeOffset? observedAt = null)
    {
        var seenAt = observedAt ?? DateTimeOffset.Now;
        var p = LlamaLogParser.Parse(line);
        if (p.IsRootRequestStart)
        {
            ResetRequestMetrics();
            BeginRequest(seenAt);
        }
        else if (p.ContextSlotSize > 0 && (requestStartedAt is null || requestCompletedAt is not null))
        {
            ResetRequestMetrics();
            BeginRequest(seenAt);
        }

        var (slot, task) = p.SlotTask ?? (-1, -1);
        if (p.IsRootRequestStart || p.IsContextShift || p.IsRequestEnd)
        {
            slotContexts.Remove(slot);
            generationContext = null;
        }
        if (p.AreAllSlotsIdle) slotContexts.Clear();
        if (p.ContextSlotSize > 0)
            slotContexts[slot] = (task, p.ContextPromptTokens, p.ContextSlotSize);

        if (p.CachedPromptTokens > 0 || p.Progress > 0) TrackPhase(RequestPhase.Ingesting, seenAt);
        if (p.GenerationTokensPerSecond > 0) TrackPhase(RequestPhase.Generating, seenAt);
        if (p.IsRequestEnd || p.AreAllSlotsIdle) CompleteRequest(seenAt);
        if (p.PromptTokensPerSecond > 0) { PromptTokensPerSecond = p.PromptTokensPerSecond; PromptTokens = p.PromptTokens; }
        if (p.EvalTokensPerSecond > 0) { EvalTokensPerSecond = p.EvalTokensPerSecond; GeneratedTokens = p.EvalTokens; }
        if (p.GenerationTokensPerSecond > 0)
        {
            EvalTokensPerSecond = p.GenerationTokensPerSecond;
            GenerationTokensPerSecond3s = p.GenerationTokensPerSecond3s;
            GeneratedTokens = p.DecodedTokens;
            generationContext = slotContexts.TryGetValue(slot, out var context) && context.Task == task
                && (long)context.Prompt + p.DecodedTokens <= context.Capacity
                ? (context.Prompt + p.DecodedTokens, context.Capacity)
                : null;
            if (initialGenerationSamples.Count < 10) initialGenerationSamples.Add(p.GenerationTokensPerSecond);
        }
        if (p.TotalLayers > 0) { OffloadedLayers = p.OffloadedLayers; TotalLayers = p.TotalLayers; }
        if (p.Progress > 0)
        {
            Progress = p.Progress;
            PromptProgressTokens = p.PromptProgressTokens;
            PromptProgressTokensPerSecond = p.PromptProgressTokensPerSecond;
            RecordPromptProgress(seenAt, p.PromptProgressTokens);
        }
        if (p.ChatFormat.Length > 0) ChatFormat = p.ChatFormat;
        if (p.ContextSlotSize > 0) ContextSlotSize = p.ContextSlotSize;
        if (p.GpuTotalMiB > 0) { GpuTotalMiB = p.GpuTotalMiB; GpuFreeMiB = p.GpuFreeMiB; GpuModelMiB = p.GpuModelMiB; GpuContextMiB = p.GpuContextMiB; GpuComputeMiB = p.GpuComputeMiB; }
        if (p.RuntimeBackend.Length > 0) { RuntimeBackend = p.RuntimeBackend; RuntimeGpuName = p.RuntimeGpuName; }
        if (p.HintMessage.Length > 0) LastHint = p.HintMessage;
        if (p.IsError)
        {
            LastError = p.ErrorMessage;
            Issues.Add(new RunIssue("error", p.ErrorKind, p.ErrorMessage, startedAt is null ? 0 : Math.Max(0, (DateTimeOffset.Now - startedAt.Value).TotalSeconds)));
        }
    }

    void ResetRequestMetrics()
    {
        PromptTokensPerSecond = 0;
        EvalTokensPerSecond = 0;
        GenerationTokensPerSecond3s = 0;
        PromptTokens = 0;
        GeneratedTokens = 0;
        PromptProgressTokens = 0;
        Progress = 0;
        PromptProgressTokensPerSecond = 0;
        promptProgressSamples.Clear();
        initialGenerationSamples.Clear();
    }

    void BeginRequest(DateTimeOffset observedAt)
    {
        requestStartedAt = observedAt;
        requestUpdatedAt = observedAt;
        requestCompletedAt = null;
        requestPhase = RequestPhase.Accepted;
        requestNumber++;
        sawIngest = false;
        sawOutput = false;
    }

    void TrackPhase(RequestPhase phase, DateTimeOffset observedAt)
    {
        if (requestStartedAt is null) BeginRequest(observedAt);
        if (requestCompletedAt is not null) return;
        requestPhase = phase;
        requestUpdatedAt = observedAt;
        if (phase == RequestPhase.Ingesting) sawIngest = true;
        if (phase == RequestPhase.Generating) sawOutput = true;
    }

    void CompleteRequest(DateTimeOffset observedAt)
    {
        if (requestStartedAt is null || requestCompletedAt is not null) return;
        requestPhase = RequestPhase.Completed;
        requestUpdatedAt = observedAt;
        requestCompletedAt = observedAt;
    }

    void RecordPromptProgress(DateTimeOffset observedAt, int tokens)
    {
        if (tokens <= 0) return;
        if (promptProgressSamples.LastOrDefault() is { } last && last.Tokens == tokens) return;
        promptProgressSamples.Add(new PromptProgressSample(observedAt, tokens));
        var cutoff = observedAt - TimeSpan.FromMinutes(ReadingRateWindowMinutes);
        promptProgressSamples.RemoveAll(sample => sample.Timestamp < cutoff);
    }

    readonly record struct PromptProgressSample(DateTimeOffset Timestamp, int Tokens);
}

internal enum RequestPhase { Ready, Accepted, Ingesting, Generating, Completed }

// This describes server-visible work only. A client-side agent may think or run
// tools between requests, which llama-server deliberately cannot observe.
internal sealed record RequestActivity(
    RequestPhase Phase,
    bool IsActive,
    DateTimeOffset? StartedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? CompletedAt,
    int Number,
    bool SawIngest,
    bool SawOutput,
    bool TelemetryQuiet,
    TimeSpan Elapsed,
    TimeSpan SinceLastActivity,
    (int Used, int Capacity)? Context = null);

internal sealed record PromptReadingProgress(
    double Fraction,
    int ReadTokens,
    int EstimatedTotalTokens,
    double TokensPerSecond,
    TimeSpan? EstimatedRemaining,
    TimeSpan SampleDuration,
    bool UsesRollingWindow);

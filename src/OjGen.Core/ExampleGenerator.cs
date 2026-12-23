// ExampleGenerator.cs - Sinh test case ví dụ nhỏ cho bài ra đề.
using System.Text;

namespace OjGen.Core;

public enum ExampleOutputFormat
{
    Markdown,
    PlainText,
    Latex,
    Html,
}

public sealed class ExampleGenerationOptions
{
    public Problem Problem { get; set; } = null!;
    public Config Config { get; set; } = null!;
    public int ExampleCount { get; set; } = 3;
    public ulong Seed { get; set; }
    public ExampleOutputFormat OutputFormat { get; set; } = ExampleOutputFormat.Markdown;
    public bool IncludeOutput { get; set; } = true;
    public bool IncludeExplanation { get; set; } = true;
    public string? SolutionPath { get; set; }
    public Settings? Settings { get; set; }
    public IJobLog? Log { get; set; }
    public CancellationToken CancellationToken { get; set; } = default;
}

public sealed class ExampleTestCase
{
    public int Index { get; set; }
    public string Input { get; set; } = "";
    public string? Output { get; set; }
    public string? Explanation { get; set; }
    public string Name { get; set; } = "";
    public List<string> Tags { get; set; } = new();
}

public sealed class ExampleGenerationResult
{
    public bool Ok { get; set; }
    public string Error { get; set; } = "";
    public List<ExampleTestCase> Examples { get; } = new();
    public TimeSpan Elapsed { get; set; }
    public string FormattedOutput { get; set; } = "";

    public string ToText()
    {
        return FormattedOutput;
    }
}

public static class ExampleGenerator
{
    private const int MaxExamples = 10;
    private const int MinExamples = 1;

    public static ExampleGenerationResult Run(ExampleGenerationOptions options)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = new ExampleGenerationResult();
        string? tempDir = null;

        try
        {
            // Validate
            if (options.Problem == null)
            {
                result.Error = "Problem không được null.";
                return result;
            }
            if (options.Config == null)
            {
                result.Error = "Config không được null.";
                return result;
            }
            if (options.ExampleCount < MinExamples || options.ExampleCount > MaxExamples)
            {
                result.Error = $"Số lượng ví dụ phải trong [{MinExamples}, {MaxExamples}].";
                return result;
            }

            options.Log?.Line($"Đang sinh {options.ExampleCount} test case ví dụ cho {options.Problem.Id}...");

            var rng = new Rng(options.Seed != 0 ? options.Seed : Generator.RandomSeed());
            var examples = new List<ExampleTestCase>();

            // Prepare solution for output generation if needed
            PreparedSolution? prepared = null;
            if (options.IncludeOutput && !string.IsNullOrWhiteSpace(options.SolutionPath))
            {
                var st = options.Settings ?? Settings.Load(null, out _);
                tempDir = Path.Combine(Path.GetTempPath(), "OjGen-Examples-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);

                prepared = SolutionRunner.Prepare(options.SolutionPath, st, tempDir, false, options.Log ?? new NullLog(), options.CancellationToken);
                if (!prepared.Ok)
                {
                    options.Log?.Line($"  Cảnh báo: Không biên dịch được solution ({prepared.Error}), sẽ chỉ sinh input.");
                    prepared = null;
                }
            }

            // Generate diverse example test cases
            var generatedConfigs = GenerateDiverseConfigs(options.Problem, options.Config, options.ExampleCount);
            options.Log?.Line($"  Generated {generatedConfigs.Count} configs for {options.ExampleCount} examples");

            for (int i = 0; i < options.ExampleCount; i++)
            {
                options.CancellationToken.ThrowIfCancellationRequested();

                Config exampleConfig;
                if (i >= generatedConfigs.Count)
                {
                    options.Log?.Line($"  Config index {i} out of range (have {generatedConfigs.Count} configs), using base config");
                    // Fallback to base config
                    exampleConfig = options.Config.Clone();
                }
                else
                {
                    exampleConfig = generatedConfigs[i];
                }

                // Validate config first
                string? configError = options.Problem.ValidateConfig(exampleConfig);
                if (configError != null)
                {
                    options.Log?.Line($"  Warning: Config validation failed for example {i+1}: {configError}");
                }

                string input = options.Problem.Generate(rng, exampleConfig);

                // Validate input
                string? validationError = options.Problem.ValidateInput(input, exampleConfig);
                if (validationError != null)
                {
                    options.Log?.Line($"  Cảnh báo: Test {i + 1} không hợp lệ: {validationError}, thử lại...");
                    // Try a few more times
                    for (int retry = 0; retry < 5; retry++)
                    {
                        input = options.Problem.Generate(rng, exampleConfig);
                        validationError = options.Problem.ValidateInput(input, exampleConfig);
                        if (validationError == null) break;
                    }
                    if (validationError != null)
                    {
                        result.Error = $"Không thể sinh input hợp lệ cho ví dụ {i + 1}: {validationError}";
                        return result;
                    }
                }

                var example = new ExampleTestCase
                {
                    Index = i + 1,
                    Input = input.Trim(),
                    Name = GetExampleName(options.Problem, exampleConfig, i),
                    Tags = GetExampleTags(options.Problem, exampleConfig)
                };

                // Generate output if solution provided
                if (prepared != null && options.IncludeOutput)
                {
                    example.Output = RunSolutionForExample(prepared, example.Input, options);
                }

                // Generate explanation
                if (options.IncludeExplanation)
                {
                    example.Explanation = GenerateExplanation(options.Problem, exampleConfig, example.Input, example.Output);
                }

                examples.Add(example);
                options.Log?.Line($"  Đã sinh ví dụ {i + 1}/{options.ExampleCount}: {example.Name}");
            }

            result.Examples.AddRange(examples);
            result.FormattedOutput = FormatExamples(examples, options.OutputFormat, options.Problem);
            result.Ok = true;

            sw.Stop();
            result.Elapsed = sw.Elapsed;
            options.Log?.Line($"Hoàn tất sinh {examples.Count} ví dụ trong {result.Elapsed.TotalSeconds:F2}s");
            return result;
        }
        catch (OperationCanceledException)
        {
            result.Error = "Đã hủy theo yêu cầu.";
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            result.Elapsed = sw.Elapsed;
            result.Error = "Lỗi sinh ví dụ: " + ex.Message;
            return result;
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }

    private static List<Config> GenerateDiverseConfigs(Problem problem, Config baseConfig, int count)
    {
        var configs = new List<Config>();
        var rng = new Rng(12345); // Fixed seed for reproducibility of config selection

        // Strategy: Create configs that cover different scenarios
        // 1. Small/minimal case
        // 2. Typical/medium case
        // 3. Edge/boundary case
        // 4. Large case (if count > 3)
        // 5. Special cases based on problem type

        var paramSpecs = problem.Params.Where(p => p.Type == ParamType.Int).ToList();

        // Helper to get effective bounds from user config (baseConfig) or fall back to ParamSpec
        long GetEffectiveLo(ParamSpec ps) => baseConfig.Ints.TryGetValue(ps.Key, out var v) ? v : ps.Lo;
        long GetEffectiveHi(ParamSpec ps) => baseConfig.Ints.TryGetValue(ps.Key, out var v) ? v : ps.Hi;

        // Helper to create a config with graph-specific fixes
        Config CreateGraphConfig(Config cfg, Dictionary<string, long> overrides = null!)
        {
            cfg = cfg.Clone();
            if (overrides != null)
            {
                foreach (var kv in overrides)
                    cfg.Set(kv.Key, kv.Value);
            }
            // Ensure graph-specific requirements
            if (problem.Id == "graph")
            {
                // Ensure minN >= 2 for graph (graphs need at least 2 vertices)
                if (cfg.I("minN") < 2) cfg.Set("minN", 2);
                if (cfg.I("maxN") < 2) cfg.Set("maxN", Math.Max(2, cfg.I("maxN")));

                // If density=0, ensure minM/maxM are set with valid values
                if (cfg.I("density") == 0)
                {
                    if (!cfg.Ints.ContainsKey("minM") || cfg.I("minM") < 0)
                        cfg.Set("minM", paramSpecs.First(p => p.Key == "minM").Def);
                    if (!cfg.Ints.ContainsKey("maxM") || cfg.I("maxM") < cfg.I("minM"))
                        cfg.Set("maxM", Math.Max(cfg.I("minM"), paramSpecs.First(p => p.Key == "maxM").Def));
                }
                // Ensure simple=true when density > 0
                if (cfg.I("density") > 0 && !cfg.B("simple"))
                    cfg.Set("simple", 1L);
            }
            return cfg;
        }

        // Config 1: Small/minimal case (use user's lower bounds)
        if (count >= 1)
        {
            var cfg = baseConfig.Clone();
            foreach (var ps in paramSpecs)
            {
                if (ps.Key.StartsWith("min", StringComparison.OrdinalIgnoreCase))
                {
                    // Use user's specified min value (or default if not specified)
                    cfg.Set(ps.Key, GetEffectiveLo(ps));
                }
                else if (ps.Key.StartsWith("max", StringComparison.OrdinalIgnoreCase))
                {
                    // For max params, set to the corresponding min value (smallest valid)
                    string minKey = ps.Key.Replace("max", "min", StringComparison.OrdinalIgnoreCase);
                    var minSpec = paramSpecs.FirstOrDefault(p => p.Key == minKey);
                    if (minSpec != null)
                    {
                        long minVal = cfg.Ints.TryGetValue(minKey, out var v) ? v : GetEffectiveLo(minSpec);
                        cfg.Set(ps.Key, Math.Max(GetEffectiveLo(ps), minVal));
                    }
                    else
                    {
                        cfg.Set(ps.Key, GetEffectiveLo(ps));
                    }
                }
                else
                {
                    // Other params: use lower bound of user's range
                    cfg.Set(ps.Key, GetEffectiveLo(ps));
                }
            }
            // Ensure minM/maxM are set for graph problem
            if (problem.Id == "graph" && (!cfg.Ints.ContainsKey("minM") || !cfg.Ints.ContainsKey("maxM")))
            {
                cfg.Set("minM", paramSpecs.First(p => p.Key == "minM").Def);
                cfg.Set("maxM", paramSpecs.First(p => p.Key == "maxM").Def);
            }
            configs.Add(CreateGraphConfig(cfg));
        }

        // Config 2: Small but non-trivial (e.g., n=10-20 within user's range)
        if (count >= 2)
        {
            var cfg = baseConfig.Clone();
            foreach (var ps in paramSpecs)
            {
                long lo = GetEffectiveLo(ps);
                long hi = GetEffectiveHi(ps);
                if (ps.Key.Contains("N", StringComparison.OrdinalIgnoreCase) || ps.Key.Contains("V", StringComparison.OrdinalIgnoreCase))
                {
                    long smallVal = Math.Max(lo, Math.Min(hi, Math.Max(10, lo + (hi - lo) / 10)));
                    cfg.Set(ps.Key, smallVal);
                }
                else if (hi > lo)
                {
                    cfg.Set(ps.Key, Math.Max(lo, lo + (hi - lo) / 10));
                }
            }
            configs.Add(CreateGraphConfig(cfg));
        }

        // Config 3: Medium/typical case
        if (count >= 3)
        {
            var cfg = baseConfig.Clone();
            foreach (var ps in paramSpecs)
            {
                long lo = GetEffectiveLo(ps);
                long hi = GetEffectiveHi(ps);
                if (ps.Key.Contains("N", StringComparison.OrdinalIgnoreCase) || ps.Key.Contains("V", StringComparison.OrdinalIgnoreCase))
                {
                    long medVal = Math.Max(lo, Math.Min(hi, lo + (hi - lo) / 3));
                    cfg.Set(ps.Key, medVal);
                }
                else if (hi > lo)
                {
                    cfg.Set(ps.Key, Math.Max(lo, lo + (hi - lo) / 3));
                }
            }
            configs.Add(CreateGraphConfig(cfg));
        }

        // Config 4: Boundary/edge case (near maximum of user's range)
        if (count >= 4)
        {
            var cfg = baseConfig.Clone();
            foreach (var ps in paramSpecs)
            {
                long lo = GetEffectiveLo(ps);
                long hi = GetEffectiveHi(ps);
                if (ps.Key.Contains("N", StringComparison.OrdinalIgnoreCase) || ps.Key.Contains("V", StringComparison.OrdinalIgnoreCase))
                {
                    long edgeVal = Math.Max(lo, Math.Min(hi, hi - Math.Max(1, (hi - lo) / 20)));
                    cfg.Set(ps.Key, edgeVal);
                }
                else if (hi > lo)
                {
                    cfg.Set(ps.Key, Math.Max(lo, hi - Math.Max(1, (hi - lo) / 20)));
                }
            }
            configs.Add(CreateGraphConfig(cfg));
        }

        // Config 5+: Random diverse configs within user's range
        for (int i = configs.Count; i < count; i++)
        {
            var cfg = baseConfig.Clone();
            foreach (var ps in paramSpecs)
            {
                long lo = GetEffectiveLo(ps);
                long hi = GetEffectiveHi(ps);
                long range = hi - lo;
                if (range <= 10)
                {
                    cfg.Set(ps.Key, rng.Range(lo, hi));
                }
                else
                {
                    // Use logarithmic distribution for more variety
                    double logLo = Math.Log(Math.Max(1, lo));
                    double logHi = Math.Log(hi);
                    double logVal = logLo + (rng.Below(1000000) / 1000000.0) * (logHi - logLo);
                    long val = (long)Math.Round(Math.Exp(logVal));
                    cfg.Set(ps.Key, Math.Max(lo, Math.Min(hi, val)));
                }
            }
            configs.Add(CreateGraphConfig(cfg));
        }

        return configs;
    }

    private static string GetExampleName(Problem problem, Config config, int index)
    {
        var names = new[] { "Small", "Typical", "Edge Case", "Large", "Random 1", "Random 2", "Random 3", "Random 4", "Random 5", "Random 6" };
        string baseName = index < names.Length ? names[index] : $"Example {index + 1}";

        // Add problem-specific context
        var paramSpecs = problem.Params.Where(p => p.Type == ParamType.Int).ToList();
        var nParam = paramSpecs.FirstOrDefault(p => p.Key.Contains("N", StringComparison.OrdinalIgnoreCase) || p.Key.Contains("V", StringComparison.OrdinalIgnoreCase));

        if (nParam != null)
        {
            long nVal = config.I(nParam.Key);
            return $"{baseName} (n={Util.LL(nVal)})";
        }

        return baseName;
    }

    private static List<string> GetExampleTags(Problem problem, Config config)
    {
        var tags = new List<string>();
        var paramSpecs = problem.Params.Where(p => p.Type == ParamType.Int).ToList();
        var nParam = paramSpecs.FirstOrDefault(p => p.Key.Contains("N", StringComparison.OrdinalIgnoreCase) || p.Key.Contains("V", StringComparison.OrdinalIgnoreCase));

        if (nParam != null)
        {
            long nVal = config.I(nParam.Key);
            long range = nParam.Hi - nParam.Lo;

            if (nVal <= nParam.Lo + range / 10)
                tags.Add("small");
            else if (nVal >= nParam.Hi - range / 10)
                tags.Add("large");
            else
                tags.Add("medium");
        }

        // Check for special configs
        foreach (var ps in paramSpecs)
        {
            long val = config.I(ps.Key);
            if (val == ps.Lo) tags.Add($"min-{ps.Key}");
            if (val == ps.Hi) tags.Add($"max-{ps.Key}");
        }

        // Problem-type specific tags
        string problemId = problem.Id.ToLowerInvariant();
        if (problemId.Contains("graph")) tags.Add("graph");
        if (problemId.Contains("tree")) tags.Add("tree");
        if (problemId.Contains("array")) tags.Add("array");
        if (problemId.Contains("string")) tags.Add("string");
        if (problemId.Contains("dp")) tags.Add("dp");
        if (problemId.Contains("geometry")) tags.Add("geometry");

        return tags.Distinct().ToList();
    }

    private static string? RunSolutionForExample(PreparedSolution prepared, string input, ExampleGenerationOptions options)
    {
        try
        {
            string inputPath = Path.Combine(Path.GetTempPath(), $"example_in_{Guid.NewGuid():N}.txt");
            string outputPath = Path.Combine(Path.GetTempPath(), $"example_out_{Guid.NewGuid():N}.txt");
            string errorPath = Path.Combine(Path.GetTempPath(), $"example_err_{Guid.NewGuid():N}.txt");

            FileManager.WriteFile(inputPath, input, out _);

            var st = options.Settings ?? Settings.Load(null, out _);
            var limits = new RunLimits
            {
                TimeoutMs = st.TimeoutMs,
                MaxOutputBytes = (ulong)st.MaxOutputMB << 20,
                MemoryBytes = (ulong)st.MemoryMB << 20
            };

            var run = ProcessRunner.Run(prepared.Argv, inputPath, outputPath, errorPath,
                prepared.WorkingDirectory ?? Path.GetDirectoryName(options.SolutionPath!)!, limits, options.CancellationToken);

            string output = "";
            if (run.Status == RunStatus.Ok)
            {
                output = FileManager.ReadText(outputPath).Trim();
            }
            else
            {
                output = $"[LỖI CHẠY: {run.Status}]";
                if (run.Message.Length > 0)
                    output += $" {run.Message}";
            }

            // Cleanup
            try { File.Delete(inputPath); } catch { }
            try { File.Delete(outputPath); } catch { }
            try { File.Delete(errorPath); } catch { }

            return output;
        }
        catch (Exception ex)
        {
            return $"[LỖI: {ex.Message}]";
        }
    }

    private static string GenerateExplanation(Problem problem, Config config, string input, string? output)
    {
        var sb = new StringBuilder();
        var paramSpecs = problem.Params.Where(p => p.Type == ParamType.Int).ToList();

        sb.Append("Ví dụ này minh họa ");

        // Describe the config
        var keyParams = new List<string>();
        foreach (var ps in paramSpecs.Take(3))
        {
            long val = config.I(ps.Key);
            keyParams.Add($"{ps.Label} = {Util.LL(val)}");
        }

        if (keyParams.Count > 0)
        {
            sb.Append(string.Join(", ", keyParams));
        }
        else
        {
            sb.Append("cấu hình tiêu chuẩn");
        }

        sb.Append(". ");

        // Add problem-specific explanation
        string problemId = problem.Id.ToLowerInvariant();
        if (problemId.Contains("graph"))
        {
            sb.Append("Đồ thị được sinh ngẫu nhiên với các đỉnh và cạnh trong giới hạn cho phép.");
        }
        else if (problemId.Contains("tree"))
        {
            sb.Append("Cây được sinh ngẫu nhiên thỏa mãn điều kiện liên thông.");
        }
        else if (problemId.Contains("array"))
        {
            sb.Append("Mảng được sinh ngẫu nhiên với các giá trị trong miền cho phép.");
        }
        else if (problemId.Contains("string"))
        {
            sb.Append("Chuỗi được sinh ngẫu nhiên theo định dạng bài toán.");
        }
        else if (problemId.Contains("geometry"))
        {
            sb.Append("Các điểm/hình học được sinh ngẫu nhiên trong mặt phẳng.");
        }
        else
        {
            sb.Append("Đầu vào được sinh ngẫu nhiên theo các tham số cấu hình.");
        }

        if (!string.IsNullOrWhiteSpace(output) && !output.StartsWith("[LỖI"))
        {
            sb.Append($" Output mẫu cho thấy kết quả mong đợi.");
        }

        return sb.ToString();
    }

    private static string FormatExamples(List<ExampleTestCase> examples, ExampleOutputFormat format, Problem problem)
    {
        return format switch
        {
            ExampleOutputFormat.Markdown => FormatAsMarkdown(examples, problem),
            ExampleOutputFormat.PlainText => FormatAsPlainText(examples, problem),
            ExampleOutputFormat.Latex => FormatAsLatex(examples, problem),
            ExampleOutputFormat.Html => FormatAsHtml(examples, problem),
            _ => FormatAsMarkdown(examples, problem),
        };
    }

    private static string FormatAsMarkdown(List<ExampleTestCase> examples, Problem problem)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Ví dụ mẫu cho bài: {problem.Title} ({problem.Id})");
        sb.AppendLine();
        sb.AppendLine($"*Sinh tự động bởi OjGen ExampleGenerator - {DateTime.Now:yyyy-MM-dd HH:mm}*");
        sb.AppendLine();

        foreach (var ex in examples)
        {
            sb.AppendLine($"## Ví dụ {ex.Index}: {ex.Name}");
            if (ex.Tags.Count > 0)
            {
                sb.AppendLine($"*Tags: {string.Join(", ", ex.Tags)}*");
            }
            sb.AppendLine();

            sb.AppendLine("**Đầu vào:**");
            sb.AppendLine("```");
            sb.AppendLine(ex.Input);
            sb.AppendLine("```");
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(ex.Output))
            {
                sb.AppendLine("**Đầu ra:**");
                sb.AppendLine("```");
                sb.AppendLine(ex.Output);
                sb.AppendLine("```");
                sb.AppendLine();
            }

            if (!string.IsNullOrWhiteSpace(ex.Explanation))
            {
                sb.AppendLine("**Giải thích:**");
                sb.AppendLine(ex.Explanation);
                sb.AppendLine();
            }

            sb.AppendLine("---");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string FormatAsPlainText(List<ExampleTestCase> examples, Problem problem)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"VI DU MAU CHO BAI: {problem.Title} ({problem.Id})");
        sb.AppendLine($"Sinh tu dong boi OjGen ExampleGenerator - {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine(new string('=', 60));
        sb.AppendLine();

        foreach (var ex in examples)
        {
            sb.AppendLine($"VI DU {ex.Index}: {ex.Name}");
            if (ex.Tags.Count > 0)
            {
                sb.AppendLine($"Tags: {string.Join(", ", ex.Tags)}");
            }
            sb.AppendLine(new string('-', 40));

            sb.AppendLine("DAU VAO:");
            sb.AppendLine(ex.Input);
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(ex.Output))
            {
                sb.AppendLine("DAU RA:");
                sb.AppendLine(ex.Output);
                sb.AppendLine();
            }

            if (!string.IsNullOrWhiteSpace(ex.Explanation))
            {
                sb.AppendLine("GIAI THICH:");
                sb.AppendLine(ex.Explanation);
                sb.AppendLine();
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string FormatAsLatex(List<ExampleTestCase> examples, Problem problem)
    {
        var sb = new StringBuilder();
        sb.AppendLine("% Ví dụ mẫu cho bài: " + EscapeLatex(problem.Title) + " (" + problem.Id + ")");
        sb.AppendLine("% Sinh tự động bởi OjGen ExampleGenerator - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        sb.AppendLine();
        sb.AppendLine("\\section*{Ví dụ mẫu}");
        sb.AppendLine();

        foreach (var ex in examples)
        {
            sb.AppendLine("\\subsection*{" + EscapeLatex($"Ví dụ {ex.Index}: {ex.Name}") + "}");
            if (ex.Tags.Count > 0)
            {
                sb.AppendLine("\\textit{Tags: " + EscapeLatex(string.Join(", ", ex.Tags)) + "}");
            }
            sb.AppendLine();

            sb.AppendLine("\\textbf{Đầu vào:}");
            sb.AppendLine("\\begin{verbatim}");
            sb.AppendLine(ex.Input);
            sb.AppendLine("\\end{verbatim}");
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(ex.Output))
            {
                sb.AppendLine("\\textbf{Đầu ra:}");
                sb.AppendLine("\\begin{verbatim}");
                sb.AppendLine(ex.Output);
                sb.AppendLine("\\end{verbatim}");
                sb.AppendLine();
            }

            if (!string.IsNullOrWhiteSpace(ex.Explanation))
            {
                sb.AppendLine("\\textbf{Giải thích:}");
                sb.AppendLine(EscapeLatex(ex.Explanation));
                sb.AppendLine();
            }

            sb.AppendLine("\\vspace{1em}");
            sb.AppendLine("\\hrule");
            sb.AppendLine("\\vspace{1em}");
        }

        return sb.ToString();
    }

    private static string EscapeLatex(string input)
    {
        return input
            .Replace("\\", "\\textbackslash{}")
            .Replace("{", "\\{")
            .Replace("}", "\\}")
            .Replace("$", "\\$")
            .Replace("&", "\\&")
            .Replace("%", "\\%")
            .Replace("#", "\\#")
            .Replace("_", "\\_")
            .Replace("~", "\\textasciitilde{}")
            .Replace("^", "\\textasciicircum{}");
    }

    private static string FormatAsHtml(List<ExampleTestCase> examples, Problem problem)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html><head><meta charset=\"utf-8\"><title>Ví dụ mẫu - " + EscapeHtml(problem.Title) + "</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body { font-family: Arial, sans-serif; max-width: 800px; margin: 20px auto; padding: 20px; }");
        sb.AppendLine("h1 { color: #333; } h2 { color: #555; border-bottom: 1px solid #ddd; padding-bottom: 5px; }");
        sb.AppendLine("pre { background: #f5f5f5; padding: 10px; border-radius: 4px; overflow-x: auto; }");
        sb.AppendLine("code { font-family: 'Consolas', 'Monospace'; }");
        sb.AppendLine(".tags { color: #888; font-size: 0.9em; }");
        sb.AppendLine(".explanation { background: #e8f4fd; padding: 10px; border-radius: 4px; border-left: 4px solid #2196F3; }");
        sb.AppendLine("hr { margin: 30px 0; }");
        sb.AppendLine("</style></head><body>");
        sb.AppendLine("<h1>Ví dụ mẫu cho bài: " + EscapeHtml(problem.Title) + " (" + EscapeHtml(problem.Id) + ")</h1>");
        sb.AppendLine("<p><em>Sinh tự động bởi OjGen ExampleGenerator - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "</em></p>");

        foreach (var ex in examples)
        {
            sb.AppendLine("<h2>Ví dụ " + ex.Index + ": " + EscapeHtml(ex.Name) + "</h2>");
            if (ex.Tags.Count > 0)
            {
                sb.AppendLine("<p class=\"tags\">Tags: " + EscapeHtml(string.Join(", ", ex.Tags)) + "</p>");
            }

            sb.AppendLine("<h3>Đầu vào</h3>");
            sb.AppendLine("<pre><code>" + EscapeHtml(ex.Input) + "</code></pre>");

            if (!string.IsNullOrWhiteSpace(ex.Output))
            {
                sb.AppendLine("<h3>Đầu ra</h3>");
                sb.AppendLine("<pre><code>" + EscapeHtml(ex.Output) + "</code></pre>");
            }

            if (!string.IsNullOrWhiteSpace(ex.Explanation))
            {
                sb.AppendLine("<div class=\"explanation\"><strong>Giải thích:</strong> " + EscapeHtml(ex.Explanation) + "</div>");
            }

            sb.AppendLine("<hr/>");
        }

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string EscapeHtml(string input)
    {
        return input
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }

    private sealed class NullLog : IJobLog
    {
        public void Write(string text) { }
        public void Progress(string phase, int done, int total) { }
    }
}
// LimitEstimator.cs - Tu dong uoc luong time/memory limit cho bai toan.
using System.Diagnostics;
using System.Text;

namespace OjGen.Core;

public sealed class LimitEstimationResult
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public TimeSpan TotalTime { get; set; }
    public int ConfigsTested { get; set; }
    public int TestsPerConfig { get; set; }
    public List<LimitEstimationPoint> Points { get; set; } = new();
    public LimitRecommendation? Recommendation { get; set; }

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== TIME/MEMORY LIMIT ESTIMATION ===");
        sb.AppendLine($"Configs tested: {ConfigsTested}");
        sb.AppendLine($"Tests per config: {TestsPerConfig}");
        sb.AppendLine($"Total time: {TotalTime.TotalSeconds:F1}s");
        sb.AppendLine();

        if (!Ok)
        {
            sb.AppendLine("ERROR: " + Error);
            return sb.ToString();
        }

        sb.AppendLine("MEASUREMENT POINTS:");
        sb.AppendLine("  Config | n-range | Avg Time | Max Time | P95 Time | Avg Mem | Peak Mem");
        sb.AppendLine("  -------|---------|----------|----------|----------|---------|---------");
        foreach (var p in Points)
        {
            sb.AppendLine($"  {p.ConfigName,-6} | {p.NRange,-7} | {p.AvgTimeMs,7:F1}ms | {p.MaxTimeMs,7}ms | {p.P95TimeMs,7:F1}ms | {Util.FmtBytes((ulong)p.AvgMemoryBytes),7} | {Util.FmtBytes((ulong)p.PeakMemoryBytes),7}");
        }
        sb.AppendLine();

        if (Recommendation != null)
        {
            sb.AppendLine("RECOMMENDATION:");
            sb.AppendLine($"  Time Limit:    {Recommendation.RecommendedTimeLimitMs} ms (safety factor: {Recommendation.TimeSafetyFactor:F1}x)");
            sb.AppendLine($"  Memory Limit:  {Util.FmtBytes((ulong)Recommendation.RecommendedMemoryBytes)} (safety factor: {Recommendation.MemorySafetyFactor:F1}x)");
            sb.AppendLine($"  Detected Complexity: {Recommendation.DetectedComplexity}");
            sb.AppendLine($"  Confidence:    {Recommendation.Confidence:P0}");
            sb.AppendLine();
            sb.AppendLine("  Rationale:");
            foreach (var r in Recommendation.Rationale)
                sb.AppendLine($"    - {r}");
        }

        return sb.ToString();
    }
}

public sealed class LimitEstimationPoint
{
    public string ConfigName { get; set; } = "";
    public string NRange { get; set; } = "";
    public double AvgTimeMs { get; set; }
    public long MaxTimeMs { get; set; }
    public double P95TimeMs { get; set; }
    public long AvgMemoryBytes { get; set; }
    public long PeakMemoryBytes { get; set; }
    public int OkCount { get; set; }
    public int TleCount { get; set; }
    public int MleCount { get; set; }
    public int ReCount { get; set; }
}

public sealed class LimitRecommendation
{
    public int RecommendedTimeLimitMs { get; set; }
    public ulong RecommendedMemoryBytes { get; set; }
    public double TimeSafetyFactor { get; set; }
    public double MemorySafetyFactor { get; set; }
    public string DetectedComplexity { get; set; } = "Unknown";
    public double Confidence { get; set; }
    public List<string> Rationale { get; set; } = new();
}

public sealed class LimitEstimatorOptions
{
    public Problem Problem { get; set; } = null!;
    public Config BaseConfig { get; set; } = null!;
    public string SolutionPath { get; set; } = "";
    public Settings? Settings { get; set; }
    public IJobLog? Log { get; set; }
    public int TestsPerConfig { get; set; } = 10;
    public int MinScaleFactor { get; set; } = 1;
    public int MaxScaleFactor { get; set; } = 10;
    public int ScaleSteps { get; set; } = 5;
    public double TimeSafetyFactor { get; set; } = 5.0;
    public double MemorySafetyFactor { get; set; } = 2.0;
    public CancellationToken CancellationToken { get; set; } = default;
}

public static class LimitEstimator
{
    public static LimitEstimationResult Run(LimitEstimatorOptions options)
    {
        var sw = Stopwatch.StartNew();
        var result = new LimitEstimationResult();

        try
        {
            if (!File.Exists(options.SolutionPath))
            {
                result.Error = $"Khong tim thay solution: {options.SolutionPath}";
                result.Ok = false;
                return result;
            }

            var st = options.Settings ?? Settings.Load(null, out _);
            var tempDir = Path.Combine(Path.GetTempPath(), "OjGen-Estimate-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            // Prepare solution
            var prepared = SolutionRunner.Prepare(options.SolutionPath, st, tempDir, false, options.Log ?? new NullLog(), options.CancellationToken);
            if (!prepared.Ok)
            {
                result.Error = $"Khong bien dich duoc solution: {prepared.Error}";
                result.Ok = false;
                return result;
            }

            var limits = new RunLimits
            {
                TimeoutMs = st.TimeoutMs,
                MaxOutputBytes = (ulong)st.MaxOutputMB << 20,
                MemoryBytes = (ulong)st.MemoryMB << 20
            };

            // Determine which parameter to scale (typically N)
            var scaleParam = FindScaleParameter(options.Problem, options.BaseConfig);
            if (scaleParam == null)
            {
                result.Error = "Khong tim thay tham so co the scale (vd: minN/maxN, minV/maxV).";
                result.Ok = false;
                return result;
            }

            options.Log?.Line($"Dang uoc luong limit bang cach scale tham so '{scaleParam.Key}'...");

            // Generate scale factors
            var scaleFactors = GenerateScaleFactors(options.MinScaleFactor, options.MaxScaleFactor, options.ScaleSteps);

            var points = new List<LimitEstimationPoint>();
            var rng = new Rng(12345); // Fixed seed for reproducibility

            foreach (var factor in scaleFactors)
            {
                options.CancellationToken.ThrowIfCancellationRequested();

                var config = options.BaseConfig.Clone();
                long baseValue = config.I(scaleParam.Key);
                // Prevent overflow: check before multiplication
                long scaledValue;
                if (baseValue > 0 && factor > long.MaxValue / baseValue)
                {
                    scaledValue = scaleParam.Hi;
                }
                else if (baseValue < 0 && factor < long.MinValue / baseValue)
                {
                    scaledValue = scaleParam.Lo;
                }
                else
                {
                    scaledValue = Math.Max(scaleParam.Lo, Math.Min(scaleParam.Hi, (long)(baseValue * factor)));
                }
                config.Set(scaleParam.Key, scaledValue);

                // For range parameters, also scale the max if it exists
                string maxKey = scaleParam.Key.Replace("min", "max");
                if (options.Problem.Params.Any(p => p.Key == maxKey))
                {
                    long baseMax = config.I(maxKey);
                    long scaledMax;
                    if (baseMax > 0 && factor > long.MaxValue / baseMax)
                    {
                        scaledMax = scaleParam.Hi;
                    }
                    else if (baseMax < 0 && factor < long.MinValue / baseMax)
                    {
                        scaledMax = scaleParam.Lo;
                    }
                    else
                    {
                        scaledMax = Math.Max(scaleParam.Lo, Math.Min(scaleParam.Hi, (long)(baseMax * factor)));
                    }
                    config.Set(maxKey, scaledMax);
                }

                var configName = $"{scaleParam.Key}={scaledValue}";
                options.Log?.Line($"  Testing {configName} (factor {factor}x)...");

                var point = RunConfigEstimation(options.Problem, config, prepared, limits, options, configName, rng);
                points.Add(point);

                result.ConfigsTested++;
                result.TestsPerConfig = options.TestsPerConfig;
            }

            // Analyze results and generate recommendation
            var recommendation = AnalyzeResults(points, options);
            result.Recommendation = recommendation;
            result.Points = points;
            result.Ok = true;

            sw.Stop();
            result.TotalTime = sw.Elapsed;
            options.Log?.Line($"Estimation hoan tat: Time={recommendation.RecommendedTimeLimitMs}ms, Mem={Util.FmtBytes((ulong)recommendation.RecommendedMemoryBytes)}");
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            result.TotalTime = sw.Elapsed;
            result.Error = "Loi estimation: " + ex.Message;
            result.Ok = false;
            return result;
        }
    }

    private static ParamSpec? FindScaleParameter(Problem problem, Config config)
    {
        // Prefer N-like parameters
        var preferred = new[] { "minN", "maxN", "n", "minV", "maxV", "minNodes", "maxNodes" };
        foreach (var key in preferred)
        {
            var ps = problem.Params.FirstOrDefault(p => p.Key == key);
            if (ps != null && ps.Type == ParamType.Int)
            {
                long v = config.I(key);
                if (v > 0) return ps;
            }
        }

        // Fallback: any int param with value > 0
        foreach (var ps in problem.Params)
        {
            if (ps.Type == ParamType.Int)
            {
                long v = config.I(ps.Key);
                if (v > 0) return ps;
            }
        }

        return null;
    }

    private static List<double> GenerateScaleFactors(int min, int max, int steps)
    {
        var factors = new List<double>();
        if (steps <= 1)
        {
            factors.Add(1.0);
            return factors;
        }
        if (min > max)
        {
            // Swap to handle invalid input gracefully
            (min, max) = (max, min);
        }

        double logMin = Math.Log(min);
        double logMax = Math.Log(max);
        for (int i = 0; i < steps; i++)
        {
            double t = (double)i / (steps - 1);
            double logVal = logMin + t * (logMax - logMin);
            factors.Add(Math.Round(Math.Exp(logVal), 2));
        }
        return factors.Distinct().OrderBy(f => f).ToList();
    }

    private static LimitEstimationPoint RunConfigEstimation(
        Problem problem, Config config, PreparedSolution prepared, RunLimits limits,
        LimitEstimatorOptions options, string configName, Rng rng)
    {
        var point = new LimitEstimationPoint { ConfigName = configName };
        var times = new List<long>();
        var memories = new List<ulong>();

        // Get N range for display
        string nRange = "";
        if (problem.Params.Any(p => p.Key == "minN" || p.Key == "maxN"))
        {
            long minN = config.I("minN");
            long maxN = config.I("maxN");
            nRange = $"{minN}..{maxN}";
        }
        else
        {
            // Find first int param
            var firstInt = problem.Params.FirstOrDefault(p => p.Type == ParamType.Int);
            if (firstInt != null)
                nRange = config.I(firstInt.Key).ToString();
        }
        point.NRange = nRange;

        string uniqueId = Guid.NewGuid().ToString("N")[..8];
        string inputPath = Path.Combine(Path.GetTempPath(), $"estimate_{uniqueId}.inp");
        string outPath = Path.Combine(Path.GetTempPath(), $"estimate_{uniqueId}.out");
        string errPath = Path.Combine(Path.GetTempPath(), $"estimate_{uniqueId}.err");

        for (int i = 0; i < options.TestsPerConfig; i++)
        {
            options.CancellationToken.ThrowIfCancellationRequested();

            string input = problem.Generate(rng, config);
            if (problem.ValidateInput(input, config) != null)
                continue;

            FileManager.WriteFile(inputPath, input, out _);

            string workingDir = prepared.WorkingDirectory ?? Path.GetDirectoryName(options.SolutionPath) ?? Path.GetTempPath();
            var run = ProcessRunner.Run(prepared.Argv, inputPath, outPath, errPath,
                workingDir, limits, options.CancellationToken);

            switch (run.Status)
            {
                case RunStatus.Ok:
                    point.OkCount++;
                    times.Add(run.ElapsedMs);
                    memories.Add(run.PeakMemoryBytes);
                    break;
                case RunStatus.Timeout:
                    point.TleCount++;
                    break;
                case RunStatus.RuntimeError:
                    if (limits.MemoryBytes > 0 &&
                        (run.Message.Contains("memory", StringComparison.OrdinalIgnoreCase) ||
                         run.Message.Contains("bộ nhớ", StringComparison.OrdinalIgnoreCase) ||
                         run.Message.Contains("out of memory", StringComparison.OrdinalIgnoreCase) ||
                         run.Message.Contains("allocation failed", StringComparison.OrdinalIgnoreCase)))
                        point.MleCount++;
                    else
                        point.ReCount++;
                    break;
                default:
                    point.ReCount++;
                    break;
            }
        }

        if (times.Count > 0)
        {
            point.AvgTimeMs = times.Average();
            point.MaxTimeMs = times.Max();
            times.Sort();
            // P95 index: use proper 0-based indexing. For n elements, P95 is at ceil(0.95 * n) - 1
            int p95Idx = Math.Min(times.Count - 1, Math.Max(0, (int)Math.Ceiling(times.Count * 0.95) - 1));
            point.P95TimeMs = times[p95Idx];
        }

        if (memories.Count > 0)
        {
            point.AvgMemoryBytes = (long)memories.Average(m => (decimal)m);
            point.PeakMemoryBytes = (long)memories.Max();
        }

        return point;
    }

    private static LimitRecommendation AnalyzeResults(List<LimitEstimationPoint> points, LimitEstimatorOptions options)
    {
        var rec = new LimitRecommendation();
        var validPoints = points.Where(p => p.OkCount > 0).ToList();

        if (validPoints.Count == 0)
        {
            rec.DetectedComplexity = "Unknown (all tests failed)";
            rec.Confidence = 0;
            rec.Rationale.Add("No successful runs to analyze");
            rec.RecommendedTimeLimitMs = options.Settings?.TimeoutMs ?? 2000;
            rec.RecommendedMemoryBytes = options.Settings?.MemoryMB > 0 ? (ulong)options.Settings.MemoryMB << 20 : 256UL << 20;
            return rec;
        }

        // Time limit: use max P95 across all configs * safety factor (maxTime >= P95 by definition, but keep both for clarity)
        double maxP95 = validPoints.Max(p => p.P95TimeMs);
        double maxTime = validPoints.Max(p => p.MaxTimeMs);
        // maxTime is always >= P95TimeMs, so Math.Max is redundant but harmless
        rec.RecommendedTimeLimitMs = (int)Math.Ceiling(maxTime * options.TimeSafetyFactor);
        rec.TimeSafetyFactor = options.TimeSafetyFactor;

        // Memory limit: use max peak across all configs * safety factor
        ulong maxMem = (ulong)validPoints.Max(p => p.PeakMemoryBytes);
        // Use decimal to avoid precision loss for large values (> 2^53)
        decimal maxMemDecimal = maxMem;
        decimal safetyFactorDecimal = (decimal)options.MemorySafetyFactor;
        rec.RecommendedMemoryBytes = (ulong)Math.Ceiling(maxMemDecimal * safetyFactorDecimal);
        rec.MemorySafetyFactor = options.MemorySafetyFactor;

        // Detect complexity class
        rec.DetectedComplexity = DetectComplexity(validPoints);
        rec.Confidence = CalculateConfidence(validPoints, rec.DetectedComplexity);

        // Generate rationale
        rec.Rationale.Add($"Max observed P95 time: {maxP95:F1}ms, Max time: {maxTime}ms");
        rec.Rationale.Add($"Applied time safety factor: {options.TimeSafetyFactor}x");
        rec.Rationale.Add($"Max observed memory: {Util.FmtBytes((ulong)maxMem)}");
        rec.Rationale.Add($"Applied memory safety factor: {options.MemorySafetyFactor}x");
        rec.Rationale.Add($"Detected complexity: {rec.DetectedComplexity} (confidence: {rec.Confidence:P0})");

        if (points.Any(p => p.TleCount > 0))
            rec.Rationale.Add($"WARNING: {points.Sum(p => p.TleCount)} TLE(s) observed during estimation");
        if (points.Any(p => p.MleCount > 0))
            rec.Rationale.Add($"WARNING: {points.Sum(p => p.MleCount)} MLE(s) observed during estimation");
        if (points.Any(p => p.ReCount > 0))
            rec.Rationale.Add($"WARNING: {points.Sum(p => p.ReCount)} runtime error(s) observed");

        return rec;
    }

    private static string DetectComplexity(List<LimitEstimationPoint> points)
    {
        if (points.Count < 3) return "Insufficient data";

        // Extract N and time pairs
        var data = new List<(double N, double Time)>();
        foreach (var p in points)
        {
            if (p.OkCount > 0 && double.TryParse(p.NRange.Split("..")[0], out double n))
            {
                data.Add((n, p.AvgTimeMs));
            }
        }

        if (data.Count < 3) return "Insufficient data";

        // Fit to common complexity classes using log-log regression
        // log(Time) = a + b * log(N)
        double sumLogN = 0, sumLogT = 0, sumLogNLogT = 0, sumLogN2 = 0;
        foreach (var (n, t) in data)
        {
            if (n <= 0 || t <= 0) continue;
            double logN = Math.Log(n);
            double logT = Math.Log(t);
            sumLogN += logN;
            sumLogT += logT;
            sumLogNLogT += logN * logT;
            sumLogN2 += logN * logN;
        }

        int m = data.Count;
        double denom = m * sumLogN2 - sumLogN * sumLogN;
        if (Math.Abs(denom) < 1e-9) return "Unknown";

        double b = (m * sumLogNLogT - sumLogN * sumLogT) / denom; // Exponent
        double a = (sumLogT - b * sumLogN) / m; // Coefficient

        // Classify based on exponent b
        return b switch
        {
            < 0.3 => "O(1) or O(log N)",
            >= 0.3 and < 0.7 => "O(sqrt(N)) or O(N^0.5)",
            >= 0.7 and < 1.3 => "O(N) linear",
            >= 1.3 and < 1.7 => "O(N log N) or O(N^1.5)",
            >= 1.7 and < 2.3 => "O(N^2) quadratic",
            >= 2.3 and < 3.3 => "O(N^3) cubic",
            _ => $"O(N^{b:F1})"
        };
    }

    private static double CalculateConfidence(List<LimitEstimationPoint> points, string complexity)
    {
        if (points.Count < 3) return 0.3;
        if (complexity.Contains("Unknown") || complexity.Contains("Insufficient")) return 0.2;

        // Check if we have TLEs or MLEs
        int totalTests = points.Sum(p => p.OkCount + p.TleCount + p.MleCount + p.ReCount);
        int failedTests = points.Sum(p => p.TleCount + p.MleCount + p.ReCount);
        if (totalTests == 0) return 0.1;

        double successRate = (double)(totalTests - failedTests) / totalTests;
        double pointFactor = Math.Min(1.0, points.Count / 5.0);

        return successRate * pointFactor * 0.9;
    }

    private sealed class NullLog : IJobLog
    {
        public void Write(string text) { }
        public void Progress(string phase, int done, int total) { }
    }
}
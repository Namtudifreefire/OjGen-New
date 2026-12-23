// MultiSolutionVerifier.cs - Chạy nhiều lời giải cùng lúc, so sánh output để tìm bug.
using System.Diagnostics;
using System.Text;

namespace OjGen.Core;

public sealed class MultiSolutionResult
{
    public bool Ok { get; set; }
    public bool Cancelled { get; set; }
    public string? Error { get; set; }
    public List<SolutionRunResult> Results { get; set; } = new();
    public List<MismatchDetail> Mismatches { get; set; } = new();
    public TimeSpan TotalTime { get; set; }
    public int TestsRun { get; set; }
    public int TestsPassed { get; set; }
    public int TestsFailed { get; set; }

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== MULTI-SOLUTION VERIFICATION ===");
        sb.AppendLine($"Solutions tested: {Results.Count}");
        sb.AppendLine($"Tests run: {TestsRun}");
        sb.AppendLine($"Tests passed (all solutions agree): {TestsPassed}");
        sb.AppendLine($"Tests failed (mismatch): {TestsFailed}");
        sb.AppendLine($"Total time: {TotalTime.TotalSeconds:F1}s");
        sb.AppendLine();

        if (Mismatches.Count > 0)
        {
            sb.AppendLine("MISMATCHES FOUND:");
            foreach (var m in Mismatches.Take(20))
            {
                sb.AppendLine($"  Test {m.TestIndex}: {m.Detail}");
                foreach (var sol in m.SolutionOutputs)
                {
                    sb.AppendLine($"    {sol.Key}: {sol.Value.Substring(0, Math.Min(100, sol.Value.Length))}{(sol.Value.Length > 100 ? "..." : "")}");
                }
            }
            if (Mismatches.Count > 20) sb.AppendLine($"  ... and {Mismatches.Count - 20} more");
        }
        else
        {
            sb.AppendLine("All solutions produced identical output on all tests.");
        }

        sb.AppendLine();
        sb.AppendLine("PER-SOLUTION SUMMARY:");
        foreach (var r in Results)
        {
            sb.AppendLine($"  {r.SolutionName}: OK={r.OkCount}, TLE={r.TleCount}, MLE={r.MleCount}, RE={r.ReCount}, WA={r.WaCount}, MaxTime={r.MaxTimeMs}ms");
        }

        return sb.ToString();
    }
}

public sealed class SolutionRunResult
{
    public string SolutionName { get; set; } = "";
    public string SolutionPath { get; set; } = "";
    public int OkCount { get; set; }
    public int TleCount { get; set; }
    public int MleCount { get; set; }
    public int ReCount { get; set; }
    public int WaCount { get; set; }
    public long MaxTimeMs { get; set; }
    public long PeakMemoryBytes { get; set; }
    public List<string> Outputs { get; set; } = new(); // Per-test output
    public List<RunStatus> Statuses { get; set; } = new();
}

public sealed record MismatchDetail(int TestIndex, string Detail, Dictionary<string, string> SolutionOutputs);

public sealed class MultiSolutionVerifier
{
    public static MultiSolutionResult Run(
        Problem problem, Config config,
        List<string> solutionPaths,
        Settings settings,
        int testCount,
        ulong? seed,
        IJobLog log,
        CancellationToken ct = default,
        bool ignoreWhitespace = true,
        string? referencePath = null)
    {
        var report = new MultiSolutionResult();
        var stopwatch = Stopwatch.StartNew();
        var sw = Stopwatch.StartNew();

        string tempDir = Path.Combine(Path.GetTempPath(), "OjGen-MultiSol-" + Guid.NewGuid().ToString("N"));
        try
        {
            if (solutionPaths.Count < 2)
            {
                report.Error = "Cần ít nhất 2 lời giải để so sánh.";
                return report;
            }

            // Prepare all solutions
            Directory.CreateDirectory(tempDir);
            Directory.CreateDirectory(tempDir);
            var preparedSolutions = new List<(string Name, PreparedSolution Solution, string Dir)>();

            foreach (var solPath in solutionPaths)
            {
                if (!File.Exists(solPath))
                {
                    report.Error = $"Không tìm thấy lời giải: {solPath}";
                    // Cleanup temp dir on early return
                    try { Directory.Delete(tempDir, true); } catch { }
                    return report;
                }

                string name = Path.GetFileNameWithoutExtension(solPath);
                string solDir = Path.Combine(tempDir, name);
                Directory.CreateDirectory(solDir);

                var prepared = SolutionRunner.Prepare(solPath, settings, solDir, false, log, ct);
                if (!prepared.Ok)
                {
                    report.Error = $"Lời giải {name}: {prepared.Error}";
                    // Cleanup temp dir on early return
                    try { Directory.Delete(tempDir, true); } catch { }
                    return report;
                }
                preparedSolutions.Add((name, prepared, solDir));
            }

            // Prepare reference if provided
            List<string>? referenceArgv = null;
            string? referenceCwd = null;
            if (!string.IsNullOrWhiteSpace(referencePath) && File.Exists(referencePath))
            {
                string refDir = Path.Combine(tempDir, "reference");
                Directory.CreateDirectory(refDir);
                var reference = SolutionRunner.Prepare(referencePath, settings, refDir, false, log, ct);
                if (!reference.Ok)
                {
                    report.Error = $"Lời giải tham chiếu: {reference.Error}";
                    return report;
                }
                referenceArgv = reference.Argv;
                referenceCwd = string.IsNullOrEmpty(reference.WorkingDirectory) ? refDir : reference.WorkingDirectory;
            }

            // Initialize results - use index to avoid O(n²) lookup
            var results = new List<SolutionRunResult>();
            for (int idx = 0; idx < preparedSolutions.Count; idx++)
            {
                var p = preparedSolutions[idx];
                results.Add(new SolutionRunResult
                {
                    SolutionName = p.Name,
                    SolutionPath = solutionPaths[idx]
                });
            }

            string inputPath = Path.Combine(tempDir, "multi.inp");
            string outPath = Path.Combine(tempDir, "multi.out");
            string errPath = Path.Combine(tempDir, "multi.err");
            string refOutPath = Path.Combine(tempDir, "multi.ref.out");

            var rng = new Rng(seed ?? (ulong)Environment.TickCount);
            var limits = new RunLimits
            {
                TimeoutMs = settings.TimeoutMs,
                MaxOutputBytes = (ulong)settings.MaxOutputMB << 20,
                MemoryBytes = settings.MemoryMB <= 0 ? 0UL : (ulong)settings.MemoryMB << 20
            };

            int testsPassed = 0;
            int testsFailed = 0;

            for (int i = 0; i < testCount; i++)
            {
                if (ct.IsCancellationRequested)
                {
                    report.Cancelled = true;
                    report.Error = "Đã hủy.";
                    break;
                }

                // Generate input
                string input = problem.Generate(rng, config);
                if (problem.ValidateInput(input, config) != null)
                {
                    log.Line($"  Test {i+1}: Generated input invalid, skipping");
                    continue;
                }

                if (!FileManager.WriteFile(inputPath, input, out _))
                    {
                        log.Line($"  Test {i+1}: Failed to write input file, skipping");
                        continue;
                    }

                // Run all solutions on this input
                var solutionOutputs = new Dictionary<string, string>();
                var solutionStatuses = new Dictionary<string, RunStatus>();

                bool anyFailed = false;
                for (int solIdx = 0; solIdx < preparedSolutions.Count; solIdx++)
                {
                    var (name, prepared, solDir) = preparedSolutions[solIdx];
                    var run = ProcessRunner.Run(prepared.Argv, inputPath, outPath, errPath,
                        string.IsNullOrEmpty(prepared.WorkingDirectory) ? solDir : prepared.WorkingDirectory,
                        limits, ct);

                    string output = FileManager.ReadText(outPath);
                    solutionOutputs[name] = output;
                    solutionStatuses[name] = run.Status;

                    var res = results[solIdx];
                    res.Outputs.Add(output);
                    res.Statuses.Add(run.Status);
                    res.MaxTimeMs = Math.Max(res.MaxTimeMs, run.ElapsedMs);
                    res.PeakMemoryBytes = Math.Max(res.PeakMemoryBytes, (long)run.PeakMemoryBytes);

                    switch (run.Status)
                    {
                        case RunStatus.Ok: res.OkCount++; break;
                        case RunStatus.Timeout: res.TleCount++; anyFailed = true; break;
                        case RunStatus.RuntimeError:
                            if (limits.MemoryBytes > 0 &&
                                (run.Message.Contains("memory", StringComparison.OrdinalIgnoreCase) ||
                                 run.Message.Contains("bộ nhớ", StringComparison.OrdinalIgnoreCase) ||
                                 run.Message.Contains("out of memory", StringComparison.OrdinalIgnoreCase) ||
                                 run.Message.Contains("allocation failed", StringComparison.OrdinalIgnoreCase)))
                                res.MleCount++;
                            else
                                res.ReCount++;
                            anyFailed = true;
                            break;
                        default: res.ReCount++; anyFailed = true; break;
                    }
                }

                // Check for mismatches
                bool hasMismatch = false;
                if (!anyFailed && solutionOutputs.Count > 0)
                {
                    var first = solutionOutputs.First();
                    bool allMatch = solutionOutputs.All(kv => OutputsEqual(kv.Value, first.Value, ignoreWhitespace));

                    if (!allMatch)
                    {
                        testsFailed++;
                        hasMismatch = true;
                        var mismatch = new MismatchDetail(i, "Output mismatch between solutions", new(solutionOutputs));
                        report.Mismatches.Add(mismatch);
                        log.Line($"  Test {i+1}: MISMATCH!");
                    }
                    else
                    {
                        testsPassed++;
                        log.Line($"  Test {i+1}: OK (all {solutionOutputs.Count} solutions agree)");
                    }
                }
                else if (anyFailed)
                {
                    testsFailed++;
                    hasMismatch = true;
                    var mismatch = new MismatchDetail(i, "One or more solutions failed (TLE/RE/MLE)", new(solutionOutputs));
                    report.Mismatches.Add(mismatch);
                    log.Line($"  Test {i+1}: FAILED (some solutions errored)");
                }

                // Also check against reference if provided
                // Only check reference if solutions didn't already mismatch (to avoid double-counting)
                if (referenceArgv != null && !anyFailed && !hasMismatch)
                {
                    var refRun = ProcessRunner.Run(referenceArgv, inputPath, refOutPath, errPath,
                        referenceCwd!, limits, ct);
                    if (refRun.Status == RunStatus.Ok)
                    {
                        string refOutput = FileManager.ReadText(refOutPath);
                        // Check ALL solutions against reference, not just the first one
                        bool anySolutionMismatch = solutionOutputs.Values.Any(outp => !OutputsEqual(outp, refOutput, ignoreWhitespace));
                        if (anySolutionMismatch)
                        {
                            testsFailed++;
                            var mismatch = new MismatchDetail(i, "Solution output differs from reference",
                                new(solutionOutputs) { ["reference"] = refOutput });
                            report.Mismatches.Add(mismatch);
                            log.Line($"  Test {i+1}: WA vs reference!");
                        }
                    }
                }
            }

            stopwatch.Stop();
            report.TotalTime = stopwatch.Elapsed;
            report.TestsRun = testsPassed + testsFailed; // Actual tests executed
            report.TestsPassed = testsPassed;
            report.TestsFailed = testsFailed;
            report.Results = results;
            report.Ok = testsFailed == 0 && !report.Cancelled;

            log.Line(report.ToText());
            return report;
        }
        catch (Exception ex)
        {
            report.Error = "Lỗi multi-solution verification: " + ex.Message;
            stopwatch.Stop();
            report.TotalTime = stopwatch.Elapsed;
            return report;
        }
        finally
        {
            // Cleanup - only delete this run's temp directory
            try
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
            catch { }
        }
    }

    private static bool OutputsEqual(string a, string b, bool ignoreWhitespace)
    {
        if (ignoreWhitespace)
        {
            a = NormalizeWhitespace(a);
            b = NormalizeWhitespace(b);
        }
        else
        {
            a = a.Replace("\r\n", "\n").Replace('\r', '\n');
            b = b.Replace("\r\n", "\n").Replace('\r', '\n');
        }
        return string.Equals(a, b, StringComparison.Ordinal);
    }

    private static string NormalizeWhitespace(string text)
    {
        var sb = new StringBuilder(text.Length);
        bool pendingSpace = false;
        foreach (char c in text.Replace("\r\n", "\n").Replace('\r', '\n'))
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }
            if (pendingSpace) sb.Append(' ');
            sb.Append(c);
            pendingSpace = false;
        }
        return sb.ToString();
    }
}
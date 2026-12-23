// TestDeduplicator.cs - Loai bo test case trung lap/dong du.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace OjGen.Core;

public sealed class DeduplicationResult
{
    public int OriginalCount { get; set; }
    public int UniqueCount { get; set; }
    public int DuplicateCount { get; set; }
    public int RedundantCount { get; set; }
    public long OriginalSizeBytes { get; set; }
    public long UniqueSizeBytes { get; set; }
    public TimeSpan Elapsed { get; set; }
    public List<DuplicateGroup> DuplicateGroups { get; set; } = new();
    public List<RedundantGroup> RedundantGroups { get; set; } = new();
    public string? Error { get; set; }

    public double ReductionRatio => OriginalCount > 0 ? (double)UniqueCount / OriginalCount : 0;
    public double SizeReductionRatio => OriginalSizeBytes > 0 ? (double)UniqueSizeBytes / OriginalSizeBytes : 0;

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== TEST CASE DEDUPLICATION REPORT ===");
        sb.AppendLine($"Original test cases: {OriginalCount}");
        sb.AppendLine($"Unique test cases:   {UniqueCount}");
        sb.AppendLine($"Exact duplicates:    {DuplicateCount}");
        sb.AppendLine($"Semantic redundant:  {RedundantCount}");
        sb.AppendLine($"Reduction ratio:     {ReductionRatio:P1}");
        sb.AppendLine();
        sb.AppendLine($"Original size:  {Util.FmtBytes((ulong)OriginalSizeBytes)}");
        sb.AppendLine($"Unique size:    {Util.FmtBytes((ulong)UniqueSizeBytes)}");
        sb.AppendLine($"Size reduction: {SizeReductionRatio:P1}");
        sb.AppendLine($"Elapsed:        {Elapsed.TotalSeconds:F2}s");
        sb.AppendLine();

        if (DuplicateGroups.Count > 0)
        {
            sb.AppendLine("EXACT DUPLICATE GROUPS:");
            foreach (var g in DuplicateGroups.Take(20))
            {
                sb.AppendLine($"  Hash {g.Hash[..8]}: {g.Count} files ({Util.FmtBytes((ulong)g.TotalSize)})");
                foreach (var f in g.Files.Take(5))
                    sb.AppendLine($"    - {f}");
                if (g.Files.Count > 5) sb.AppendLine($"    ... and {g.Files.Count - 5} more");
            }
            if (DuplicateGroups.Count > 20) sb.AppendLine($"  ... and {DuplicateGroups.Count - 20} more groups");
            sb.AppendLine();
        }

        if (RedundantGroups.Count > 0)
        {
            sb.AppendLine("SEMANTIC REDUNDANT GROUPS (same output pattern):");
            foreach (var g in RedundantGroups.Take(20))
            {
                sb.AppendLine($"  Pattern: {g.OutputPattern} -- {g.Count} files");
                foreach (var f in g.Files.Take(3))
                    sb.AppendLine($"    - {f}");
                if (g.Files.Count > 3) sb.AppendLine($"    ... and {g.Files.Count - 3} more");
            }
            if (RedundantGroups.Count > 20) sb.AppendLine($"  ... and {RedundantGroups.Count - 20} more groups");
        }

        return sb.ToString();
    }
}

public sealed class DuplicateGroup
{
    public string Hash { get; set; } = "";
    public int Count { get; set; }
    public long TotalSize { get; set; }
    public List<string> Files { get; set; } = new();
    public string? Representative { get; set; }
}

public sealed class RedundantGroup
{
    public string OutputPattern { get; set; } = "";
    public int Count { get; set; }
    public List<string> Files { get; set; } = new();
}

public sealed class DeduplicationOptions
{
    public string TestDirectory { get; set; } = "";
    public string? SolutionPath { get; set; } // For semantic deduplication (run solutions)
    public Settings? Settings { get; set; }
    public IJobLog? Log { get; set; }
    public bool CheckSemantic { get; set; } = true; // Compare outputs
    public bool DryRun { get; set; } = false; // Only report, don't delete
    public bool KeepSmallest { get; set; } = true; // Keep smallest file in duplicate group
    public CancellationToken CancellationToken { get; set; } = default;
}

public static class TestDeduplicator
{
    public static DeduplicationResult Run(DeduplicationOptions options)
    {
        var sw = Stopwatch.StartNew();
        var result = new DeduplicationResult();

        try
        {
            if (!Directory.Exists(options.TestDirectory))
            {
                result.Error = $"Thu muc khong ton tai: {options.TestDirectory}";
                return result;
            }

            var inpFiles = FileManager.ListFilesWithExt(options.TestDirectory, ".inp")
                .OrderBy(f => f, new NaturalStringComparer())
                .ToList();

            result.OriginalCount = inpFiles.Count;
            if (result.OriginalCount == 0)
            {
                result.Error = "Khong tim thay file .inp trong thu muc.";
                return result;
            }

            options.Log?.Line($"Dangquet {result.OriginalCount} test case...");

            // Step 1: Exact deduplication by content hash
            var hashGroups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var file in inpFiles)
            {
                string hash = ComputeFileHash(file);
                if (!hashGroups.TryGetValue(hash, out var list))
                {
                    list = new List<string>();
                    hashGroups[hash] = list;
                }
                list.Add(file);
            }

            var uniqueFiles = new List<string>();
            var duplicateGroups = new List<DuplicateGroup>();

            foreach (var kvp in hashGroups)
            {
                var files = kvp.Value;
                if (files.Count == 1)
                {
                    uniqueFiles.Add(files[0]);
                }
                else
                {
                    result.DuplicateCount += files.Count - 1;
                    var group = new DuplicateGroup
                    {
                        Hash = kvp.Key,
                        Count = files.Count,
                        TotalSize = files.Sum(f => new FileInfo(f).Length),
                        Files = files
                    };
                    // Keep one representative
                    string keep = options.KeepSmallest
                        ? files.OrderBy(f => new FileInfo(f).Length).First()
                        : files.First();
                    group.Representative = keep;
                    uniqueFiles.Add(keep);
                    duplicateGroups.Add(group);
                }
            }

            result.DuplicateGroups = duplicateGroups;
            result.OriginalSizeBytes = inpFiles.Sum(f => new FileInfo(f).Length);
            result.UniqueSizeBytes = uniqueFiles.Sum(f => new FileInfo(f).Length);

            options.Log?.Line($"  Exact duplicates: {result.DuplicateCount} removed, {uniqueFiles.Count} unique remaining");

            // Step 2: Semantic deduplication (compare outputs if solution provided)
            if (options.CheckSemantic && options.SolutionPath != null && uniqueFiles.Count > 1)
            {
                var semanticResult = RunSemanticDeduplication(uniqueFiles, options);
                result.RedundantCount = semanticResult.RedundantCount;
                result.RedundantGroups = semanticResult.RedundantGroups;
                result.UniqueCount = uniqueFiles.Count - result.RedundantCount;
                result.UniqueSizeBytes = semanticResult.RemainingSize;
            }
            else
            {
                result.UniqueCount = uniqueFiles.Count;
            }

            // Step 3: Apply deletions (if not dry run)
            if (!options.DryRun && (result.DuplicateCount > 0 || result.RedundantCount > 0))
            {
                ApplyDeduplication(result, options.TestDirectory);
            }

            sw.Stop();
            result.Elapsed = sw.Elapsed;
            options.Log?.Line($"Deduplication hoan tat: {result.OriginalCount} -> {result.UniqueCount} ({result.ReductionRatio:P1})");
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            result.Elapsed = sw.Elapsed;
            result.Error = "Loi deduplication: " + ex.Message;
            return result;
        }
    }

    private static (int RedundantCount, List<RedundantGroup> RedundantGroups, long RemainingSize)
        RunSemanticDeduplication(List<string> uniqueFiles, DeduplicationOptions options)
    {
        var redundantGroups = new List<RedundantGroup>();
        var redundantCount = 0;
        var outputPatterns = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var tempDir = Path.Combine(Path.GetTempPath(), "OjGen-Dedup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // Prepare solution
            var solPath = options.SolutionPath!;
            if (!File.Exists(solPath))
            {
                options.Log?.Line($"  Canh bao: Khong tim thay solution {solPath}, bo qua semantic deduplication");
                return (0, new(), uniqueFiles.Sum(f => new FileInfo(f).Length));
            }

            var st = options.Settings ?? Settings.Load(null, out _);
            var prepared = SolutionRunner.Prepare(solPath, st, tempDir, false, options.Log ?? new NullLog(), options.CancellationToken);
            if (!prepared.Ok)
            {
                options.Log?.Line($"  Canh bao: Khong bien dich duoc solution: {prepared.Error}");
                return (0, new(), uniqueFiles.Sum(f => new FileInfo(f).Length));
            }

            var limits = new RunLimits
            {
                TimeoutMs = st.TimeoutMs,
                MaxOutputBytes = (ulong)st.MaxOutputMB << 20,
                MemoryBytes = (ulong)st.MemoryMB << 20
            };

            // Run solution on each unique test to get output pattern
            foreach (var inpFile in uniqueFiles)
            {
                options.CancellationToken.ThrowIfCancellationRequested();

                string outFile = Path.Combine(tempDir, "out.txt");
                string errFile = Path.Combine(tempDir, "err.txt");

                var run = ProcessRunner.Run(prepared.Argv, inpFile, outFile, errFile,
                    prepared.WorkingDirectory ?? tempDir, limits, options.CancellationToken);

                string pattern;
                if (run.Status == RunStatus.Ok)
                {
                    string output = FileManager.ReadText(outFile);
                    pattern = NormalizeOutput(output);
                }
                else
                {
                    pattern = $"ERROR:{run.Status}";
                }

                if (!outputPatterns.TryGetValue(pattern, out var list))
                {
                    list = new List<string>();
                    outputPatterns[pattern] = list;
                }
                list.Add(inpFile);
            }

            // Find redundant groups (same output pattern)
            long remainingSize = 0;
            foreach (var kvp in outputPatterns)
            {
                options.CancellationToken.ThrowIfCancellationRequested();
                var files = kvp.Value;
                if (files.Count == 1)
                {
                    remainingSize += new FileInfo(files[0]).Length;
                }
                else
                {
                    // Keep first file, mark others as redundant
                    redundantCount += files.Count - 1;
                    var group = new RedundantGroup
                    {
                        OutputPattern = kvp.Key.Length > 100 ? kvp.Key[..100] + "..." : kvp.Key,
                        Count = files.Count,
                        Files = files
                    };
                    redundantGroups.Add(group);
                    remainingSize += new FileInfo(files[0]).Length;
                }
            }

            return (redundantCount, redundantGroups, remainingSize);
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    private static void ApplyDeduplication(DeduplicationResult result, string testDir)
    {
        // Collect all files to delete
        var toDelete = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var group in result.DuplicateGroups)
        {
            foreach (var file in group.Files)
            {
                if (file != group.Representative)
                    toDelete.Add(file);
            }
        }

        foreach (var group in result.RedundantGroups)
        {
            // Keep first file in each redundant group
            for (int i = 1; i < group.Files.Count; i++)
                toDelete.Add(group.Files[i]);
        }

        // Delete .inp and corresponding .out files
        foreach (var inpFile in toDelete)
        {
            try
            {
                File.Delete(inpFile);
                string outFile = Path.ChangeExtension(inpFile, ".out");
                if (File.Exists(outFile)) File.Delete(outFile);
            }
            catch
            {
                // Log but continue
            }
        }
    }

    private static string ComputeFileHash(string filePath)
    {
        using var sha256 = SHA256.Create();
        using var stream = File.OpenRead(filePath);
        byte[] hash = sha256.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string NormalizeOutput(string output)
    {
        // Normalize whitespace for comparison
        if (string.IsNullOrEmpty(output)) return "";
        var sb = new StringBuilder(output.Length);
        bool pendingSpace = false;
        foreach (char c in output.Replace("\r\n", "\n").Replace('\r', '\n'))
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

    private sealed class NullLog : IJobLog
    {
        public void Write(string text) { }
        public void Progress(string phase, int done, int total) { }
    }

    private sealed class NaturalStringComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;

            int i = 0, j = 0;
            while (i < x.Length && j < y.Length)
            {
                char cx = x[i], cy = y[j];
                if (char.IsDigit(cx) && char.IsDigit(cy))
                {
                    int ni = i, nj = j;
                    while (ni < x.Length && char.IsDigit(x[ni])) ni++;
                    while (nj < y.Length && char.IsDigit(y[nj])) nj++;
                    // Compare as strings by length first, then lexicographically to avoid overflow
                    int lenX = ni - i, lenY = nj - j;
                    if (lenX != lenY) return lenX < lenY ? -1 : 1;
                    int cmp = string.Compare(x, i, y, j, lenX, StringComparison.Ordinal);
                    if (cmp != 0) return cmp;
                    i = ni; j = nj;
                }
                else
                {
                    int cmp = cx.CompareTo(cy);
                    if (cmp != 0) return cmp;
                    i++; j++;
                }
            }
            return x.Length.CompareTo(y.Length);
        }
    }
}
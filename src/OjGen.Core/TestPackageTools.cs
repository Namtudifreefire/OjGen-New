using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OjGen.Core;

public sealed class TestImportResult
{
    public int Inputs { get; init; }
    public int Outputs { get; init; }
    public List<string> Warnings { get; init; } = new();
    public ProblemMetadata? Metadata { get; init; }
}

public sealed class PackageDiffResult
{
    public int Identical { get; init; }
    public List<string> Added { get; init; } = new();
    public List<string> Removed { get; init; } = new();
    public List<string> Changed { get; init; } = new();
    public bool Same => Added.Count == 0 && Removed.Count == 0 && Changed.Count == 0;
}

public sealed record TestExportResult(string ArchivePath, string Format, int TestCount);

/// <summary>
/// Problem metadata that can be preserved during import/export (time limit, memory limit, validator, checker, scoring).
/// </summary>
public sealed class ProblemMetadata
{
    public int? TimeLimitMs { get; init; }
    public int? MemoryLimitMb { get; init; }
    public string? ValidatorId { get; init; }
    public string? CheckerId { get; init; }
    public string? CheckerArgs { get; init; }
    public string? ScorerId { get; init; }
    public Dictionary<string, object?> Extra { get; init; } = new();

    public static ProblemMetadata? TryParseFromDirectory(string directory)
    {
        // Try to find metadata files
        string[] candidates = {
            Path.Combine(directory, "problem.yaml"),
            Path.Combine(directory, "problem.yml"),
            Path.Combine(directory, "metadata.json"),
            Path.Combine(directory, "ojgen-metadata.json"),
            Path.Combine(directory, "..", "problem.yaml"),
            Path.Combine(directory, "..", "problem.yml"),
        };

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                try
                {
                    return ParseFromFile(candidate);
                }
                catch { }
            }
        }
        return null;
    }

    public static ProblemMetadata? ParseFromFile(string filePath)
    {
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        string content = File.ReadAllText(filePath);

        if (ext == ".json")
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            int? timeLimitMs = null;
            int? memoryLimitMb = null;
            string? validatorId = null;
            string? checkerId = null;
            string? checkerArgs = null;
            string? scorerId = null;
            var extra = new Dictionary<string, object?>();

            if (root.TryGetProperty("time_limit_ms", out var tl) && tl.ValueKind == JsonValueKind.Number) timeLimitMs = tl.GetInt32();
            else if (root.TryGetProperty("timeLimitMs", out tl) && tl.ValueKind == JsonValueKind.Number) timeLimitMs = tl.GetInt32();
            else if (root.TryGetProperty("time_limit", out tl) && tl.ValueKind == JsonValueKind.Number) timeLimitMs = tl.GetInt32() * 1000;

            if (root.TryGetProperty("memory_limit_mb", out var ml) && ml.ValueKind == JsonValueKind.Number) memoryLimitMb = ml.GetInt32();
            else if (root.TryGetProperty("memoryLimitMb", out ml) && ml.ValueKind == JsonValueKind.Number) memoryLimitMb = ml.GetInt32();
            else if (root.TryGetProperty("memory_limit", out ml) && ml.ValueKind == JsonValueKind.Number) memoryLimitMb = ml.GetInt32();

            if (root.TryGetProperty("validator", out var v) && v.ValueKind == JsonValueKind.String) validatorId = v.GetString();
            if (root.TryGetProperty("checker", out var c) && c.ValueKind == JsonValueKind.String) checkerId = c.GetString();
            if (root.TryGetProperty("checker_args", out var ca) && ca.ValueKind == JsonValueKind.String) checkerArgs = ca.GetString();
            if (root.TryGetProperty("scorer", out var s) && s.ValueKind == JsonValueKind.String) scorerId = s.GetString();

            // Copy all extra fields
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name is not ("time_limit_ms" or "timeLimitMs" or "time_limit" or "memory_limit_mb" or "memoryLimitMb" or "memory_limit" or "validator" or "checker" or "checker_args" or "scorer" or "validatorId" or "checkerId" or "checkerArgs" or "scorerId"))
                {
                    // Properly deserialize based on JSON value kind
                    // We must convert JsonElement to serializable types since JsonDocument gets disposed
                    extra[prop.Name] = ConvertJsonElement(prop.Value);
                }
            }

            return new ProblemMetadata
            {
                TimeLimitMs = timeLimitMs,
                MemoryLimitMb = memoryLimitMb,
                ValidatorId = validatorId,
                CheckerId = checkerId,
                CheckerArgs = checkerArgs,
                ScorerId = scorerId,
                Extra = extra
            };
        }
        else if (ext is ".yaml" or ".yml")
        {
            // Simple YAML parsing for common fields
            int? timeLimitMs = null;
            int? memoryLimitMb = null;
            string? validatorId = null;
            string? checkerId = null;
            string? checkerArgs = null;
            string? scorerId = null;
            var extra = new Dictionary<string, object?>();

            foreach (var line in content.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("time_limit_ms:") && long.TryParse(trimmed[14..].Trim(), out var tl)) timeLimitMs = (int)tl;
                else if (trimmed.StartsWith("time_limit:") && long.TryParse(trimmed[11..].Trim(), out tl)) timeLimitMs = (int)tl; // Kattis uses milliseconds
                else if (trimmed.StartsWith("memory_limit_mb:") && long.TryParse(trimmed[16..].Trim(), out var ml)) memoryLimitMb = (int)ml;
                else if (trimmed.StartsWith("memory_limit:") && long.TryParse(trimmed[13..].Trim(), out ml)) memoryLimitMb = (int)ml;
                else if (trimmed.StartsWith("validator:") && trimmed.Length > 10) validatorId = trimmed[10..].Trim().Trim('"', '\'');
                else if (trimmed.StartsWith("checker:") && trimmed.Length > 8) checkerId = trimmed[8..].Trim().Trim('"', '\'');
                else if (trimmed.StartsWith("checker_args:") && trimmed.Length > 13) checkerArgs = trimmed[13..].Trim().Trim('"', '\'');
                else if (trimmed.StartsWith("scorer:") && trimmed.Length > 7) scorerId = trimmed[7..].Trim().Trim('"', '\'');
            }

            return new ProblemMetadata
            {
                TimeLimitMs = timeLimitMs,
                MemoryLimitMb = memoryLimitMb,
                ValidatorId = validatorId,
                CheckerId = checkerId,
                CheckerArgs = checkerArgs,
                ScorerId = scorerId,
                Extra = extra
            };
        }
        return null;
    }

    public void WriteToDirectory(string directory)
    {
        string jsonPath = Path.Combine(directory, "ojgen-metadata.json");
        var json = new JsonObject
        {
            ["time_limit_ms"] = TimeLimitMs,
            ["memory_limit_mb"] = MemoryLimitMb,
            ["validator"] = ValidatorId ?? "",
            ["checker"] = CheckerId ?? "",
            ["checker_args"] = CheckerArgs ?? "",
            ["scorer"] = ScorerId ?? ""
        };
        var handledKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "time_limit_ms", "memory_limit_mb", "validator", "checker", "checker_args", "scorer",
            "validatorid", "checkerid", "checkerargs", "scorerid"
        };
        foreach (var kv in Extra)
        {
            if (!handledKeys.Contains(kv.Key))
            {
                // Properly serialize the value
                if (kv.Value is string s)
                    json[kv.Key] = s;
                else if (kv.Value is int i)
                    json[kv.Key] = i;
                else if (kv.Value is long l)
                    json[kv.Key] = l;
                else if (kv.Value is double d)
                    json[kv.Key] = d;
                else if (kv.Value is bool b)
                    json[kv.Key] = b;
                else if (kv.Value is JsonElement je)
                {
                    // Convert JsonElement to proper JSON value
                    switch (je.ValueKind)
                    {
                        case JsonValueKind.String: json[kv.Key] = je.GetString() ?? ""; break;
                        case JsonValueKind.Number:
                            if (je.TryGetInt32(out int intVal)) json[kv.Key] = intVal;
                            else if (je.TryGetInt64(out long longVal)) json[kv.Key] = longVal;
                            else if (je.TryGetDouble(out double dblVal)) json[kv.Key] = dblVal;
                            else json[kv.Key] = je.ToString();
                            break;
                        case JsonValueKind.True: json[kv.Key] = true; break;
                        case JsonValueKind.False: json[kv.Key] = false; break;
                        case JsonValueKind.Null: json[kv.Key] = null; break;
                        case JsonValueKind.Object:
                            var obj = new JsonObject();
                            foreach (var prop in je.EnumerateObject())
                            {
                                // Recursively convert nested properties
                                ConvertJsonElementToJsonNode(obj, prop.Name, prop.Value);
                            }
                            json[kv.Key] = obj;
                            break;
                        case JsonValueKind.Array:
                            var arr = new JsonArray();
                            foreach (var item in je.EnumerateArray())
                            {
                                ConvertJsonElementToJsonNode(arr, item);
                            }
                            json[kv.Key] = arr;
                            break;
                        default:
                            json[kv.Key] = je.ToString();
                            break;
                    }
                }
                else if (kv.Value is Dictionary<string, object?> dict)
                {
                    // Handle nested Dictionary<string, object?>
                    var nestedObj = new JsonObject();
                    foreach (var prop in dict)
                    {
                        if (prop.Value is string s2) nestedObj[prop.Key] = s2;
                        else if (prop.Value is int i2) nestedObj[prop.Key] = i2;
                        else if (prop.Value is long l2) nestedObj[prop.Key] = l2;
                        else if (prop.Value is double d2) nestedObj[prop.Key] = d2;
                        else if (prop.Value is bool b2) nestedObj[prop.Key] = b2;
                        else if (prop.Value is Dictionary<string, object?> dict2)
                        {
                            // Recursively handle nested dictionary
                            var nestedNestedObj = new JsonObject();
                            foreach (var prop2 in dict2)
                            {
                                if (prop2.Value is string s3) nestedNestedObj[prop2.Key] = s3;
                                else if (prop2.Value is int i3) nestedNestedObj[prop2.Key] = i3;
                                else if (prop2.Value is long l3) nestedNestedObj[prop2.Key] = l3;
                                else if (prop2.Value is double d3) nestedNestedObj[prop2.Key] = d3;
                                else if (prop2.Value is bool b3) nestedNestedObj[prop2.Key] = b3;
                                else nestedNestedObj[prop2.Key] = prop2.Value?.ToString() ?? "";
                            }
                            nestedObj[prop.Key] = nestedNestedObj;
                        }
                        else if (prop.Value == null)
                            nestedObj[prop.Key] = null;
                        else
                            nestedObj[prop.Key] = prop.Value.ToString() ?? "";
                    }
                    json[kv.Key] = nestedObj;
                }
                else if (kv.Value is List<object?> list)
                {
                    // Handle List<object?>
                    var arr = new JsonArray();
                    foreach (var item in list)
                    {
                        if (item is string s2) arr.Add(s2);
                        else if (item is int i2) arr.Add(i2);
                        else if (item is long l2) arr.Add(l2);
                        else if (item is double d2) arr.Add(d2);
                        else if (item is bool b2) arr.Add(b2);
                        else if (item == null) arr.Add(null);
                        else arr.Add(item.ToString() ?? "");
                    }
                    json[kv.Key] = arr;
                }
                else if (kv.Value == null)
                    json[kv.Key] = null;
                else
                    json[kv.Key] = kv.Value.ToString() ?? "";
            }
        }

        AtomicFile.WriteAllText(jsonPath, JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }), new System.Text.UTF8Encoding(false));
    }

    private static void ConvertJsonElementToJsonNode(JsonObject obj, string key, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String: obj[key] = value.GetString() ?? ""; break;
            case JsonValueKind.Number:
                if (value.TryGetInt32(out int intVal)) obj[key] = intVal;
                else if (value.TryGetInt64(out long longVal)) obj[key] = longVal;
                else if (value.TryGetDouble(out double dblVal)) obj[key] = dblVal;
                else obj[key] = value.ToString();
                break;
            case JsonValueKind.True: obj[key] = true; break;
            case JsonValueKind.False: obj[key] = false; break;
            case JsonValueKind.Null: obj[key] = null; break;
            case JsonValueKind.Object:
                var nestedObj = new JsonObject();
                foreach (var prop in value.EnumerateObject())
                    ConvertJsonElementToJsonNode(nestedObj, prop.Name, prop.Value);
                obj[key] = nestedObj;
                break;
            case JsonValueKind.Array:
                var arr = new JsonArray();
                foreach (var item in value.EnumerateArray())
                    ConvertJsonElementToJsonNode(arr, item);
                obj[key] = arr;
                break;
            default:
                obj[key] = value.ToString();
                break;
        }
    }

    private static void ConvertJsonElementToJsonNode(JsonArray arr, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String: arr.Add(value.GetString() ?? ""); break;
            case JsonValueKind.Number:
                if (value.TryGetInt32(out int intVal)) arr.Add(intVal);
                else if (value.TryGetInt64(out long longVal)) arr.Add(longVal);
                else if (value.TryGetDouble(out double dblVal)) arr.Add(dblVal);
                else arr.Add(value.ToString());
                break;
            case JsonValueKind.True: arr.Add(true); break;
            case JsonValueKind.False: arr.Add(false); break;
            case JsonValueKind.Null: arr.Add(null); break;
            case JsonValueKind.Object:
                var nestedObj = new JsonObject();
                foreach (var prop in value.EnumerateObject())
                    ConvertJsonElementToJsonNode(nestedObj, prop.Name, prop.Value);
                arr.Add(nestedObj);
                break;
            case JsonValueKind.Array:
                var nestedArr = new JsonArray();
                foreach (var item in value.EnumerateArray())
                    ConvertJsonElementToJsonNode(nestedArr, item);
                arr.Add(nestedArr);
                break;
            default:
                arr.Add(value.ToString());
                break;
        }
    }

    private static object? ConvertJsonElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String: return element.GetString() ?? "";
            case JsonValueKind.Number:
                if (element.TryGetInt32(out int intVal)) return intVal;
                if (element.TryGetInt64(out long longVal)) return longVal;
                if (element.TryGetDouble(out double dblVal)) return dblVal;
                return element.ToString();
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            case JsonValueKind.Null: return null;
            case JsonValueKind.Object:
                var obj = new Dictionary<string, object?>();
                foreach (var prop in element.EnumerateObject())
                    obj[prop.Name] = ConvertJsonElement(prop.Value);
                return obj;
            case JsonValueKind.Array:
                var arr = new List<object?>();
                foreach (var item in element.EnumerateArray())
                    arr.Add(ConvertJsonElement(item));
                return arr;
            default:
                return element.ToString();
        }
    }
}

/// <summary>Detected OJ test format.</summary>
public sealed class DetectedFormat
{
    public string FormatId { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Description { get; init; } = "";
    public bool IsZip { get; init; }
    public Dictionary<string, string> StructureHints { get; init; } = new();
}

/// <summary>Import and content-address comparison helpers for test folders and OJ archives.</summary>
public static class TestPackageTools
{
    private const int MaxTests = 10000;
    private const int MaxScannedEntries = 50000;
    private const long MaxTotalBytes = 2L * 1024 * 1024 * 1024;
    private static readonly HashSet<string> InputExtensions = new(StringComparer.OrdinalIgnoreCase) { ".inp", ".in" };
    private static readonly HashSet<string> OutputExtensions = new(StringComparer.OrdinalIgnoreCase) { ".out", ".ans" };

    // Supported export formats
    public static IReadOnlyList<string> SupportedExportFormats => new[]
    {
        "ojgen", "polygon", "testlib", "domjudge", "dmoj", "kattis", "codeforces", "atcoder"
    };

    public static IReadOnlyList<string> SupportedImportFormats => new[]
    {
        "auto", "ojgen", "polygon", "testlib", "domjudge", "dmoj", "kattis", "codeforces", "atcoder", "legacy"
    };

    private static string Stem(string path) => Path.GetFileNameWithoutExtension(path);

    private static string TestIdentity(string relativePath)
    {
        string[] parts = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) throw new InvalidDataException("Đường dẫn test rỗng trong package.");
        string stem = Path.GetFileNameWithoutExtension(parts[^1]);

        // Handle AtCoder format: in/xxx.in and out/xxx.out should map to same test identity
        if (parts.Length >= 2 && (string.Equals(parts[0], "in", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(parts[0], "out", StringComparison.OrdinalIgnoreCase)))
        {
            // Strip the "in/" or "out/" prefix and use just the stem
            return string.Join("/", parts.Skip(1).Take(parts.Length - 2).Append(stem));
        }

        int dataIndex = Array.FindIndex(parts, part => string.Equals(part, "data", StringComparison.OrdinalIgnoreCase));
        if (dataIndex >= 0 && dataIndex + 1 < parts.Length &&
            (string.Equals(parts[dataIndex + 1], "sample", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(parts[dataIndex + 1], "secret", StringComparison.OrdinalIgnoreCase)))
        {
            string groupPath = string.Join("/", parts.Skip(dataIndex + 2).Take(parts.Length - dataIndex - 3).Append(stem));
            return parts[dataIndex + 1].ToLowerInvariant() + "/" + groupPath;
        }
        int categoryIndex = Array.FindIndex(parts, part => string.Equals(part, "sample", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(part, "secret", StringComparison.OrdinalIgnoreCase));
        if (categoryIndex >= 0)
        {
            string groupPath = string.Join("/", parts.Skip(categoryIndex + 1).Take(parts.Length - categoryIndex - 2).Append(stem));
            return parts[categoryIndex].ToLowerInvariant() + "/" + groupPath;
        }
        return parts.Length == 1 ? stem : string.Join("/", parts[..^1].Append(stem));
    }

    private static string CanonicalTestKey(string relativePath, bool input) => TestIdentity(relativePath) + (input ? ".inp" : ".out");
    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    public static Dictionary<string, string> ListTests(string path)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(path) && string.Equals(Path.GetExtension(path), ".zip", StringComparison.OrdinalIgnoreCase))
        {
            using var archive = ZipFile.OpenRead(path);
            if (archive.Entries.Count > MaxScannedEntries)
                throw new InvalidDataException($"Gói test có quá {MaxScannedEntries} mục; dừng quét để tránh dùng quá nhiều tài nguyên.");
            int testFiles = 0;
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.EndsWith('/')) continue;
                string ext = Path.GetExtension(entry.FullName);
                if (!InputExtensions.Contains(ext) && !OutputExtensions.Contains(ext)) continue;
                if (++testFiles > MaxTests * 2)
                    throw new InvalidDataException($"Gói test vượt giới hạn {MaxTests} bộ input/output.");
                string key = CanonicalTestKey(entry.FullName, InputExtensions.Contains(ext));
                if (!result.TryAdd(key, "zip:" + path + "|" + entry.FullName))
                    throw new InvalidDataException("Có tên test trùng nhau trong gói: " + key);
            }
        }
        else if (Directory.Exists(path))
        {
            var pending = new Stack<string>();
            pending.Push(path);
            int scannedEntries = 0, testFiles = 0;
            while (pending.Count > 0)
            {
                string directory = pending.Pop();
                foreach (string entryPath in Directory.EnumerateFileSystemEntries(directory))
                {
                    if (++scannedEntries > MaxScannedEntries)
                        throw new InvalidDataException($"Thư mục có quá {MaxScannedEntries} mục; dừng quét để tránh dùng quá nhiều tài nguyên.");
                    FileAttributes attributes = File.GetAttributes(entryPath);
                    if ((attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        pending.Push(entryPath);
                        continue;
                    }
                    string ext = Path.GetExtension(entryPath);
                    if (!InputExtensions.Contains(ext) && !OutputExtensions.Contains(ext)) continue;
                    if (++testFiles > MaxTests * 2)
                        throw new InvalidDataException($"Thư mục vượt giới hạn {MaxTests} bộ input/output.");
                    string key = CanonicalTestKey(Path.GetRelativePath(path, entryPath), InputExtensions.Contains(ext));
                    if (!result.TryAdd(key, entryPath)) throw new InvalidDataException("Có tên test trùng nhau sau khi rút gọn thư mục: " + key);
                }
            }
        }
        else throw new FileNotFoundException("Không tìm thấy thư mục hoặc ZIP test.", path);
        return result;
    }

    /// <summary>Detect the format of a test package (directory or ZIP).</summary>
    public static DetectedFormat DetectFormat(string path)
    {
        string full = Path.GetFullPath(path);
        bool isZip = File.Exists(full) && full.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);

        if (isZip)
        {
            using var archive = ZipFile.OpenRead(full);
            return DetectFormatFromArchive(archive);
        }
        else if (Directory.Exists(full))
        {
            return DetectFormatFromDirectory(full);
        }
        throw new FileNotFoundException("Không tìm thấy thư mục hoặc ZIP test.", path);
    }

    private static DetectedFormat DetectFormatFromArchive(ZipArchive archive)
    {
        var entryNames = new HashSet<string>(archive.Entries.Select(e => e.FullName.Replace('\\', '/').ToLowerInvariant()), StringComparer.OrdinalIgnoreCase);

        // Check for DMOJ format (more specific - requires init.yml)
        if (entryNames.Contains("init.yml") &&
            entryNames.Any(e => e.StartsWith("testdata/") && e.EndsWith(".in")))
        {
            return new DetectedFormat
            {
                FormatId = "dmoj",
                DisplayName = "DMOJ Test Data",
                Description = "DMOJ with testdata/*.in, testdata/*.out and init.yml",
                IsZip = true,
                StructureHints = new() { { "testdata", "testdata/*.in, *.out" }, { "manifest", "init.yml" } }
            };
        }

        // Check for Kattis format (Kattis problem package) - requires problem.yaml specifically
        if (entryNames.Contains("problem.yaml") || entryNames.Contains("problem.yml") ||
            entryNames.Contains("problem.yaml") || entryNames.Contains("problem.yml"))
        {
            if (entryNames.Any(e => e.Contains("testdata/") && (e.EndsWith(".in") || e.EndsWith(".ans"))))
            {
                return new DetectedFormat
                {
                    FormatId = "kattis",
                    DisplayName = "Kattis Problem Package",
                    Description = "Kattis/ICPC style with testdata/*.in, testdata/*.ans and problem.yaml",
                    IsZip = true,
                    StructureHints = new() { { "testdata", "testdata/*.in, *.ans" }, { "metadata", "problem.yaml" } }
                };
            }
        }

        // Check for Codeforces format (Polygon package)
        if (entryNames.Any(e => e.Contains("tests/") && (e.EndsWith(".in") || e.EndsWith(".ans"))) &&
            (entryNames.Any(e => e.Contains("polygon")) || entryNames.Any(e => e.EndsWith(".polygon")) || entryNames.Any(e => e.Contains("check.cpp"))))
        {
            return new DetectedFormat
            {
                FormatId = "codeforces",
                DisplayName = "Codeforces / Polygon Package",
                Description = "Polygon format with tests/*.in, tests/*.ans, check.cpp, and problem.xml",
                IsZip = true,
                StructureHints = new() { { "tests", "tests/*.in, *.ans" }, { "checker", "check.cpp" }, { "metadata", "problem.xml" } }
            };
        }

        // Check for AtCoder format
        if (entryNames.Any(e => e.Contains("in/") || e.Contains("out/")) &&
            entryNames.Any(e => e.EndsWith(".in") || e.EndsWith(".out")))
        {
            return new DetectedFormat
            {
                FormatId = "atcoder",
                DisplayName = "AtCoder Test Package",
                Description = "AtCoder style with in/ and out/ directories",
                IsZip = true,
                StructureHints = new() { { "in", "in/*.in" }, { "out", "out/*.out" } }
            };
        }

        // Check for DOMjudge format
        if (entryNames.Any(e => e.Contains("data/sample/") && e.EndsWith(".in")) &&
            entryNames.Any(e => e.Contains("data/secret/") && e.EndsWith(".in")))
        {
            return new DetectedFormat
            {
                FormatId = "domjudge",
                DisplayName = "DOMjudge Test Data",
                Description = "DOMjudge with data/sample/*.in and data/secret/*.ans",
                IsZip = true,
                StructureHints = new() { { "sample", "data/sample/*.in" }, { "secret", "data/secret/*.ans" } }
            };
        }

        // Check for Polygon/Testlib format
        if (entryNames.Any(e => e.Contains("tests/") && (e.EndsWith(".in") || e.EndsWith(".ans"))))
        {
            return new DetectedFormat
            {
                FormatId = "polygon",
                DisplayName = "Polygon / Testlib Format",
                Description = "Standard testlib format with tests/*.in and tests/*.ans",
                IsZip = true,
                StructureHints = new() { { "tests", "tests/*.in, *.ans" } }
            };
        }

        // Check for OjGen format
        if (entryNames.Any(e => e.Contains("tests/") && e.EndsWith(".inp")) &&
            entryNames.Any(e => e.Contains("tests/") && e.EndsWith(".out")))
        {
            return new DetectedFormat
            {
                FormatId = "ojgen",
                DisplayName = "OjGen Native Format",
                Description = "OjGen native test archive with tests/*.inp and tests/*.out",
                IsZip = true,
                StructureHints = new() { { "tests", "tests/*.inp, *.out" }, { "manifest", "SHA256SUMS.txt" } }
            };
        }

        // Legacy format (just .in/.out files at root or in data/)
        return new DetectedFormat
        {
            FormatId = "legacy",
            DisplayName = "Legacy / Generic Format",
            Description = "Generic .in/.out or .inp/.out files without specific structure",
            IsZip = true,
            StructureHints = new() { { "note", "Will attempt to import any .in/.ans/.inp/.out files" } }
        };
    }

    private static DetectedFormat DetectFormatFromDirectory(string directory)
    {
        var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(directory, f).Replace('\\', '/').ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Kattis
        if (files.Any(f => (f.EndsWith(".yaml") || f.EndsWith(".yml")) && f.Contains("problem")) &&
            files.Any(f => f.StartsWith("testdata/") && (f.EndsWith(".in") || f.EndsWith(".ans"))))
        {
            return new DetectedFormat
            {
                FormatId = "kattis",
                DisplayName = "Kattis Problem Package",
                Description = "Kattis/ICPC style with testdata/*.in, testdata/*.ans and problem.yaml",
                IsZip = false,
                StructureHints = new() { { "testdata", "testdata/*.in, *.ans" }, { "metadata", "problem.yaml" } }
            };
        }

        // Codeforces / Polygon
        if (files.Any(f => f.StartsWith("tests/") && (f.EndsWith(".in") || f.EndsWith(".ans"))) &&
            (files.Any(f => f.Contains("polygon")) || files.Any(f => f.EndsWith(".polygon")) || files.Any(f => f.Contains("check.cpp"))))
        {
            return new DetectedFormat
            {
                FormatId = "codeforces",
                DisplayName = "Codeforces / Polygon Package",
                Description = "Polygon format with tests/*.in, tests/*.ans, check.cpp, and problem.xml",
                IsZip = false,
                StructureHints = new() { { "tests", "tests/*.in, *.ans" }, { "checker", "check.cpp" }, { "metadata", "problem.xml" } }
            };
        }

        // AtCoder
        if (files.Any(f => f.StartsWith("in/") && f.EndsWith(".in")) &&
            files.Any(f => f.StartsWith("out/") && f.EndsWith(".out")))
        {
            return new DetectedFormat
            {
                FormatId = "atcoder",
                DisplayName = "AtCoder Test Package",
                Description = "AtCoder style with in/ and out/ directories",
                IsZip = false,
                StructureHints = new() { { "in", "in/*.in" }, { "out", "out/*.out" } }
            };
        }

        // DOMjudge
        if (files.Any(f => f.StartsWith("data/sample/") && f.EndsWith(".in")) &&
            files.Any(f => f.StartsWith("data/secret/") && f.EndsWith(".ans")))
        {
            return new DetectedFormat
            {
                FormatId = "domjudge",
                DisplayName = "DOMjudge Test Data",
                Description = "DOMjudge with data/sample/*.in and data/secret/*.ans",
                IsZip = false,
                StructureHints = new() { { "sample", "data/sample/*.in" }, { "secret", "data/secret/*.ans" } }
            };
        }

        // DMOJ
        if (files.Contains("init.yml") &&
            files.Any(f => f.StartsWith("testdata/") && f.EndsWith(".in")))
        {
            return new DetectedFormat
            {
                FormatId = "dmoj",
                DisplayName = "DMOJ Test Data",
                Description = "DMOJ with testdata/*.in, testdata/*.out and init.yml",
                IsZip = false,
                StructureHints = new() { { "testdata", "testdata/*.in, *.out" }, { "manifest", "init.yml" } }
            };
        }

        // Polygon/Testlib
        if (files.Any(f => f.StartsWith("tests/") && (f.EndsWith(".in") || f.EndsWith(".ans"))))
        {
            return new DetectedFormat
            {
                FormatId = "polygon",
                DisplayName = "Polygon / Testlib Format",
                Description = "Standard testlib format with tests/*.in and tests/*.ans",
                IsZip = false,
                StructureHints = new() { { "tests", "tests/*.in, *.ans" } }
            };
        }

        // OjGen native
        if (files.Any(f => f.StartsWith("tests/") && f.EndsWith(".inp")) &&
            files.Any(f => f.StartsWith("tests/") && f.EndsWith(".out")))
        {
            return new DetectedFormat
            {
                FormatId = "ojgen",
                DisplayName = "OjGen Native Format",
                Description = "OjGen native test archive with tests/*.inp and tests/*.out",
                IsZip = false,
                StructureHints = new() { { "tests", "tests/*.inp, *.out" }, { "manifest", "SHA256SUMS.txt" } }
            };
        }

        return new DetectedFormat
        {
            FormatId = "legacy",
            DisplayName = "Legacy / Generic Format",
            Description = "Generic .in/.out or .inp/.out files without specific structure",
            IsZip = false,
            StructureHints = new() { { "note", "Will attempt to import any .in/.ans/.inp/.out files" } }
        };
    }

    public static TestImportResult Import(string source, string destination, string prefix = "test", string format = "auto")
    {
        if (string.IsNullOrWhiteSpace(prefix) || prefix.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '_' or '-')))
            throw new InvalidDataException("Prefix chỉ được chứa chữ ASCII, số, '_' và '-'.");

        string fullSource = Path.GetFullPath(source);

        // Auto-detect format if needed
        string detectedFormat = format;
        if (format == "auto")
        {
            var detected = DetectFormat(fullSource);
            detectedFormat = detected.FormatId;
        }

        // Try to extract metadata from source
        ProblemMetadata? metadata = null;
        try
        {
            if (File.Exists(fullSource) && fullSource.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var archive = ZipFile.OpenRead(fullSource);
                var tempDir = Path.Combine(Path.GetTempPath(), "ojgen-meta-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                try
                {
                    archive.ExtractToDirectory(tempDir);
                    metadata = ProblemMetadata.TryParseFromDirectory(tempDir);
                }
                finally { try { Directory.Delete(tempDir, true); } catch { } }
            }
            else if (Directory.Exists(fullSource))
            {
                metadata = ProblemMetadata.TryParseFromDirectory(fullSource);
            }
        }
        catch { }

        var items = ListTests(fullSource);
        var inputs = items.Where(p => p.Key.EndsWith(".inp", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Key, FileManager.NaturalComparer).ToList();
        if (inputs.Count == 0) throw new InvalidDataException("Nguồn không có input .inp hoặc .in.");
        if (inputs.Count > MaxTests) throw new InvalidDataException($"Nguồn có quá {MaxTests} input.");

        long totalBytes = 0;
        using var sourceZip = File.Exists(fullSource) && fullSource.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ZipFile.OpenRead(fullSource) : null;
        foreach (var pair in items)
        {
            if (pair.Value.StartsWith("zip:", StringComparison.Ordinal))
            {
                string[] parts = pair.Value[4..].Split('|', 2);
                var entry = sourceZip?.GetEntry(parts[1]) ?? throw new InvalidDataException("Không đọc được mục ZIP: " + parts[1]);
                totalBytes = checked(totalBytes + entry.Length);
            }
            else totalBytes = checked(totalBytes + new FileInfo(pair.Value).Length);
            if (totalBytes > MaxTotalBytes) throw new InvalidDataException("Tổng dữ liệu test vượt giới hạn import 2 GiB.");
        }

        string dest = Path.GetFullPath(destination);
        if (File.Exists(dest)) throw new IOException("Đường dẫn đích đang là một file.");
        if (Directory.Exists(dest) && Directory.EnumerateFileSystemEntries(dest).Any())
            throw new IOException("Thư mục đích phải mới hoặc đang rỗng; không ghi đè test hiện có.");

        string parent = Path.GetDirectoryName(dest)!;
        Directory.CreateDirectory(parent);
        string staging = Path.Combine(parent, $".{Path.GetFileName(dest)}.ojgen-import-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        int width = FileManager.TestNumberWidth(inputs.Count), outCount = 0;
        var warnings = new List<string>();

        try
        {
            for (int inputIndex = 0; inputIndex < inputs.Count; inputIndex++)
            {
                var input = inputs[inputIndex];
                int index = inputIndex + 1;
                string name = FileManager.TestName(prefix, index, width);
                CopyItem(input.Value, Path.Combine(staging, name + ".inp"), sourceZip);
                string outKey = input.Key[..^4] + ".out";
                if (items.TryGetValue(outKey, out string? output))
                {
                    CopyItem(output, Path.Combine(staging, name + ".out"), sourceZip);
                    outCount++;
                }
                else warnings.Add($"Test nguồn '{Stem(input.Key)}' chưa có output .out/.ans.");
            }
            if (!FileManager.WriteTestChecksumManifest(staging, out _, out string? checksumError))
                throw new IOException(checksumError ?? "Không tạo được manifest SHA-256.");

            // Write metadata if found
            if (metadata != null)
                metadata.WriteToDirectory(staging);

            string? emptyDestinationBackup = null;
            if (Directory.Exists(dest))
            {
                emptyDestinationBackup = dest + ".ojgen-empty-" + Guid.NewGuid().ToString("N");
                Directory.Move(dest, emptyDestinationBackup);
            }
            try { Directory.Move(staging, dest); }
            catch
            {
                if (emptyDestinationBackup != null && !Directory.Exists(dest))
                    Directory.Move(emptyDestinationBackup, dest);
                throw;
            }
            if (emptyDestinationBackup != null)
            {
                try { Directory.Delete(emptyDestinationBackup); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
        catch
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
        return new TestImportResult { Inputs = inputs.Count, Outputs = outCount, Warnings = warnings, Metadata = metadata };
    }

    private static void CopyItem(string source, string target, ZipArchive? openArchive)
    {
        if (!source.StartsWith("zip:", StringComparison.Ordinal)) { File.Copy(source, target); return; }
        string[] parts = source[4..].Split('|', 2);
        ZipArchive archive = openArchive ?? ZipFile.OpenRead(parts[0]);
        bool ownsArchive = openArchive == null;
        try
        {
            var entry = archive.GetEntry(parts[1]) ?? throw new InvalidDataException("Không đọc được mục ZIP: " + parts[1]);
            using var input = entry.Open();
            using var output = File.Create(target);
            input.CopyTo(output);
        }
        finally { if (ownsArchive) archive.Dispose(); }
    }

    public static PackageDiffResult Compare(string left, string right)
    {
        var a = ListTests(Path.GetFullPath(left));
        var b = ListTests(Path.GetFullPath(right));
        var added = new List<string>();
        var removed = new List<string>();
        var changed = new List<string>();
        int identical = 0;
        using var zipA = File.Exists(left) && left.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ZipFile.OpenRead(left) : null;
        using var zipB = File.Exists(right) && right.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ZipFile.OpenRead(right) : null;
        foreach (string key in a.Keys.Union(b.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(k => k, StringComparer.OrdinalIgnoreCase))
        {
            if (!a.TryGetValue(key, out string? first)) { added.Add(key); continue; }
            if (!b.TryGetValue(key, out string? second)) { removed.Add(key); continue; }
            string h1 = HashItem(first, zipA), h2 = HashItem(second, zipB);
            if (string.Equals(h1, h2, StringComparison.OrdinalIgnoreCase)) identical++;
            else changed.Add(key);
        }
        return new PackageDiffResult { Identical = identical, Added = added, Removed = removed, Changed = changed };
    }

    /// <summary>
    /// Exports test data using common OJ directory/extension conventions. This is an interchange archive,
    /// not a full native problem package: statements, validators, scoring and judge-specific settings are omitted.
    /// </summary>
    public static TestExportResult ExportTestData(string sourceDirectory, string destinationZip, string format, bool includeMetadata = false)
    {
        string source = Path.GetFullPath(sourceDirectory);
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException("Không tìm thấy thư mục test nguồn.");
        string destination = Path.GetFullPath(destinationZip);
        if (!destination.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("File xuất phải có phần mở rộng .zip.");
        if (File.Exists(destination) || Directory.Exists(destination)) throw new IOException("File ZIP đích đã tồn tại.");

        string normalized = format.Trim().ToLowerInvariant();
        if (!SupportedExportFormats.Contains(normalized))
            throw new InvalidDataException($"Định dạng phải là: {string.Join(", ", SupportedExportFormats)}.");

        var items = ListTests(source);
        var inputs = items.Where(pair => pair.Key.EndsWith(".inp", StringComparison.OrdinalIgnoreCase))
            .OrderBy(pair => pair.Key, FileManager.NaturalComparer).ToList();
        if (inputs.Count == 0) throw new InvalidDataException("Không tìm thấy input test trong thư mục nguồn.");
        foreach (var input in inputs)
            if (!items.ContainsKey(input.Key[..^4] + ".out")) throw new InvalidDataException("Thiếu output cho test " + input.Key[..^4] + ".");

        // Read metadata if requested
        ProblemMetadata? metadata = null;
        if (includeMetadata)
            metadata = ProblemMetadata.TryParseFromDirectory(source);

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Path.GetFileName(destination)}.ojgen-export-{Guid.NewGuid():N}.tmp");
        try
        {
            WriteExportArchive(temporary, normalized, inputs, items, metadata);
            File.Move(temporary, destination, overwrite: false);
        }
        catch
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
        return new TestExportResult(destination, normalized, inputs.Count);
    }

    private static void WriteExportArchive(string path, string format,
        IReadOnlyList<KeyValuePair<string, string>> inputs, Dictionary<string, string> items, ProblemMetadata? metadata)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using var yaml = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        if (format == "dmoj") yaml.WriteLine("test_cases:");
        int width = Math.Max(3, inputs.Count.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
        for (int i = 0; i < inputs.Count; i++)
        {
            var input = inputs[i];
            string stem = (i + 1).ToString("D" + width, System.Globalization.CultureInfo.InvariantCulture);
            bool sample = input.Key.StartsWith("sample/", StringComparison.OrdinalIgnoreCase);
            string inputName, outputName;
            switch (format)
            {
                case "ojgen": inputName = "tests/test" + stem + ".inp"; outputName = "tests/test" + stem + ".out"; break;
                case "domjudge": string group = sample ? "sample" : "secret"; inputName = $"data/{group}/test{stem}.in"; outputName = $"data/{group}/test{stem}.ans"; break;
                case "dmoj": inputName = "testdata/test" + stem + ".in"; outputName = "testdata/test" + stem + ".out"; yaml.WriteLine($"- {{in: {inputName}, points: 1}}"); break;
                case "kattis": inputName = $"testdata/{stem}.in"; outputName = $"testdata/{stem}.ans"; break;
                case "codeforces": inputName = $"tests/test{stem}.in"; outputName = $"tests/test{stem}.ans"; break;
                case "atcoder": inputName = $"in/{stem}.in"; outputName = $"out/{stem}.out"; break;
                default: inputName = "tests/test" + stem + ".in"; outputName = "tests/test" + stem + ".ans"; break;
            }
            AddArchiveFile(archive, input.Value, inputName);
            AddArchiveFile(archive, items[input.Key[..^4] + ".out"], outputName);
        }

        // Add format-specific metadata files
        if (format == "dmoj")
        {
            var entry = archive.CreateEntry("init.yml", CompressionLevel.Optimal);
            using var writer = new StreamWriter(entry.Open(), new System.Text.UTF8Encoding(false));
            writer.Write(yaml.ToString());
        }
        else if (format == "kattis" && metadata != null)
        {
            // Generate minimal problem.yaml for Kattis
            var problemYaml = new StringBuilder();
            problemYaml.AppendLine("name: \"Problem\"");
            problemYaml.AppendLine($"time_limit: {metadata.TimeLimitMs ?? 2000}"); // in ms
            problemYaml.AppendLine($"memory_limit: {metadata.MemoryLimitMb ?? 256}"); // in MB
            if (!string.IsNullOrEmpty(metadata.ValidatorId)) problemYaml.AppendLine($"validator: {metadata.ValidatorId}");
            if (!string.IsNullOrEmpty(metadata.CheckerId)) problemYaml.AppendLine($"checker: {metadata.CheckerId}");
            var yamlEntry = archive.CreateEntry("problem.yaml", CompressionLevel.Optimal);
            using (var writer = new StreamWriter(yamlEntry.Open(), new System.Text.UTF8Encoding(false)))
                writer.Write(problemYaml.ToString());
        }
        else if (format == "codeforces" && metadata != null)
        {
            // Generate minimal problem.xml for Polygon/Codeforces
            var problemXml = new StringBuilder();
            problemXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            problemXml.AppendLine("<problem>");
            problemXml.AppendLine($"  <time_limit>{(metadata.TimeLimitMs ?? 2000) / 1000.0:F1}</time_limit>");
            problemXml.AppendLine($"  <memory_limit>{metadata.MemoryLimitMb ?? 256}</memory_limit>");
            if (!string.IsNullOrEmpty(metadata.CheckerId)) problemXml.AppendLine($"  <checker>{metadata.CheckerId}</checker>");
            problemXml.AppendLine("</problem>");
            var xmlEntry = archive.CreateEntry("problem.xml", CompressionLevel.Optimal);
            using (var writer = new StreamWriter(xmlEntry.Open(), new System.Text.UTF8Encoding(false)))
                writer.Write(problemXml.ToString());
        }

        string note = format switch
        {
            "domjudge" => "Test-data-only interchange. Files use data/secret/*.in and *.ans. Add statement, problem.yaml, validator and accepted solution in the target judge's required format.",
            "dmoj" => "Test-data-only interchange. init.yml references input files and outputs use matching .out names. Add statement and judge-specific metadata before importing.",
            "kattis" => "Test-data-only interchange. problem.yaml contains time/memory limits. Add statement, validator, checker and accepted solution for full Kattis package.",
            "codeforces" => "Test-data-only interchange. problem.xml contains time/memory limits. Add statement, validator, checker and accepted solution for full Polygon/Codeforces package.",
            "atcoder" => "Test-data-only interchange. Files use in/*.in and out/*.out. Add statement and judge-specific metadata before importing to AtCoder.",
            "polygon" or "testlib" => "Test-data-only interchange using tests/*.in and tests/*.ans. This is not a native Polygon export; review test names and configure generators, validators, checker and statements in Polygon.",
            _ => "OjGen test data archive (.inp/.out).",
        };
        var noteEntry = archive.CreateEntry("OJGEN-INTEROP.txt", CompressionLevel.Optimal);
        using (var writer = new StreamWriter(noteEntry.Open(), new System.Text.UTF8Encoding(false))) writer.WriteLine(note);

        // Also include ojgen-metadata.json if metadata exists
        if (metadata != null)
        {
            var jsonEntry = archive.CreateEntry("ojgen-metadata.json", CompressionLevel.Optimal);
            var json = new JsonObject
            {
                ["time_limit_ms"] = metadata.TimeLimitMs,
                ["memory_limit_mb"] = metadata.MemoryLimitMb,
                ["validator"] = metadata.ValidatorId ?? "",
                ["checker"] = metadata.CheckerId ?? "",
                ["checker_args"] = metadata.CheckerArgs ?? "",
                ["scorer"] = metadata.ScorerId ?? ""
            };
            var handledKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "time_limit_ms", "memory_limit_mb", "validator", "checker", "checker_args", "scorer",
                "validatorid", "checkerid", "checkerargs", "scorerid"
            };
            foreach (var kv in metadata.Extra)
            {
                if (!handledKeys.Contains(kv.Key))
                {
                    // Properly serialize the value
                    if (kv.Value is string s)
                        json[kv.Key] = s;
                    else if (kv.Value is int i)
                        json[kv.Key] = i;
                    else if (kv.Value is long l)
                        json[kv.Key] = l;
                    else if (kv.Value is double d)
                        json[kv.Key] = d;
                    else if (kv.Value is bool b)
                        json[kv.Key] = b;
                    else if (kv.Value is JsonElement je)
                    {
                        // Convert JsonElement to proper JSON value
                        ConvertJsonElementToJsonNode(json, kv.Key, je);
                    }
                    else if (kv.Value is Dictionary<string, object?> dict)
                    {
                        // Handle nested Dictionary<string, object?>
                        var nestedObj = new JsonObject();
                        foreach (var prop in dict)
                        {
                            if (prop.Value is string s2) nestedObj[prop.Key] = s2;
                            else if (prop.Value is int i2) nestedObj[prop.Key] = i2;
                            else if (prop.Value is long l2) nestedObj[prop.Key] = l2;
                            else if (prop.Value is double d2) nestedObj[prop.Key] = d2;
                            else if (prop.Value is bool b2) nestedObj[prop.Key] = b2;
                            else if (prop.Value is Dictionary<string, object?> dict2)
                            {
                                // Recursively handle nested dictionary
                                var nestedNestedObj = new JsonObject();
                                foreach (var prop2 in dict2)
                                {
                                    if (prop2.Value is string s3) nestedNestedObj[prop2.Key] = s3;
                                    else if (prop2.Value is int i3) nestedNestedObj[prop2.Key] = i3;
                                    else if (prop2.Value is long l3) nestedNestedObj[prop2.Key] = l3;
                                    else if (prop2.Value is double d3) nestedNestedObj[prop2.Key] = d3;
                                    else if (prop2.Value is bool b3) nestedNestedObj[prop2.Key] = b3;
                                    else nestedNestedObj[prop2.Key] = prop2.Value?.ToString() ?? "";
                                }
                                nestedObj[prop.Key] = nestedNestedObj;
                            }
                            else if (prop.Value is List<object?> list)
                            {
                                var arr = new JsonArray();
                                foreach (var item in list)
                                {
                                    if (item is string s3) arr.Add(s3);
                                    else if (item is int i3) arr.Add(i3);
                                    else if (item is long l3) arr.Add(l3);
                                    else if (item is double d3) arr.Add(d3);
                                    else if (item is bool b3) arr.Add(b3);
                                    else if (item == null) arr.Add(null);
                                    else arr.Add(item.ToString() ?? "");
                                }
                                nestedObj[prop.Key] = arr;
                            }
                            else if (prop.Value == null)
                                nestedObj[prop.Key] = null;
                            else
                                nestedObj[prop.Key] = prop.Value.ToString() ?? "";
                        }
                        json[kv.Key] = nestedObj;
                    }
                    else if (kv.Value is List<object?> list)
                    {
                        // Handle List<object?>
                        var arr = new JsonArray();
                        foreach (var item in list)
                        {
                            if (item is string s2) arr.Add(s2);
                            else if (item is int i2) arr.Add(i2);
                            else if (item is long l2) arr.Add(l2);
                            else if (item is double d2) arr.Add(d2);
                            else if (item is bool b2) arr.Add(b2);
                            else if (item == null) arr.Add(null);
                            else arr.Add(item.ToString() ?? "");
                        }
                        json[kv.Key] = arr;
                    }
                    else if (kv.Value == null)
                        json[kv.Key] = null;
                    else
                        json[kv.Key] = kv.Value.ToString() ?? "";
                }
            }
            using var writer = new StreamWriter(jsonEntry.Open(), new System.Text.UTF8Encoding(false));
            writer.Write(JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static void AddArchiveFile(ZipArchive archive, string source, string entryName)
    {
        string targetName = entryName.Replace('\\', '/');
        var entry = archive.CreateEntry(targetName, CompressionLevel.Optimal);
        using var input = File.OpenRead(source);
        using var output = entry.Open();
        input.CopyTo(output);
    }

    private static string HashItem(string path, ZipArchive? archive)
    {
        if (!path.StartsWith("zip:", StringComparison.Ordinal)) return HashFile(path);
        string[] parts = path[4..].Split('|', 2);
        using var stream = archive?.GetEntry(parts[1])?.Open() ?? throw new InvalidDataException("Thiếu mục ZIP: " + parts[1]);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    /// <summary>
    /// Convert test package from one format to another (e.g., Polygon to Kattis).
    /// </summary>
    public static TestExportResult ConvertFormat(string source, string destinationZip, string targetFormat, string? sourceFormat = null, bool includeMetadata = true)
    {
        string fullSource = Path.GetFullPath(source);

        // Auto-detect source format if not specified
        string detectedFormat = sourceFormat?.ToLowerInvariant() ?? "auto";
        if (detectedFormat == "auto")
        {
            var detected = DetectFormat(fullSource);
            detectedFormat = detected.FormatId;
        }

        // Import to temporary OjGen format directory
        string tempDir = Path.Combine(Path.GetTempPath(), "ojgen-convert-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var importResult = Import(fullSource, tempDir, "test", detectedFormat);

            // Export to target format
            var result = ExportTestData(tempDir, destinationZip, targetFormat, includeMetadata);
            return result;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    /// <summary>
    /// Get detailed information about a test package.
    /// </summary>
    public static string GetPackageInfo(string path)
    {
        var sb = new StringBuilder();
        var detected = DetectFormat(path);
        sb.AppendLine($"Detected Format: {detected.DisplayName} ({detected.FormatId})");
        sb.AppendLine($"Description: {detected.Description}");
        sb.AppendLine($"Is ZIP: {detected.IsZip}");

        foreach (var hint in detected.StructureHints)
            sb.AppendLine($"  {hint.Key}: {hint.Value}");

        // List test files
        var items = ListTests(Path.GetFullPath(path));
        var inputs = items.Where(p => p.Key.EndsWith(".inp", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Key, FileManager.NaturalComparer).ToList();
        var outputs = items.Where(p => p.Key.EndsWith(".out", StringComparison.OrdinalIgnoreCase)).Count();

        sb.AppendLine();
        sb.AppendLine($"Input files: {inputs.Count}");
        sb.AppendLine($"Output files: {outputs}");

        if (inputs.Count > 0)
        {
            long totalSize = inputs.Sum(i => new FileInfo(i.Value.StartsWith("zip:") ? i.Value[4..].Split('|')[0] : i.Value).Length);
            sb.AppendLine($"Total size: {Util.FmtBytes((ulong)totalSize)}");

            if (inputs.Count <= 20)
            {
                foreach (var inp in inputs)
                    sb.AppendLine($"  {inp.Key}");
            }
            else
            {
                foreach (var inp in inputs.Take(10))
                    sb.AppendLine($"  {inp.Key}");
                sb.AppendLine($"  ... and {inputs.Count - 10} more");
                foreach (var inp in inputs.Skip(inputs.Count - 10))
                    sb.AppendLine($"  {inp.Key}");
            }
        }

        return sb.ToString();
    }

    private static void ConvertJsonElementToJsonNode(JsonObject obj, string key, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String: obj[key] = value.GetString() ?? ""; break;
            case JsonValueKind.Number:
                if (value.TryGetInt32(out int intVal)) obj[key] = intVal;
                else if (value.TryGetInt64(out long longVal)) obj[key] = longVal;
                else if (value.TryGetDouble(out double dblVal)) obj[key] = dblVal;
                else obj[key] = value.ToString();
                break;
            case JsonValueKind.True: obj[key] = true; break;
            case JsonValueKind.False: obj[key] = false; break;
            case JsonValueKind.Null: obj[key] = null; break;
            case JsonValueKind.Object:
                var nestedObj = new JsonObject();
                foreach (var prop in value.EnumerateObject())
                    ConvertJsonElementToJsonNode(nestedObj, prop.Name, prop.Value);
                obj[key] = nestedObj;
                break;
            case JsonValueKind.Array:
                var arr = new JsonArray();
                foreach (var item in value.EnumerateArray())
                    ConvertJsonElementToJsonNode(arr, item);
                obj[key] = arr;
                break;
            default:
                obj[key] = value.ToString();
                break;
        }
    }

    private static void ConvertJsonElementToJsonNode(JsonArray arr, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String: arr.Add(value.GetString() ?? ""); break;
            case JsonValueKind.Number:
                if (value.TryGetInt32(out int intVal)) arr.Add(intVal);
                else if (value.TryGetInt64(out long longVal)) arr.Add(longVal);
                else if (value.TryGetDouble(out double dblVal)) arr.Add(dblVal);
                else arr.Add(value.ToString());
                break;
            case JsonValueKind.True: arr.Add(true); break;
            case JsonValueKind.False: arr.Add(false); break;
            case JsonValueKind.Null: arr.Add(null); break;
            case JsonValueKind.Object:
                var nestedObj = new JsonObject();
                foreach (var prop in value.EnumerateObject())
                    ConvertJsonElementToJsonNode(nestedObj, prop.Name, prop.Value);
                arr.Add(nestedObj);
                break;
            case JsonValueKind.Array:
                var nestedArr = new JsonArray();
                foreach (var item in value.EnumerateArray())
                    ConvertJsonElementToJsonNode(nestedArr, item);
                arr.Add(nestedArr);
                break;
            default:
                arr.Add(value.ToString());
                break;
        }
    }
}
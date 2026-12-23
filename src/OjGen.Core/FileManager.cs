// FileManager.cs - Thao tác file/thư mục an toàn (UTF-8, không ghi đè ngoài ý muốn).
using System.Text;
using System.Security.Cryptography;

namespace OjGen.Core;

public static class FileManager
{
    public const string InfoFile = "ojgen_info.txt";
    public const string ChecksumFile = "SHA256SUMS.txt";
    private static readonly string[] GeneratedSidecarNames =
    {
        InfoFile, ChecksumFile, "TEST_INVENTORY.csv", ".ojgen_checkpoint.json", ".ojgen_output_checkpoint.json",
        "ojgen_provenance.json", "AUDIT_REPORT.txt", "PACKAGE.txt", "PACKAGE_SHA256SUMS.txt",
        "problem.ojdraft.json",
    };

    /// <summary>Ghi nhị phân (giữ nguyên \n, không đổi thành \r\n trên Windows).</summary>
    public static bool WriteFile(string path, string data, out string? err) =>
        WriteFile(path, Util.Utf8.GetBytes(data), out err);

    public static bool WriteFile(string path, byte[] data, out string? err)
    {
        err = null;
        try
        {
            AtomicFile.WriteAllBytes(path, data);
            return true;
        }
        catch (DirectoryNotFoundException) { err = "Không tạo được file: " + path; }
        catch (IOException ex) { err = $"Lỗi khi ghi file (ổ đĩa đầy?): {path} ({ex.Message})"; }
        catch (UnauthorizedAccessException) { err = "Không có quyền ghi file: " + path; }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or System.Security.SecurityException)
        { err = $"Không ghi được file {path}: {ex.Message}"; }
        return false;
    }

    public static bool WriteFile(string path, string data) => WriteFile(path, data, out _);

    public static bool ReadFile(string path, out byte[] data, out string? err)
    {
        err = null;
        data = Array.Empty<byte>();
        try
        {
            data = File.ReadAllBytes(path);
            return true;
        }
        catch (Exception) { err = "Không mở được file để đọc: " + path; }
        return false;
    }

    public static string ReadText(string path)
    {
        return TryReadText(path, out string text, out _) ? text : "";
    }

    public static bool TryReadText(string path, out string text, out string? err)
    {
        text = ""; err = null;
        try { text = Util.Utf8.GetString(File.ReadAllBytes(path)); return true; }
        catch (Exception ex) { err = "Không đọc được file " + path + ": " + ex.Message; return false; }
    }

    // ------------------------------------------------------------ tên test

    public static int TestNumberWidth(int testCount) => Math.Max(2, Util.LL(testCount).Length);

    public static string TestName(string prefix, int index, int width) =>
        prefix + Util.LL(index).PadLeft(width, '0');

    // ------------------------------------------------------------ liệt kê

    /// <summary>So sánh tự nhiên: tách phần số để test2 &lt; test10.</summary>
    internal static bool NaturalLess(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
            {
                int i2 = i, j2 = j;
                while (i2 < a.Length && char.IsAsciiDigit(a[i2])) i2++;
                while (j2 < b.Length && char.IsAsciiDigit(b[j2])) j2++;
                string na = a[i..i2].TrimStart('0'), nb = b[j..j2].TrimStart('0');
                if (na.Length != nb.Length) return na.Length < nb.Length;
                int cmp = string.CompareOrdinal(na, nb);
                if (cmp != 0) return cmp < 0;
                i = i2; j = j2;
            }
            else
            {
                if (a[i] != b[j]) return a[i] < b[j];
                i++; j++;
            }
        }
        return a.Length - i < b.Length - j;
    }

    public static IComparer<string> NaturalComparer { get; } = Comparer<string>.Create((a, b) =>
    {
        int natural = NaturalLess(a, b) ? -1 : NaturalLess(b, a) ? 1 : 0;
        return natural != 0 ? natural : StringComparer.Ordinal.Compare(a, b);
    });

    /// <summary>Liệt kê file theo đuôi (vd ".inp", không phân biệt hoa thường), không đệ quy, sắp xếp tự nhiên.</summary>
    public static List<string> ListFilesWithExt(string dir, string ext)
    {
        var res = new List<string>();
        if (!Directory.Exists(dir)) return res;
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir))
                if (string.Equals(Path.GetExtension(f), ext, StringComparison.OrdinalIgnoreCase)) res.Add(f);
        }
        catch (DirectoryNotFoundException)
        {
            // Directory was deleted between Exists check and EnumerateFiles
            // Return empty list but log for debugging (in real app, might want to re-throw or use logger)
            return res;
        }
        catch (IOException)
        {
            // Other IO errors (permission, network drive, etc.) - return what we have
            return res;
        }
        catch (UnauthorizedAccessException)
        {
            // No permission to read directory - return empty
            return res;
        }
        res.Sort((x, y) =>
        {
            string nx = Path.GetFileName(x), ny = Path.GetFileName(y);
            if (NaturalLess(nx, ny)) return -1;
            if (NaturalLess(ny, nx)) return 1;
            return 0;
        });
        return res;
    }

    public static int CountTestFiles(string dir) =>
        ListFilesWithExt(dir, ".inp").Count + ListFilesWithExt(dir, ".out").Count;

    /// <summary>True when a directory contains metadata created by OjGen for a test set.</summary>
    public static bool HasGeneratedSidecars(string dir) =>
        GeneratedSidecarNames.Any(name => File.Exists(Path.Combine(dir, name)));

    /// <summary>Ghi SHA-256 cho toàn bộ file .inp/.out trong thư mục.</summary>
    public static bool WriteTestChecksumManifest(string dir, out int fileCount, out string? err)
    {
        fileCount = 0;
        err = null;
        try
        {
            var files = ListFilesWithExt(dir, ".inp");
            files.AddRange(ListFilesWithExt(dir, ".out"));
            files.Sort((a, b) => NaturalLess(Path.GetFileName(a), Path.GetFileName(b)) ? -1 :
                                  NaturalLess(Path.GetFileName(b), Path.GetFileName(a)) ? 1 : 0);
            var lines = new StringBuilder();
            foreach (string file in files)
            {
                using var stream = File.OpenRead(file);
                string hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                lines.Append(hash).Append("  ").Append(Path.GetFileName(file)).Append('\n');
            }
            AtomicFile.WriteAllText(Path.Combine(dir, ChecksumFile), lines.ToString(), new UTF8Encoding(false));
            fileCount = files.Count;
            return true;
        }
        catch (Exception ex)
        {
            err = "Không ghi được manifest SHA-256: " + ex.Message;
            return false;
        }
    }

    /// <summary>Kiểm tra manifest có đủ mọi file .inp/.out và nội dung chưa bị thay đổi.</summary>
    public static string? VerifyTestChecksumManifest(string dir, out int verifiedCount)
    {
        verifiedCount = 0;
        string manifestPath = Path.Combine(dir, ChecksumFile);
        if (!File.Exists(manifestPath)) return "Chưa có manifest SHA-256.";
        try
        {
            var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in File.ReadAllLines(manifestPath, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                int separator = raw.IndexOf("  ", StringComparison.Ordinal);
                if (separator != 64 || raw.Length <= separator + 2)
                    return "Manifest SHA-256 có dòng sai định dạng.";
                string hash = raw[..separator];
                string name = raw[(separator + 2)..];
                if (hash.Any(c => !Uri.IsHexDigit(c)) || Path.GetFileName(name) != name ||
                    !(string.Equals(Path.GetExtension(name), ".inp", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(Path.GetExtension(name), ".out", StringComparison.OrdinalIgnoreCase)))
                    return "Manifest SHA-256 có tên file hoặc mã băm không hợp lệ.";
                if (!expected.TryAdd(name, hash)) return "Manifest SHA-256 có tên file bị lặp.";
            }

            var actualFiles = ListFilesWithExt(dir, ".inp");
            actualFiles.AddRange(ListFilesWithExt(dir, ".out"));
            if (actualFiles.Count != expected.Count) return $"Manifest ghi {expected.Count} file nhưng thư mục có {actualFiles.Count} file .inp/.out.";
            foreach (string file in actualFiles)
            {
                string name = Path.GetFileName(file);
                if (!expected.TryGetValue(name, out string? expectedHash)) return $"Manifest thiếu file {name}.";
                using var stream = File.OpenRead(file);
                string actualHash = Convert.ToHexString(SHA256.HashData(stream));
                if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                    return $"SHA-256 không khớp: {name} đã thay đổi sau khi sinh.";
                verifiedCount++;
            }
            return null;
        }
        catch (Exception ex)
        {
            return "Không đọc/kiểm tra được manifest SHA-256: " + ex.Message;
        }
    }

    /// <summary>Xóa file test, audit/provenance, checksum và checkpoint của pipeline (không đệ quy). -1 nếu lỗi.</summary>
    public static long ClearTestFiles(string dir, out string? err)
    {
        err = null;
        List<string> files;
        try
        {
            files = ListFilesWithExt(dir, ".inp");
            files.AddRange(ListFilesWithExt(dir, ".out"));
        }
        catch (Exception ex)
        {
            err = $"Không thể liệt kê file test trong {dir}: {ex.Message}";
            return -1;
        }
        foreach (string name in GeneratedSidecarNames)
        {
            string path = Path.Combine(dir, name);
            if (File.Exists(path)) files.Add(path);
        }
        long removed = 0;
        foreach (var f in files)
        {
            try { File.Delete(f); }
            catch (Exception ex)
            {
                err = $"Không xóa được {f}: {ex.Message}";
                return -1;
            }
            removed++;
        }
        return removed;
    }

    /// <summary>Tìm tên thư mục chưa tồn tại (cả dạng .zip): base, base_2, base_3, ...</summary>
    public static string UniqueDir(string baseDir)
    {
        static bool Taken(string d) => Directory.Exists(d) || File.Exists(d) || File.Exists(d + ".zip");
        if (!Taken(baseDir)) return baseDir;
        for (int k = 2; ; k++)
        {
            string cand = baseDir + "_" + Util.LL(k);
            if (!Taken(cand)) return cand;
        }
    }
}

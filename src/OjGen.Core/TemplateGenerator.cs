// TemplateGenerator.cs - Tu dong sinh template loi giai cho nhieu ngon ngu.
using System.Text;

namespace OjGen.Core;

public enum SolutionLanguage
{
    Cpp,
    Python,
    Java,
    Kotlin,
    Pascal,
    Rust,
    Go,
    CSharp,
}

public sealed class TemplateOptions
{
    public SolutionLanguage Language { get; set; } = SolutionLanguage.Cpp;
    public string ProblemId { get; set; } = "";
    public string ProblemTitle { get; set; } = "";
    public string FormatDescription { get; set; } = "";
    public IReadOnlyList<ParamSpec> Params { get; set; } = Array.Empty<ParamSpec>();
    public Config? Config { get; set; }
    public bool IncludeFastIO { get; set; } = true;
    public bool IncludeComments { get; set; } = true;
    public bool IsInteractive { get; set; } = false;
    public string? CustomHeader { get; set; }
}

public static class TemplateGenerator
{
    private static readonly Dictionary<SolutionLanguage, (string Extension, string FastIoTemplate)> LanguageInfo = new()
    {
        [SolutionLanguage.Cpp] = (".cpp", "// Fast I/O\n" +
"ios::sync_with_stdio(false);\n" +
"cin.tie(nullptr);"),
        [SolutionLanguage.Python] = (".py", "# Fast I/O\n" +
"import sys\n" +
"input = sys.stdin.readline"),
        [SolutionLanguage.Java] = (".java", "// Fast I/O\n" +
"import java.io.*;\n" +
"import java.util.*;\n" +
"\n" +
"public class Main {\n" +
"    static BufferedReader br = new BufferedReader(new InputStreamReader(System.in));\n" +
"    static StringTokenizer st;\n" +
"    static String next() throws IOException {\n" +
"        while (st == null || !st.hasMoreTokens()) st = new StringTokenizer(br.readLine());\n" +
"        return st.nextToken();\n" +
"    }\n" +
"    static int nextInt() throws IOException { return Integer.parseInt(next()); }\n" +
"    static long nextLong() throws IOException { return Long.parseLong(next()); }\n" +
"    static double nextDouble() throws IOException { return Double.parseDouble(next()); }\n" +
"    static String nextLine() throws IOException { return br.readLine(); }\n"),
        [SolutionLanguage.Kotlin] = (".kt", "// Fast I/O\n" +
"import java.io.BufferedReader\n" +
"import java.io.InputStreamReader\n" +
"import java.util.StringTokenizer\n" +
"\n" +
"fun main() = with(BufferedReader(InputStreamReader(System.`in`))) {\n" +
"    val st = StringTokenizer(readLine()!!)\n" +
"    fun next() = if (st.hasMoreTokens()) st.nextToken() else { st = StringTokenizer(readLine()!!); next() }\n" +
"    fun nextInt() = next().toInt()\n" +
"    fun nextLong() = next().toLong()\n" +
"    fun nextDouble() = next().toDouble()\n" +
"    // Solution here\n"),
        [SolutionLanguage.Pascal] = (".pas", "// Fast I/O not needed in Pascal\n" +
"{$MODE DELPHI}\n" +
"{$OPTIMIZATION ON,ALL}"),
        [SolutionLanguage.Rust] = (".rs", "// Fast I/O\n" +
"use std::io::{self, BufRead, Write};\n" +
"\n" +
"fn main() {\n" +
"    let stdin = io::stdin();\n" +
"    let mut lines = stdin.lock().lines();\n" +
"    let mut next_line = || lines.next().unwrap().unwrap();\n" +
"    // Solution here\n"),
        [SolutionLanguage.Go] = (".go", "// Fast I/O\n" +
"package main\n" +
"\n" +
"import (\n" +
"    \"bufio\"\n" +
"    \"fmt\"\n" +
"    \"os\"\n" +
")\n" +
"\n" +
"func main() {\n" +
"    scanner := bufio.NewScanner(os.Stdin)\n" +
"    scanner.Split(bufio.ScanWords)\n" +
"    next := func() string { scanner.Scan(); return scanner.Text() }\n" +
"    nextInt := func() int { var x int; fmt.Sscan(next(), &x); return x }\n" +
"    // Solution here\n"),
        [SolutionLanguage.CSharp] = (".cs", "// Fast I/O\n" +
"using System;\n" +
"using System.IO;\n" +
"using System.Text;\n" +
"\n" +
"class Program {\n" +
"    static StreamReader sr = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);\n" +
"    static StreamWriter sw = new StreamWriter(Console.OpenStandardOutput(), Encoding.UTF8);\n" +
"    static string[]? tokens;\n" +
"    static int tokenIdx;\n" +
"    static string NextToken() {\n" +
"        while (tokens == null || tokenIdx >= tokens.Length) {\n" +
"            string? line = sr.ReadLine();\n" +
"            if (line == null) return \"\";\n" +
"            tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);\n" +
"            tokenIdx = 0;\n" +
"        }\n" +
"        return tokens[tokenIdx++];\n" +
"    }\n" +
"    static int NextInt() => int.Parse(NextToken());\n" +
"    static long NextLong() => long.Parse(NextToken());\n" +
"    static double NextDouble() => double.Parse(NextToken());\n" +
"\n" +
"    static void Main() {\n" +
"        // Solution here\n"),
    };

    public static string GenerateTemplate(TemplateOptions options)
    {
        var sb = new StringBuilder();
        var (ext, fastIo) = LanguageInfo[options.Language];

        if (options.IncludeComments)
        {
            GenerateHeader(sb, options, ext);
        }

        if (options.CustomHeader != null)
        {
            sb.AppendLine(options.CustomHeader);
            sb.AppendLine();
        }

        string fastIoToUse = options.IncludeFastIO ? fastIo : "";
        GenerateSolutionBody(sb, options, fastIoToUse);

        if (options.IncludeComments)
        {
            GenerateFooter(sb, options);
        }

        return sb.ToString();
    }

    private static string GetCommentPrefix(SolutionLanguage lang) => lang switch
    {
        SolutionLanguage.Python => "#",
        SolutionLanguage.Rust => "//",
        SolutionLanguage.Go => "//",
        SolutionLanguage.Kotlin => "//",
        SolutionLanguage.Java => "//",
        SolutionLanguage.CSharp => "//",
        SolutionLanguage.Cpp => "//",
        SolutionLanguage.Pascal => "//",
        _ => "//"
    };

    private static void GenerateHeader(StringBuilder sb, TemplateOptions options, string ext)
    {
        string prefix = GetCommentPrefix(options.Language);
        sb.AppendLine($"{prefix} Solution template for: {options.ProblemTitle} ({options.ProblemId})");
        sb.AppendLine($"{prefix} Generated by OjGen TemplateGenerator");
        sb.AppendLine($"{prefix} Language: {options.Language}");
        sb.AppendLine($"{prefix} File: solution{ext}");
        sb.AppendLine();

        if (!string.IsNullOrWhiteSpace(options.FormatDescription))
        {
            sb.AppendLine($"{prefix} INPUT FORMAT:");
            foreach (var line in options.FormatDescription.Split('\n'))
            {
                if (line.Trim().Length > 0)
                    sb.AppendLine($"{prefix}   {line.Trim()}");
            }
            sb.AppendLine();
        }

        if (options.Config != null && options.Params.Count > 0)
        {
            sb.AppendLine($"{prefix} CONSTRAINTS (from current config):");
            foreach (var p in options.Params)
            {
                if (p.Type == ParamType.Int)
                {
                    long v = options.Config.I(p.Key);
                    sb.AppendLine($"{prefix}   {p.Label} ({p.Key}) = {Util.LL(v)} [range: {Util.LL(p.Lo)}..{Util.LL(p.Hi)}]");
                }
                else if (p.Type == ParamType.Bool)
                {
                    bool v = options.Config.B(p.Key);
                    sb.AppendLine($"{prefix}   {p.Label} ({p.Key}) = {(v ? "true" : "false")}");
                }
                else
                {
                    string v = options.Config.T(p.Key);
                    sb.AppendLine($"{prefix}   {p.Label} ({p.Key}) = \"{v}\"");
                }
            }
            sb.AppendLine();
        }
    }

    private static void GenerateSolutionBody(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        switch (options.Language)
        {
            case SolutionLanguage.Cpp:
                GenerateCppTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.Python:
                GeneratePythonTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.Java:
                GenerateJavaTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.Kotlin:
                GenerateKotlinTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.Pascal:
                GeneratePascalTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.Rust:
                GenerateRustTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.Go:
                GenerateGoTemplate(sb, options, fastIo);
                break;
            case SolutionLanguage.CSharp:
                GenerateCSharpTemplate(sb, options, fastIo);
                break;
        }
    }

    private static void GenerateCppTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine("#include <bits/stdc++.h>");
        sb.AppendLine("using namespace std;");
        sb.AppendLine();

        if (options.IsInteractive)
        {
            sb.AppendLine("// Interactive problem - flush output after each query");
            sb.AppendLine("#define FLUSH cout << flush");
            sb.AppendLine();
        }

        if (options.IncludeComments && options.Params.Count > 0)
        {
            sb.AppendLine("// Input reading helpers");
            GenerateCppInputHelpers(sb, options);
            sb.AppendLine();
        }

        sb.AppendLine("int main() {");
        sb.AppendLine("    " + fastIo);
        sb.AppendLine();

        if (options.IncludeComments)
        {
            sb.AppendLine("    // Read input");
        }
        GenerateCppInputReading(sb, options);

        if (options.IncludeComments)
        {
            sb.AppendLine();
            sb.AppendLine("    // TODO: Implement solution logic here");
            sb.AppendLine("    // Example: compute answer based on input");
        }
        sb.AppendLine();

        if (options.IsInteractive)
        {
            sb.AppendLine("    // Interactive: communicate with judge");
            sb.AppendLine("    // while (true) {");
            sb.AppendLine("    //     // send query");
            sb.AppendLine("    //     FLUSH;");
            sb.AppendLine("    //     // read response");
            sb.AppendLine("    // }");
        }
        else
        {
            sb.AppendLine("    // Output answer");
            sb.AppendLine("    // cout << answer << '\\n';");
        }

        sb.AppendLine("    return 0;");
        sb.AppendLine("}");
    }

    private static void GenerateCppInputHelpers(StringBuilder sb, TemplateOptions options)
    {
        sb.AppendLine("struct Input {");
        foreach (var p in options.Params)
        {
            if (p.Type == ParamType.Int)
            {
                sb.AppendLine($"    // {p.Label}: {p.Key}");
            }
        }
        sb.AppendLine("};");
    }

    private static void GenerateCppInputReading(StringBuilder sb, TemplateOptions options)
    {
        sb.AppendLine("    // TODO: Adapt input reading to problem format");
        sb.AppendLine("    // Example for single_n: int n; cin >> n;");
        sb.AppendLine("    // Example for array: int n; cin >> n; vector<int> a(n); for (int& x : a) cin >> x;");
        sb.AppendLine("    // Example for graph: int n, m; cin >> n >> m; vector<vector<pair<int,int>>> adj(n);");
        sb.AppendLine("    // Example for queries: int n, q; cin >> n >> q; vector<int> a(n); for (int& x : a) cin >> x;");
    }

    private static void GeneratePythonTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();

        if (options.IncludeComments)
        {
            sb.AppendLine("# Read input");
        }
        sb.AppendLine("# TODO: Adapt input reading to problem format");
        sb.AppendLine("# Example for single_n: n = int(input())");
        sb.AppendLine("# Example for array: n = int(input()); a = list(map(int, input().split()))");
        sb.AppendLine("# Example for graph: n, m = map(int, input().split()); adj = [[] for _ in range(n)]");
        sb.AppendLine();

        if (options.IsInteractive)
        {
            sb.AppendLine("# Interactive problem");
            sb.AppendLine("# import sys");
            sb.AppendLine("# def query(x):");
            sb.AppendLine("#     print(x, flush=True)");
            sb.AppendLine("#     return int(input())");
            sb.AppendLine();
        }

        if (options.IncludeComments)
        {
            sb.AppendLine("# TODO: Implement solution logic here");
            sb.AppendLine("# ans = ...");
        }
        sb.AppendLine();
        sb.AppendLine("# Output answer");
        sb.AppendLine("# print(ans)");
    }

    private static void GenerateJavaTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();
        sb.AppendLine("    public static void main(String[] args) throws IOException {");

        if (options.IncludeComments)
        {
            sb.AppendLine("        // Read input");
        }
        sb.AppendLine("        // TODO: Adapt input reading to problem format");
        sb.AppendLine("        // Example: int n = nextInt();");
        sb.AppendLine("        // Example: int n = nextInt(), m = nextInt();");

        if (options.IsInteractive)
        {
            sb.AppendLine();
            sb.AppendLine("        // Interactive problem");
            sb.AppendLine("        // while (true) {");
            sb.AppendLine("        //     // send query");
            sb.AppendLine("        //     System.out.println(query);");
            sb.AppendLine("        //     System.out.flush();");
            sb.AppendLine("        //     // read response");
            sb.AppendLine("        // }");
        }

        sb.AppendLine();
        sb.AppendLine("        // TODO: Implement solution logic here");
        sb.AppendLine("        // int ans = ...;");
        sb.AppendLine();
        sb.AppendLine("        // Output answer");
        sb.AppendLine("        // System.out.println(ans);");
        sb.AppendLine("    }");
        sb.AppendLine("}");
    }

    private static void GenerateKotlinTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();
        sb.AppendLine("    // TODO: Implement solution logic here");
        sb.AppendLine("    // val n = nextInt()");
        sb.AppendLine("    // val a = (1..n).map { nextInt() }.toList()");

        if (options.IsInteractive)
        {
            sb.AppendLine();
            sb.AppendLine("    // Interactive problem");
            sb.AppendLine("    // while (true) {");
            sb.AppendLine("    //     // send query");
            sb.AppendLine("    //     println(query)");
            sb.AppendLine("    //     // read response");
            sb.AppendLine("    // }");
        }
    }

    private static void GeneratePascalTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();
        sb.AppendLine("var");
        sb.AppendLine("  // TODO: Declare variables");
        sb.AppendLine("  n: longint;");
        sb.AppendLine("begin");
        sb.AppendLine("  // TODO: Read input");
        sb.AppendLine("  // readln(n);");
        sb.AppendLine("  // for i := 1 to n do read(a[i]);");
        sb.AppendLine();
        sb.AppendLine("  // TODO: Implement solution logic here");
        sb.AppendLine();
        sb.AppendLine("  // TODO: Output answer");
        sb.AppendLine("  // writeln(ans);");
        sb.AppendLine("end.");
    }

    private static void GenerateRustTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();
        if (options.IncludeComments)
        {
            sb.AppendLine("    // Read input");
        }
        sb.AppendLine("    // TODO: Adapt input reading to problem format");
        sb.AppendLine("    // let n: usize = next_line().parse().unwrap();");
        sb.AppendLine("    // let a: Vec<i64> = next_line().split_whitespace().map(|x| x.parse().unwrap()).collect();");

        if (options.IsInteractive)
        {
            sb.AppendLine();
            sb.AppendLine("    // Interactive problem");
            sb.AppendLine("    // let stdout = io::stdout();");
            sb.AppendLine("    // let mut handle = stdout.lock();");
            sb.AppendLine("    // writeln!(handle, \"query\").unwrap();");
            sb.AppendLine("    // handle.flush().unwrap();");
        }

        sb.AppendLine();
        if (options.IncludeComments)
        {
            sb.AppendLine("    // TODO: Implement solution logic here");
            sb.AppendLine("    // let ans = ...;");
        }
        sb.AppendLine();
        sb.AppendLine("    // Output answer");
        sb.AppendLine("    // println!(\"{{}}\", ans);");
        sb.AppendLine("}");
    }

    private static void GenerateGoTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();

        if (options.IncludeComments)
        {
            sb.AppendLine("    // Read input");
        }
        sb.AppendLine("    // TODO: Adapt input reading to problem format");
        sb.AppendLine("    // n := nextInt()");
        sb.AppendLine("    // a := make([]int, n)");
        sb.AppendLine("    // for i := 0; i < n; i++ { a[i] = nextInt() }");

        if (options.IsInteractive)
        {
            sb.AppendLine();
            sb.AppendLine("    // Interactive problem");
            sb.AppendLine("    // fmt.Println(query)");
        }

        sb.AppendLine();
        if (options.IncludeComments)
        {
            sb.AppendLine("    // TODO: Implement solution logic here");
            sb.AppendLine("    // ans := ...");
        }
        sb.AppendLine();
        sb.AppendLine("    // Output answer");
        sb.AppendLine("    // fmt.Println(ans)");
        sb.AppendLine("}");
    }

    private static void GenerateCSharpTemplate(StringBuilder sb, TemplateOptions options, string fastIo)
    {
        sb.AppendLine(fastIo);
        sb.AppendLine();

        if (options.IncludeComments)
        {
            sb.AppendLine("        // Read input");
        }
        sb.AppendLine("        // TODO: Adapt input reading to problem format");
        sb.AppendLine("        // int n = NextInt();");
        sb.AppendLine("        // int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = NextInt();");

        if (options.IsInteractive)
        {
            sb.AppendLine();
            sb.AppendLine("        // Interactive problem");
            sb.AppendLine("        // Console.WriteLine(query);");
            sb.AppendLine("        // sw.Flush();");
        }

        sb.AppendLine();
        if (options.IncludeComments)
        {
            sb.AppendLine("        // TODO: Implement solution logic here");
            sb.AppendLine("        // int ans = ...;");
        }
        sb.AppendLine();
        sb.AppendLine("        // Output answer");
        sb.AppendLine("        // sw.WriteLine(ans);");
        sb.AppendLine("        // sw.Flush();");
        sb.AppendLine("    }");
        sb.AppendLine("}");
    }

    private static void GenerateFooter(StringBuilder sb, TemplateOptions options)
    {
        string prefix = GetCommentPrefix(options.Language);
        sb.AppendLine();
        sb.AppendLine($"{prefix} End of template");
        sb.AppendLine($"{prefix} Good luck!");
    }

    public static string GetFileExtension(SolutionLanguage lang) => LanguageInfo[lang].Extension;

    public static IEnumerable<SolutionLanguage> GetSupportedLanguages() => LanguageInfo.Keys;
}
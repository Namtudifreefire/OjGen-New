// CliApp.cs - Xử lý tham số dòng lệnh (chuyển từ cli.cpp).
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using OjGen.Core;

namespace OjGen.Cli;

internal static class CliApp
{
    private sealed class CliProblemProfile
    {
        public int Version { get; set; } = 1;
        public string ProblemId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public string SolutionPath { get; set; } = "";
        public Dictionary<string, long> Ints { get; set; } = new();
        public Dictionary<string, string> Texts { get; set; } = new();
    }

    private static string UsageText()
    {
        var s = new System.Text.StringBuilder();
        s.Append($"ojgen {Util.Version} - Công cụ sinh test cho bài lập trình thi đấu (bản dòng lệnh; giao diện: OjGen.App)\n\n");
        s.Append("CÁCH DÙNG\n");
        s.Append("  ojgen --list                       Liệt kê các dạng bài (module)\n");
        s.Append("  ojgen --info <dạng>                Xem định dạng input và tham số của một dạng bài\n");
        s.Append("  ojgen --topics [--topic-source S]  Liệt kê chủ đề thuật toán từ các OJ\n");
        s.Append("  ojgen --topic <nguồn:nhãn>         Xem bài mẫu và khuôn input được gợi ý\n");
        s.Append("  ojgen --problem <dạng> [tùy chọn]  Sinh bộ test\n");
        s.Append("  ojgen --regen-out <thư mục> --solution <file>   Tạo lại .out cho thư mục test có sẵn\n");
        s.Append("  ojgen --zip-dir <thư mục>          Đóng gói ZIP thư mục test có sẵn\n");
        s.Append("  ojgen --import-tests <thư mục|ZIP> --out <thư mục mới>  Nhập test OJ vào thư mục chuẩn\n");
        s.Append("  ojgen --compare-package <A> --against <B>  So sánh nội dung hai bộ test\n");
        s.Append("  ojgen --completion <bash|powershell>  Tạo gợi ý lệnh cho shell\n");
        s.Append("  ojgen --problem <dạng> --audit ...  Kiểm định phát hành, ghi báo cáo và chỉ ZIP khi đạt\n");
        s.Append("  ojgen --audit-dir <thư mục> --problem <dạng>  Kiểm định/đóng gói test có sẵn\n");
        s.Append("  ojgen --ci-project <file.ojproject> [--json-report report.json]  Kiểm định headless, không sửa thư mục nguồn\n");
        s.Append("  ojgen --preset-save <tên> --problem <dạng> [--plan FILE]  Lưu preset ra đề; --preset FILE để dùng\n");
        s.Append("  ojgen --preset-list [--preset-dir DIR]  Liệt kê preset đã lưu\n");
        s.Append("  ojgen --library DIR [--library-search QUERY] [--library-tag TAG]  Tìm/lọc đề theo nhãn nhóm test\n");
        s.Append("  ojgen --library-clone FILE --out FILE.ojproject  Nhân bản project để bắt đầu một đề mới\n");
        s.Append("  ojgen --contest contest.ojcontest.json  Kiểm tra workspace nhiều bài và đường dẫn project\n");
        s.Append("  ojgen --contest contest.ojcontest.json --contest-export contest.zip  Gộp package các bài thành một ZIP contest\n");
        s.Append("  ojgen --compare-problem A --against B  So sánh hai bản đề/project/thư mục\n");
        s.Append("  ojgen --check-resources statement.ojdraft.json  Tìm ảnh/link local bị hỏng hoặc không an toàn\n");
        s.Append("  ojgen --check-translations translations.ojtranslation.json  Kiểm tra bản dịch, ví dụ và giới hạn\n");
        s.Append("  ojgen --export-tests DIR --format <ojgen|polygon|domjudge|dmoj|kattis|codeforces|atcoder> --out FILE.zip  Xuất test-data interchange\n");
        s.Append("  ojgen --convert-tests SRC --to <định dạng> --out FILE.zip [--from <định dạng>]  Chuyển đổi bộ test giữa các format OJ\n");
        s.Append("  ojgen --detect-format <thư mục|ZIP>  Phát hiện tự động format bộ test\n");
        s.Append("  ojgen --package-info <thư mục|ZIP>  Xem thông tin chi tiết bộ test\n");
        s.Append("  ojgen --import-tests <thư mục|ZIP> --out <thư mục mới> [--format <auto|...>]  Nhập test OJ vào thư mục chuẩn\n");
        s.Append("  ojgen --plugin-check DLL_OR_DIR  Kiểm tra plugin/API trước khi dùng (plugin được nạp trong process)\n");
        s.Append("  ojgen --plugin-search <từ khóa>  Tìm plugin generator trên GitHub\n");
        s.Append("  ojgen --plugin-install <repo|url>  Cài plugin từ GitHub repository\n");
        s.Append("  ojgen --plugin-update  Cập nhật tất cả plugin đã cài\n");
        s.Append("  ojgen --plugin-list  Liệt kê plugin đã cài\n");
        s.Append("  ojgen --plugin-remove <tên>  Gỡ plugin\n");
        s.Append("  ojgen --infer-config <statement.ojdraft.json|statement.md|statement.tex>  Phân tích đề bài gợi ý config sinh test\n");
        s.Append("  ojgen --shrink --input <file.inp> --solution <file> [--reference <file>] [--problem <dạng>] [tùy chọn]  Thu nhỏ test case giữ nguyên lỗi\n");
        s.Append("  ojgen --selftest                   Tự kiểm tra các module và bộ tạo ZIP\n");
        s.Append("  ojgen --stress-test --problem <dạng> --solution <file> [--reference <file>] [tùy chọn]  Stress test tham số để tìm biên độ fail\n");
        s.Append("  ojgen --search <từ khóa>         Tìm kiếm lệnh/tùy chọn theo từ khóa\n");
        s.Append("  ojgen --gen-validator --problem <dạng> [--out FILE] [--checker-name NAME]  Sinh C++ validator tự động\n");
        s.Append("  ojgen --gen-checker --problem <dạng> --checker-type <loại> [--out FILE] [--checker-name NAME] [--eps EPS] [--relative-eps 0/1]  Sinh C++ checker tự động\n");
        s.Append("  ojgen --verify-solutions --problem <dạng> --solutions <file1,file2,...> [--tests N] [--seed S] [--reference FILE]  Chạy nhiều lời giải, so sánh output\n");
        s.Append("  ojgen --gen-template --problem <dạng> --language <cpp|python|java|kotlin|pascal|rust|go|csharp> [--out FILE]  Sinh template lời giải mẫu\n");
        s.Append("  ojgen --deduplicate --problem <dạng> --solution <file> [--dry-run] [--keep-smallest]  Loại bỏ test trùng lặp/đồng dư\n");
        s.Append("  ojgen --estimate-limits --problem <dạng> --solution <file> [--time-safety 5] [--memory-safety 2]  Ước lượng time/memory limit tự động\n");
        s.Append("  ojgen --gen-examples --problem <dạng> [--count N] [--seed S] [--solution FILE] [--format md|txt|tex|html] [--out FILE]  Sinh test case ví dụ cho đề bài\n");
        s.Append("  ojgen --help | --version\n\n");
        s.Append("TÙY CHỌN KHI SINH TEST\n");
        s.Append($"  --tests N            Số lượng test (1..{Generator.MaxTests}, mặc định 10)\n");
        s.Append("  --seed S             Seed ngẫu nhiên (số nguyên không âm). Cùng seed + cùng cấu hình = cùng bộ test\n");
        s.Append("  --resume             Lưu checkpoint từ đầu hoặc tiếp tục; giữ nguyên seed và mọi tùy chọn cấu hình\n");
        s.Append("  --solution FILE      Lời giải (.c/.cpp, .py, .java, .kt, .pas/.pp, .cs, .rs, .go, .ojrun.json hoặc executable) tạo file .out\n");
        s.Append("  --out DIR            Thư mục chứa test (mặc định output/<dạng>)\n");
        s.Append("  --force              Ghi đè bộ test và metadata OjGen cũ (kể cả bản nháp statement); giữ file khác\n");
        s.Append("                       (mặc định: dùng thư mục mới <tên>_2, _3... nếu đã có test/metadata/ZIP)\n");
        s.Append("  --no-zip             Không tạo file ZIP (mặc định có tạo khi bộ test hoàn chỉnh hoặc chỉ có input)\n");
        s.Append("  --zip                Bật tạo ZIP theo chính sách trạng thái bộ test (mặc định)\n");
        s.Append("  --zip-incomplete     Vẫn tạo ZIP khi lời giải lỗi ở một số test\n");
        s.Append("  --rebuild            Biên dịch lại lời giải dù mã nguồn không đổi\n");
        s.Append("  --timeout MS         Thời gian tối đa mỗi test (ms)\n");
        s.Append("  --max-output-mb M    Dung lượng output tối đa mỗi test (MB)\n");
        s.Append("  --memory-mb M        Giới hạn bộ nhớ lời giải (MB, 0 = không giới hạn)\n");
        s.Append("  --compiler PATH      Trình biên dịch C++ (mặc định g++)\n");
        s.Append("  --cxxflags \"...\"     Cờ biên dịch\n");
        s.Append("  --python CMD         Lệnh chạy Python cho lời giải .py (mặc định tự tìm)\n");
        s.Append("  --prefix P           Tiền tố tên file test (mặc định test)\n");
        s.Append("  --no-compress        ZIP chỉ lưu, không nén\n");
        s.Append("  --settings FILE      File cấu hình (mặc định ojgen_settings.ini trong thư mục hiện tại)\n");
        s.Append("  --profile FILE       Dùng hồ sơ .ojproblem.json để nạp dạng bài và tham số mặc định\n");
        s.Append("  --plan FILE          Tái sử dụng kế hoạch nhóm .ojplan.json (chứa số lượng/cấu hình từng nhóm)\n");
        s.Append("  --coverage-required TAGS  Nhãn độ phủ bắt buộc, phân cách bằng dấu phẩy (vd small,boundary,stress)\n");
        s.Append("  --json-report FILE   Ghi kết quả cuối cùng dạng JSON vào file\n");
        s.Append("  --plugin PATH        Nạp plugin generator từ DLL hoặc thư mục plugins\n");
        s.Append("  --<tham số> GIÁ_TRỊ  Tham số riêng của dạng bài, xem bằng --info <dạng>\n\n");
        s.Append("TÙY CHỌN KHI STRESS TEST (--stress-test)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc)\n");
        s.Append("  --solution FILE      Lời giải cần test (.c/.cpp, .py, .java, .kt, .pas/.pp, .cs, .rs, .go, .ojrun.json hoặc executable)\n");
        s.Append("  --reference FILE     Lời giải tham chiếu (tùy chọn, để phát hiện WA)\n");
        s.Append("  --tests N            Số test mỗi cấu hình (mặc định 10)\n");
        s.Append("  --seed S             Seed cơ sở (null = random mỗi cấu hình)\n");
        s.Append("  --timeout MS         Thời gian tối đa mỗi test (ms)\n");
        s.Append("  --max-output-mb M    Dung lượng output tối đa mỗi test (MB)\n");
        s.Append("  --memory-mb M        Giới hạn bộ nhớ lời giải (MB, 0 = không giới hạn)\n");
        s.Append("  --compiler PATH      Trình biên dịch C++ (mặc định g++)\n");
        s.Append("  --cxxflags \"...\"     Cờ biên dịch\n");
        s.Append("  --python CMD         Lệnh chạy Python\n");
        s.Append("  --ignore-ws          Bỏ qua khoảng trắng khi so sánh output (mặc định bật)\n");
        s.Append("  --no-ignore-ws       Không bỏ qua khoảng trắng khi so sánh output\n");
        s.Append("  --settings FILE      File cấu hình (mặc định ojgen_settings.ini)\n");
        s.Append("  --json-report FILE   Ghi kết quả dạng JSON\n");
        s.Append("  --<tham số> MIN,MAX[,STEP]  Khoảng tham số: vd --minN 10,100,10 hoặc --minN 10,50,100,1000\n\n");
        s.Append("TÙY CHỌN TÌM KIẾM\n");
        s.Append("  --search <từ khóa>   Tìm kiếm các lệnh/tùy chọn liên quan đến từ khóa (vd: ojgen --search zip)\n\n");
        s.Append("TÙY CHỌN SINH VALIDATOR (--gen-validator)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc)\n");
        s.Append("  --out FILE           File output (mặc định ghi ra stdout)\n");
        s.Append("  --checker-name NAME  Tên validator/checker (mặc định: <dạng>_validator)\n\n");
        s.Append("TÙY CHỌN SINH CHECKER (--gen-checker)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc)\n");
        s.Append("  --checker-type LOẠI  Loại checker: Exact, ExactStrict, FloatingPoint, FloatingPointStrict, MultiSet, Permutation, GraphOutput, YesNo, CaseInsensitive, Custom\n");
        s.Append("  --out FILE           File output (mặc định ghi ra stdout)\n");
        s.Append("  --checker-name NAME  Tên checker (mặc định: <dạng>_checker)\n");
        s.Append("  --eps EPS            Epsilon cho FloatingPoint (mặc định 1e-9)\n");
        s.Append("  --relative-eps 0/1   Dùng epsilon tương đối (mặc định 1)\n");
        s.Append("  --custom-template FILE  Template cho Custom checker\n\n");
        s.Append("TÙY CHỌN XÁC THỰC NHIỀU LỜI GIẢI (--verify-solutions)\n");
        s.Append("  --problem <dạng>     Dạng bài để sinh input (bắt buộc)\n");
        s.Append("  --solutions FILES    Danh sách lời giải cách nhau bằng dấu phẩy (bắt buộc, ít nhất 2)\n");
        s.Append("  --tests N            Số test mỗi cấu hình (mặc định 100)\n");
        s.Append("  --seed S             Seed ngẫu nhiên\n");
        s.Append("  --reference FILE     Lời giải tham chiếu (tùy chọn)\n");
        s.Append("  --timeout MS         Thời gian tối đa mỗi test (ms)\n");
        s.Append("  --max-output-mb M    Dung lượng output tối đa (MB)\n");
        s.Append("  --memory-mb M        Giới hạn bộ nhớ (MB)\n");
        s.Append("  --no-ignore-ws       Không bỏ qua khoảng trắng khi so sánh\n");
        s.Append("  --<tham số> GIÁ_TRỊ  Tham số bài (giống --problem)\n\n");
        s.Append("TÙY CHỌN SINH TEMPLATE (--gen-template)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc)\n");
        s.Append("  --language LOẠI      Ngôn ngữ: cpp, python, java, kotlin, pascal, rust, go, csharp (bắt buộc)\n");
        s.Append("  --out FILE           File output (mặc định ghi ra stdout)\n");
        s.Append("  --no-fast-io         Không thêm code fast I/O\n");
        s.Append("  --no-comments        Không thêm comment mô tả input/constraints\n");
        s.Append("  --interactive        Sinh template cho bài interactive (có flush, giao thức hỏi-đáp)\n\n");
        s.Append("TÙY CHỌN KHỬ TRÙNG TEST (--deduplicate)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc, để xác định thư mục test)\n");
        s.Append("  --solution FILE      Lời giải để chạy semantic deduplication (so sánh output)\n");
        s.Append("  --dry-run            Chỉ báo cáo, không xóa file\n");
        s.Append("  --keep-smallest      Giữ file nhỏ nhất trong nhóm trùng lặp (mặc định)\n");
        s.Append("  --no-keep-smallest   Giữ file đầu tiên thay vì file nhỏ nhất\n");
        s.Append("  --no-semantic        Chỉ kiểm tra trùng lặp chính xác (hash), không so sánh output\n");
        s.Append("  --out DIR            Thư mục test (mặc định output/<dạng>)\n");
        s.Append("  --settings FILE      File cấu hình\n");
        s.Append("  --json-report FILE   Ghi kết quả JSON\n\n");
        s.Append("TÙY CHỌN ƯỚC LƯỢNG LIMIT (--estimate-limits)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc)\n");
        s.Append("  --solution FILE      Lời giải tham chiếu (bắt buộc)\n");
        s.Append("  --tests N            Số test mỗi cấu hình scale (mặc định 10)\n");
        s.Append("  --time-safety X      Hệ số an toàn time limit (mặc định 5.0)\n");
        s.Append("  --memory-safety X    Hệ số an toàn memory limit (mặc định 2.0)\n");
        s.Append("  --scale-min N        Hệ số scale tối thiểu (mặc định 1)\n");
        s.Append("  --scale-max N        Hệ số scale tối đa (mặc định 10)\n");
        s.Append("  --scale-steps N      Số bước scale (mặc định 5)\n");
        s.Append("  --timeout MS         Override timeout cho estimation\n");
        s.Append("  --memory-mb M        Override memory limit\n");
        s.Append("  --settings FILE      File cấu hình\n");
        s.Append("  --json-report FILE   Ghi kết quả JSON\n\n");
        s.Append("TÙY CHỌN SINH VÍ DỤ (--gen-examples)\n");
        s.Append("  --problem <dạng>     Dạng bài (bắt buộc)\n");
        s.Append("  --count N            Số lượng ví dụ (1..10, mặc định 3)\n");
        s.Append("  --seed S             Seed ngẫu nhiên (mặc định random)\n");
        s.Append("  --solution FILE      Lời giải để sinh output ví dụ (.c/.cpp, .py, .java, .kt, .pas/.pp, .cs, .rs, .go, .ojrun.json hoặc executable)\n");
        s.Append("  --format LOẠI        Định dạng output: md, txt, tex, html (mặc định md)\n");
        s.Append("  --out FILE           File output (mặc định ghi ra stdout)\n");
        s.Append("  --no-output          Không sinh output cho ví dụ\n");
        s.Append("  --no-explanation     Không sinh giải thích cho ví dụ\n");
        s.Append("  --settings FILE      File cấu hình\n");
        s.Append("  --json-report FILE   Ghi kết quả JSON\n\n");
        s.Append("TÙY CHỌN KHI THU NHỎ (--shrink)\n");
        s.Append("  --input FILE         File input cần thu nhỏ (bắt buộc)\n");
        s.Append("  --solution FILE      Lời giải bị lỗi (.c/.cpp, .py, .java, .kt, .pas/.pp, .cs, .rs, .go, .ojrun.json hoặc executable)\n");
        s.Append("  --reference FILE     Lời giải tham chiếu (tùy chọn, cho WA so sánh output)\n");
        s.Append("  --problem <dạng>     Dạng bài (tự phát hiện từ input nếu không cho)\n");
        s.Append("  --timeout MS         Thời gian tối đa mỗi chạy (ms, mặc định 2000)\n");
        s.Append("  --memory-mb M        Giới hạn bộ nhớ (MB, 0 = không giới hạn)\n");
        s.Append("  --max-output-mb M    Dung lượng output tối đa (MB)\n");
        s.Append("  --max-trials N       Số lần thử tối đa (mặc định 500)\n");
        s.Append("  --aggressive         Thử thu nhỏ mạnh hơn (xoá dòng/token đơn lẻ)\n");
        s.Append("  --no-ignore-ws       Không bỏ qua khoảng trắng khi so sánh output (cho WA)\n");
        s.Append("  --settings FILE      File cấu hình (mặc định ojgen_settings.ini)\n");
        s.Append("  --json-report FILE   Ghi kết quả dạng JSON\n\n");
        s.Append("KIỂM ĐỊNH PHÁT HÀNH (tùy chọn)\n");
        s.Append("  --audit               Kiểm định bộ vừa sinh trước khi tạo ZIP\n");
        s.Append("  --audit-dir DIR       Kiểm định thư mục test có sẵn; mặc định tạo ZIP nếu đạt\n");
        s.Append("  --statement FILE      Bản nháp .ojdraft.json từ giao diện để rà nội dung đề\n");
        s.Append("  --validator FILE      Chạy validator trên mọi input hợp lệ và một số input sai\n");
        s.Append("  --checker FILE        Chạy checker trên từng input/output trong audit\n");
        s.Append("  --checker-args TEXT   Mẫu argv: {input} {output} {answer} {test}\n");
        s.Append("  --checker-timeout MS  Timeout riêng mỗi lần chạy checker (mặc định theo --timeout)\n");
        s.Append("  --contract-suite FILE  Ca JSON validator/checker phải chấp nhận hoặc từ chối\n");
        s.Append("  --compare-solution FILE  Đối chiếu với --solution trên 100 test nhỏ\n");
        s.Append("  --allow-audit-warnings  Cho phép ZIP khi chỉ còn cảnh báo (lỗi vẫn chặn)\n");
        s.Append("  Khi --audit-dir, dùng --tests làm số input mong đợi; --seed giúp kiểm tra tái lập.\n");
        s.Append("  Báo cáo: AUDIT_REPORT.txt; ZIP kèm SHA256SUMS.txt, PACKAGE.txt và PACKAGE_SHA256SUMS.txt.\n\n");
        s.Append("CHỦ ĐỀ THUẬT TOÁN\n");
        s.Append("  --topics liệt kê chủ đề VNOI, QBOJ, Codeforces, LQDOJ, LTOJ và DMOJ; dùng --topic-source để lọc nguồn.\n");
        s.Append("  --topic chỉ hiển thị chi tiết nếu đứng một mình; khi kèm tùy chọn sinh test, OjGen dùng khuôn gợi ý\n");
        s.Append("  làm --problem mặc định. Chủ đề là gợi ý cấu trúc input, không thay cho việc đọc đề và giới hạn.\n\n");
        s.Append("VÍ DỤ\n");
        s.Append("  ojgen --list\n");
        s.Append("  ojgen --topics --topic-source LQDOJ\n");
        s.Append("  ojgen --topics --topic-source DMOJ\n");
        s.Append("  ojgen --topic \"LQDOJ:greedy (tham lam)\"\n");
        s.Append("  ojgen --topic \"DMOJ:Quy hoạch động\"\n");
        s.Append("  ojgen --topic \"LQDOJ:greedy (tham lam)\" --tests 20 --seed 2024\n");
        s.Append("  ojgen --problem array --tests 20 --seed 2024\n");
        s.Append("  ojgen --problem custom --tests 100 --seed 2024\n");
        s.Append("  ojgen --problem custom --tests 100 --n 20 --min -1000 --max 1000 --solution sol.cpp\n");
        s.Append("  ojgen --problem custom --tests 50 --bounds \"1:10,50:100,-20:20\" --solution \"D:\\OJ\\bai 1\\sol.cpp\"\n");
        s.Append("  ojgen --problem graph --tests 30 --minN 5 --maxN 1000 --minM 4 --maxM 5000 --connected 1 --weighted 1\n\n");
        s.Append("  ojgen --problem graph --tests 50 --seed 2026 --density 3 --directed 1 --connected 1  # mật độ dày\n\n");
        s.Append("  ojgen --stress-test --problem graph --solution sol.cpp --tests 20 --minN 10,1000,50 --maxN 20,2000,50 --minM 5,5000,50 --maxM 10,10000,50\n");
        s.Append("  ojgen --stress-test --problem array --solution sol.cpp --reference ref.cpp --tests 50 --minN 10,100000\n");
        s.Append("  ojgen --stress-test --problem custom --solution sol.py --tests 10 --n \"10,50,100,500,1000\" --min -1000 --max 1000\n\n");
        s.Append("  ojgen --problem array --tests 30 --seed 2024 --solution sol.cpp --audit --no-zip\n");
        s.Append("  ojgen --audit-dir output/array --problem array --tests 30 --seed 2024 --solution sol.cpp --allow-audit-warnings\n\n");
        s.Append("MÃ THOÁT: 0 = thành công, 1 = có khác biệt khi so sánh package hoặc lời giải lỗi/đã hủy, 2 = lỗi tham số, cấu hình hoặc kiểm định phát hành.\n");
        return s.ToString();
    }

    private static readonly string[] CompletionOptions =
    {
        "--help", "--version", "--list", "--topics", "--topic", "--topic-source", "--problem", "--info",
        "--tests", "--seed", "--solution", "--out", "--force", "--resume", "--no-zip", "--zip-incomplete",
        "--rebuild", "--timeout", "--max-output-mb", "--memory-mb", "--compiler", "--cxxflags", "--python",
        "--prefix", "--no-compress", "--settings", "--profile", "--plan", "--coverage-required", "--json-report",
        "--audit", "--audit-dir", "--validator", "--checker", "--checker-args", "--checker-timeout",
        "--compare-solution", "--statement", "--contract-suite", "--allow-audit-warnings", "--zip-dir", "--regen-out",
        "--import-tests", "--compare-package", "--against", "--completion", "--plugin", "--selftest",
        "--preset", "--preset-save", "--preset-list", "--preset-dir", "--ci-project", "--library", "--library-search",
        "--contest", "--compare-problem", "--check-resources", "--check-translations", "--format-info", "--export-tests", "--format", "--library-tag",
        "--library-clone",
        "--plugin-check",
        "--contest-export",
        "--shrink", "--input", "--reference", "--max-trials", "--aggressive", "--no-ignore-ws",
        "--stress-test", "--ignore-ws", "--no-ignore-ws",
        "--search",
        "--gen-validator", "--gen-checker", "--verify-solutions", "--checker-type", "--eps", "--relative-eps", "--solutions", "--checker-name", "--custom-template",
        "--gen-template", "--deduplicate", "--estimate-limits", "--gen-examples", "--language", "--time-safety", "--memory-safety", "--scale-min", "--scale-max", "--scale-steps", "--dry-run", "--keep-smallest", "--no-keep-smallest", "--no-semantic", "--no-fast-io", "--no-comments", "--interactive",
        "--convert-tests", "--detect-format", "--package-info", "--to", "--from",
        "--plugin-search", "--plugin-install", "--plugin-update", "--plugin-list", "--plugin-remove",
        "--infer-config", "--include-metadata",
    };

    private static string CompletionText(string shell)
    {
        string options = string.Join(' ', CompletionOptions);
        return shell.ToLowerInvariant() switch
        {
            "bash" => $"_ojgen_complete() {{ local cur=\"${{COMP_WORDS[COMP_CWORD]}}\"; COMPREPLY=( $(compgen -W '{options}' -- \"$cur\") ); }}\ncomplete -F _ojgen_complete ojgen\n",
            "powershell" => "Register-ArgumentCompleter -CommandName ojgen -ScriptBlock { param($wordToComplete) " +
                string.Join(',', CompletionOptions.Select(option => "'" + option + "'")) +
                " | Where-Object { $_ -like \"$wordToComplete*\" } | ForEach-Object { [System.Management.Automation.CompletionResult]::new($_, $_, 'ParameterValue', $_) } }\n",
            _ => "",
        };
    }

    private static bool WriteJsonReport(string path, object payload, out string? error)
    {
        error = null;
        try
        {
            string full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            AtomicFile.WriteAllText(full, System.Text.Json.JsonSerializer.Serialize(payload,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }), new System.Text.UTF8Encoding(false));
            return true;
        }
        catch (Exception ex) { error = "Không ghi được JSON report: " + ex.Message; return false; }
    }

    private static int FinishWithJson(Args args, int exitCode, object payload)
    {
        if (!args.Kv.TryGetValue("json-report", out string? path)) return exitCode;
        if (WriteJsonReport(path, payload, out string? error)) return exitCode;
        Err(error ?? "Không ghi được JSON report.");
        return 2;
    }

    private static string ListText()
    {
        var s = new System.Text.StringBuilder("Các dạng bài có sẵn:\n");
        foreach (var group in Problems.All.GroupBy(p => p.MainCategory))
        {
            s.Append('\n').Append(group.Key).Append(":\n");
            foreach (var p in group)
                s.Append("  ").Append(p.Id).Append(' ', p.Id.Length < 10 ? 10 - p.Id.Length : 1).Append(p.Title).Append('\n');
        }
        s.Append("\nXem chi tiết: ojgen --info <dạng>\n");
        return s.ToString();
    }

    private static string TopicKey(AlgorithmTopic topic) => $"{topic.Source}:{topic.Name}";

    private static string ListTopicsText(string? sourceFilter)
    {
        var s = new System.Text.StringBuilder("Chủ đề thuật toán có sẵn:\n");
        var topics = AlgorithmTopics.All
            .Where(t => sourceFilter == null || string.Equals(t.Source, sourceFilter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.Source, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var group in topics.GroupBy(t => t.Source))
        {
            s.Append('\n').Append(group.Key).Append(":\n");
            foreach (var topic in group)
            {
                s.Append("  ").Append(TopicKey(topic))
                    .Append(" | ").Append(topic.RecommendedProblemId);
                if (!string.IsNullOrWhiteSpace(topic.Category)) s.Append(" | ").Append(topic.Category);
                if (topic.ExampleProblem is { Length: > 0 } sample) s.Append(" | bài mẫu: ").Append(sample);
                s.Append('\n');
            }
        }
        s.Append("\nXem chi tiết: ojgen --topic \"<nguồn>:<nhãn>\"\n");
        return s.ToString();
    }

    private static bool TryResolveTopic(string query, out AlgorithmTopic? topic, out string error)
    {
        var all = AlgorithmTopics.All;
        var matches = all.Where(t =>
            string.Equals(TopicKey(t), query, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(t.DisplayName, query, StringComparison.OrdinalIgnoreCase)).ToList();

        if (matches.Count == 0)
            matches = all.Where(t => string.Equals(t.Name, query, StringComparison.OrdinalIgnoreCase)).ToList();

        if (matches.Count == 1)
        {
            topic = matches[0];
            error = "";
            return true;
        }

        topic = null;
        if (matches.Count > 1)
        {
            error = $"Chủ đề '{query}' bị trùng giữa nhiều nguồn. Dùng một khóa đầy đủ:\n  " +
                string.Join("\n  ", matches.Select(TopicKey));
        }
        else
        {
            error = $"Không tìm thấy chủ đề '{query}'. Dùng ojgen --topics để xem danh mục.";
        }
        return false;
    }

    private static string TopicInfoText(AlgorithmTopic topic)
    {
        var s = new System.Text.StringBuilder();
        s.AppendLine(TopicKey(topic));
        if (!string.IsNullOrWhiteSpace(topic.Category)) s.AppendLine("Nhóm: " + topic.Category);
        var recommended = Problems.Find(topic.RecommendedProblemId);
        if (recommended == null)
        {
            s.AppendLine("Chưa có khuôn input tương ứng trong OjGen.");
            return s.ToString();
        }

        s.AppendLine($"Khuôn input gợi ý: --problem {recommended.Id} ({recommended.Title})");
        if (topic.ExampleProblemUrl is { } exampleUrl && topic.ExampleProblem is { } exampleProblem)
            s.AppendLine($"Bài mẫu: {exampleProblem} — {exampleUrl}");
        s.AppendLine($"Dùng để sinh test: ojgen --topic \"{TopicKey(topic)}\" --tests 20 --seed 2024");
        s.AppendLine();
        s.Append(InfoText(recommended));
        return s.ToString();
    }

    private static bool HasGenerationOptions(Args args) =>
        args.Kv.Keys.Any(k => k is not "topic" and not "settings") ||
        args.Flags.Any(f => f is not "help" and not "h" and not "version" and not "list" and not "topics" and not "selftest");

    private static string InfoText(Problem p)
    {
        var s = new System.Text.StringBuilder();
        s.Append(p.Id).Append(" - ").Append(p.Title)
            .Append("\nNhóm chính: ").Append(p.MainCategory)
            .Append("\n\nĐỊNH DẠNG INPUT\n");
        foreach (var line in p.FormatDescription.Split('\n'))
            if (line.Length > 0) s.Append("  ").Append(line).Append('\n');
        s.Append("\nTHAM SỐ (--tên giá_trị)\n");
        var d = p.DefaultConfig();
        foreach (var ps in p.Params)
        {
            s.Append("  --").Append(ps.Key).Append("  : ").Append(ps.Label);
            if (ps.Type == ParamType.Int)
                s.Append($" [mặc định {Util.LL(d.I(ps.Key))}, miền {Util.LL(ps.Lo)}..{Util.LL(ps.Hi)}]");
            else if (ps.Type == ParamType.Bool)
                s.Append($" [0/1, mặc định {Util.LL(d.I(ps.Key))}]");
            else
                s.Append($" [mặc định \"{d.T(ps.Key)}\"]");
            s.Append('\n');
            if (ps.Help.Length > 0) s.Append("        ").Append(ps.Help).Append('\n');
        }
        return s.ToString();
    }

    private sealed class Args
    {
        public Dictionary<string, string> Kv = new();
        public HashSet<string> Flags = new();
        public List<string> Order = new();   // các khóa tham số theo thứ tự xuất hiện
    }

    private static readonly HashSet<string> FlagOnly = new()
    {
        "help", "h", "list", "topics", "version", "selftest", "force", "no-zip", "zip", "zip-incomplete", "rebuild", "no-compress",
        "audit", "allow-audit-warnings", "resume", "preset-list", "shrink", "aggressive", "no-ignore-ws",
        "stress-test", "ignore-ws", "gen-validator", "gen-checker", "verify-solutions",
        "gen-template", "deduplicate", "estimate-limits", "gen-examples",
        "no-comments", "no-fast-io", "no-keep-smallest", "no-semantic", "dry-run", "interactive",
        "no-output", "no-explanation",
        "plugin-update", "plugin-list", "include-metadata",
    };

    private static readonly HashSet<string> GlobalKeys = new()
    {
        "problem", "tests", "seed", "solution", "out", "timeout", "max-output-mb", "memory-mb", "compiler", "cxxflags",
        "prefix", "info", "regen-out", "zip-dir", "python", "settings", "topic", "topic-source",
        "audit-dir", "validator", "checker", "checker-args", "checker-timeout", "compare-solution", "statement", "contract-suite", "profile", "plan", "coverage-required",
        "completion", "import-tests", "compare-package", "against", "json-report", "plugin",
        "preset", "preset-save", "preset-dir", "ci-project", "library", "library-search", "contest", "compare-problem",
        "check-resources", "check-translations", "format-info", "export-tests", "format",
        "library-clone", "library-tag",
        "plugin-check",
        "contest-export",
        "shrink", "input", "reference", "max-trials", "aggressive", "no-ignore-ws",
        "search",
        "gen-validator", "gen-checker", "verify-solutions", "checker-type", "eps", "relative-eps", "solutions",
        "gen-template", "deduplicate", "estimate-limits", "gen-examples", "language", "time-safety", "memory-safety", "scale-min", "scale-max", "scale-steps", "dry-run", "keep-smallest",
        "convert-tests", "detect-format", "package-info", "to", "from", "include-metadata",
        "plugin-search", "plugin-install", "plugin-update", "plugin-list", "plugin-remove",
        "infer-config",
        "count", "format", "no-output", "no-explanation",
    };

    private static bool ParseArgs(IReadOnlyList<string> input, Args a, out string err)
    {
        err = "";
        for (int i = 0; i < input.Count; i++)
        {
            string s = input[i];
            if (s.StartsWith("--", StringComparison.Ordinal)) s = s[2..];
            else if (s == "-h" || s == "/?") s = "help";
            else
            {
                err = $"Đối số không hợp lệ: '{s}' (các tùy chọn bắt đầu bằng --).";
                return false;
            }
            string value = "";
            bool hasValue = false;
            int eq = s.IndexOf('=');
            if (eq >= 0)
            {
                value = s[(eq + 1)..];
                s = s[..eq];
                hasValue = true;
            }
            if (FlagOnly.Contains(s))
            {
                if (hasValue) { err = $"--{s} không nhận giá trị."; return false; }
                a.Flags.Add(s);
                continue;
            }
            if (!hasValue)
            {
                // Giá trị là đối số kế tiếp, kể cả khi bắt đầu bằng '-' (vd --min -20).
                if (i + 1 >= input.Count) { err = $"Thiếu giá trị cho --{s}."; return false; }
                value = input[++i];
            }
            if (a.Kv.ContainsKey(s)) { err = $"Tùy chọn --{s} bị lặp lại."; return false; }
            a.Kv[s] = value;
            a.Order.Add(s);
        }
        return true;
    }

    private static bool ApplySettingsOverrides(Args a, Settings st, out string err)
    {
        string error = "";
        bool Num(string k, long lo, long hi, out long v)
        {
            if (!Util.ParseLL(a.Kv[k], out v) || v < lo || v > hi)
            {
                error = $"--{k} phải là số nguyên trong [{lo}, {hi}].";
                return false;
            }
            return true;
        }
        bool ok = ApplyCore(a, st, Num, ref error);
        err = error;
        return ok;
    }

    private delegate bool NumFn(string k, long lo, long hi, out long v);

    private static bool ApplyCore(Args a, Settings st, NumFn Num, ref string err)
    {
        long x;
        if (a.Kv.ContainsKey("timeout")) { if (!Num("timeout", 1, 3600000, out x)) return false; st.TimeoutMs = (int)x; }
        if (a.Kv.ContainsKey("max-output-mb")) { if (!Num("max-output-mb", 1, 4096, out x)) return false; st.MaxOutputMB = x; }
        if (a.Kv.ContainsKey("memory-mb")) { if (!Num("memory-mb", 0, 1048576, out x)) return false; st.MemoryMB = x; }
        if (a.Kv.TryGetValue("compiler", out var comp)) st.Compiler = comp;
        if (a.Kv.TryGetValue("cxxflags", out var fl)) st.CxxFlags = fl;
        if (a.Kv.TryGetValue("python", out var py)) st.PythonCommand = py;
        if (a.Kv.TryGetValue("prefix", out var p))
        {
            foreach (char c in p)
                if (!(char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-'))
                {
                    err = "--prefix chỉ được chứa chữ, số, '_' và '-'.";
                    return false;
                }
            if (p.Length == 0) { err = "--prefix không được rỗng."; return false; }
            st.Prefix = p;
        }
        if (a.Flags.Contains("no-compress")) st.ZipCompress = false;
        return true;
    }

    private static void Err(string text) => Console.Error.WriteLine(text);

    private static int WorkspaceModes(Args args) => new[]
    {
        args.Kv.ContainsKey("preset-save"), args.Flags.Contains("preset-list"), args.Kv.ContainsKey("ci-project"),
        args.Kv.ContainsKey("library"), args.Kv.ContainsKey("contest"), args.Kv.ContainsKey("compare-problem"),
        args.Kv.ContainsKey("check-resources"), args.Kv.ContainsKey("check-translations"), args.Kv.ContainsKey("format-info"),
        args.Kv.ContainsKey("export-tests"), args.Kv.ContainsKey("library-clone"), args.Kv.ContainsKey("plugin-check"),
        args.Flags.Contains("stress-test"),
        args.Flags.Contains("gen-validator"),
        args.Flags.Contains("gen-checker"),
        args.Flags.Contains("verify-solutions"),
        args.Flags.Contains("gen-template"),
        args.Flags.Contains("deduplicate"),
        args.Flags.Contains("estimate-limits"),
        args.Flags.Contains("gen-examples"),
        args.Kv.ContainsKey("search"),
        args.Kv.ContainsKey("convert-tests"),
        args.Kv.ContainsKey("detect-format"),
        args.Kv.ContainsKey("package-info"),
        args.Kv.ContainsKey("plugin-search"),
        args.Flags.Contains("plugin-update"),
        args.Flags.Contains("plugin-list"),
        args.Kv.ContainsKey("plugin-install"),
        args.Kv.ContainsKey("plugin-remove"),
        args.Kv.ContainsKey("infer-config"),
        args.Kv.ContainsKey("import-tests"),
    }.Count(value => value);

    private static int RunWorkspaceCommand(Args a, IJobLog log)
    {
        try
        {
            if (a.Flags.Contains("preset-list"))
            {
                foreach (string path in AuthoringPresetStore.List(a.Kv.GetValueOrDefault("preset-dir")))
                {
                    try { var preset = AuthoringPreset.Load(path); Console.Out.WriteLine($"{preset.Name}\t{preset.ProblemId}\t{preset.TestCount} test\t{path}"); }
                    catch (Exception ex) { Console.Out.WriteLine($"INVALID\t{path}\t{ex.Message}"); }
                }
                return 0;
            }
            if (a.Kv.TryGetValue("preset-save", out string? presetName))
            {
                if (!a.Kv.TryGetValue("problem", out string? problemId)) throw new InvalidDataException("--preset-save cần --problem <dạng>.");
                var problem = Problems.Find(problemId) ?? throw new InvalidDataException("Không tìm thấy khuôn bài: " + problemId);
                var supportedOptions = new HashSet<string>(StringComparer.Ordinal)
                {
                    "preset-save", "preset-dir", "problem", "plan", "coverage-required", "seed", "tests",
                    "solution", "validator", "checker", "checker-args", "checker-timeout", "contract-suite",
                    "compare-solution", "json-report",
                };
                supportedOptions.UnionWith(problem.Params.Select(parameter => parameter.Key));
                string? unsupportedOption = a.Kv.Keys.FirstOrDefault(key => !supportedOptions.Contains(key));
                if (unsupportedOption != null)
                    throw new InvalidDataException($"--preset-save không hỗ trợ tùy chọn --{unsupportedOption}.");
                if (a.Flags.Count > 0)
                    throw new InvalidDataException("--preset-save không nhận tùy chọn dạng cờ.");
                TestPlanProfile plan = a.Kv.TryGetValue("plan", out string? planPath) ? TestPlanProfile.Load(planPath) : new TestPlanProfile { ProblemId = problem.Id };
                if (!string.Equals(plan.ProblemId, problem.Id, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("ProblemId trong --plan không khớp --problem.");
                var requiredTags = plan.RequiredCoverageTags?.ToList() ?? new List<string>();
                if (a.Kv.TryGetValue("coverage-required", out string? requiredTagText))
                {
                    if (TestCoverageTags.Parse(requiredTagText, out var parsedTags) is { } tagError) throw new InvalidDataException(tagError);
                    requiredTags = requiredTags.Concat(parsedTags).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    plan.RequiredCoverageTags = requiredTags.ToList();
                }
                Config config = problem.DefaultConfig();
                foreach (var parameter in problem.Params)
                {
                    if (!a.Kv.TryGetValue(parameter.Key, out string? raw)) continue;
                    if (parameter.Type == ParamType.Text) config.SetText(parameter.Key, raw);
                    else if (parameter.Type == ParamType.Bool)
                    {
                        string value = raw.ToLowerInvariant();
                        if (value is "1" or "true" or "yes" or "y") config.Set(parameter.Key, 1);
                        else if (value is "0" or "false" or "no" or "n") config.Set(parameter.Key, 0);
                        else throw new InvalidDataException($"--{parameter.Key} chỉ nhận 0 hoặc 1.");
                    }
                    else if (Util.ParseLL(raw, out long number)) config.Set(parameter.Key, number);
                    else throw new InvalidDataException($"Tham số --{parameter.Key} không phải số nguyên hợp lệ.");
                }
                if (Generator.ValidateFullConfig(problem, config) is { } configError) throw new InvalidDataException(configError);
                ulong? seed = null;
                if (a.Kv.TryGetValue("seed", out string? seedText))
                {
                    if (!Util.ParseULL(seedText, out ulong parsed)) throw new InvalidDataException("--seed phải là số nguyên không âm.");
                    seed = parsed;
                }
                int count = 10;
                if (a.Kv.TryGetValue("tests", out string? countText) && (!int.TryParse(countText, out count) || count < 1 || count > Generator.MaxTests))
                    throw new InvalidDataException($"--tests phải trong [1, {Generator.MaxTests}].");
                int checkerTimeout = 0;
                if (a.Kv.TryGetValue("checker-timeout", out string? checkerTimeoutText))
                {
                    if (!int.TryParse(checkerTimeoutText, out checkerTimeout) || checkerTimeout is < 1 or > 3600000)
                        throw new InvalidDataException("--checker-timeout phải là số nguyên trong [1, 3600000] ms.");
                    if (!a.Kv.ContainsKey("checker")) throw new InvalidDataException("--checker-timeout cần đi cùng --checker.");
                }
                if (a.Kv.ContainsKey("checker-args") && !a.Kv.ContainsKey("checker"))
                    throw new InvalidDataException("--checker-args cần đi cùng --checker.");
                var preset = new AuthoringPreset
                {
                    Name = presetName, ProblemId = problem.Id, TestCount = plan.Groups.Count > 0 ? plan.TotalTestCount : count,
                    ReferenceSolution = a.Kv.GetValueOrDefault("solution", ""),
                    Seed = seed, SeedPolicy = seed.HasValue ? "Fixed" : "Random", TestPlan = plan,
                    ValidatorPath = a.Kv.GetValueOrDefault("validator", ""), CheckerPath = a.Kv.GetValueOrDefault("checker", ""),
                    CheckerArguments = a.Kv.GetValueOrDefault("checker-args", "{input} {output} {answer}"),
                    CheckerTimeoutMs = checkerTimeout,
                    ContractSuitePath = a.Kv.GetValueOrDefault("contract-suite", ""),
                    CandidateSolution = a.Kv.GetValueOrDefault("compare-solution", ""),
                    RequiredCoverageTags = requiredTags,
                    Ints = new(config.Ints), Texts = new(config.Texts),
                };
                string saved = AuthoringPresetStore.Save(preset, a.Kv.GetValueOrDefault("preset-dir"));
                if (a.Kv.TryGetValue("json-report", out string? reportPath) &&
                    !WriteJsonReport(reportPath, new { exitCode = 0, preset = saved, preset.Name, preset.ProblemId, preset.TestCount }, out string? jsonError))
                    throw new IOException(jsonError ?? "Không ghi được JSON report.");
                Console.Out.WriteLine("Đã lưu preset: " + saved);
                return 0;
            }
            if (a.Kv.TryGetValue("ci-project", out string? ciProject))
            {
                var ciSettings = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? ciWarning);
                if (ciWarning != null) log.Line("! " + ciWarning);
                if (!ApplySettingsOverrides(a, ciSettings, out string ciError)) { Err("LỖI: " + ciError); return 2; }
                var outcome = CliProjectCiAudit.Run(ciProject, ciSettings, log);
                if (outcome.Error.Length > 0) Err("LỖI CI: " + outcome.Error);
                else Console.Out.WriteLine(outcome.Text);
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath, outcome.Json, out string? jsonError))
                { Err(jsonError ?? "Không ghi được JSON report."); return 2; }
                return outcome.ExitCode;
            }
            if (a.Kv.TryGetValue("library", out string? libraryPath))
            {
                var entries = ProblemLibrary.Scan(libraryPath, a.Kv.GetValueOrDefault("library-search"), a.Kv.GetValueOrDefault("library-tag"));
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath, new { count = entries.Count, entries }, out string? jsonError))
                    throw new IOException(jsonError ?? "Không ghi được JSON report.");
                foreach (var entry in entries) Console.Out.WriteLine($"{entry.Code}\t{entry.Name}\t{entry.ProblemId}\t[{string.Join(',', entry.Tags)}]\t{entry.Kind}\t{entry.Path}");
                Console.Out.WriteLine($"Tổng: {entries.Count} mục.");
                return 0;
            }
            if (a.Kv.TryGetValue("library-clone", out string? cloneSource))
            {
                if (!a.Kv.TryGetValue("out", out string? cloneDestination)) throw new InvalidDataException("--library-clone cần --out <file.ojproject>.");
                string cloned = ProblemLibrary.CloneProject(cloneSource, cloneDestination);
                Console.Out.WriteLine("Đã nhân bản project: " + cloned);
                return 0;
            }
            if (a.Kv.TryGetValue("plugin-check", out string? pluginCheckPath))
            {
                if (a.Kv.ContainsKey("plugin")) throw new InvalidDataException("Dùng --plugin-check PATH riêng; không kèm --plugin.");
                var messages = ProblemPluginLoader.LoadFrom(pluginCheckPath);
                foreach (string message in messages) Console.Out.WriteLine(message);
                bool failed = messages.Count == 0 || messages.Any(message => message.StartsWith("Không nạp", StringComparison.OrdinalIgnoreCase) ||
                    message.StartsWith("Không tìm thấy plugin", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("ID dạng bài rỗng hoặc trùng", StringComparison.OrdinalIgnoreCase));
                Console.Out.WriteLine(failed ? "Plugin chưa đạt kiểm tra tương thích." : "Plugin đã được nạp và tương thích API.");
                return failed ? 2 : 0;
            }
            if (a.Kv.TryGetValue("contest", out string? contestPath))
            {
                var contest = ContestWorkspaceDocument.Load(contestPath);
                string root = Path.GetDirectoryName(Path.GetFullPath(contestPath))!;
                var errors = new List<string>();
                var warnings = new List<string>();
                foreach (var item in contest.Problems.OrderBy(item => item.Order))
                {
                    string projectPath = Path.GetFullPath(Path.IsPathRooted(item.ProjectPath) ? item.ProjectPath : Path.Combine(root, item.ProjectPath));
                    if (item.PackagePath.Length > 0) item.PackagePath = Path.GetFullPath(Path.IsPathRooted(item.PackagePath) ? item.PackagePath : Path.Combine(root, item.PackagePath));
                    if (!File.Exists(projectPath)) { errors.Add($"{item.Code}: thiếu project {projectPath}"); continue; }
                    try
                    {
                        using var project = System.Text.Json.JsonDocument.Parse(File.ReadAllText(projectPath));
                        string id = project.RootElement.TryGetProperty("ProblemId", out var idValue) ? idValue.GetString() ?? "" : "";
                        string code = project.RootElement.TryGetProperty("ProblemCode", out var codeValue) ? codeValue.GetString() ?? "" : "";
                        if (id.Length == 0 || Problems.Find(id) == null) errors.Add($"{item.Code}: project dùng ProblemId không hợp lệ.");
                        if (code.Length > 0 && !string.Equals(code, item.Code, StringComparison.OrdinalIgnoreCase)) warnings.Add($"{item.Code}: mã trong project là '{code}'.");
                    }
                    catch (Exception ex) { errors.Add($"{item.Code}: project không đọc được: {ex.Message}"); }
                }
                Console.Out.WriteLine($"Contest '{contest.Name}': {contest.Problems.Count} bài, {contest.DurationMinutes} phút.");
                foreach (string error in errors) Console.Out.WriteLine("LỖI: " + error);
                foreach (string warning in warnings) Console.Out.WriteLine("LƯU Ý: " + warning);
                string? archivePath = null;
                if (errors.Count == 0 && a.Kv.TryGetValue("contest-export", out string? contestExport))
                {
                    archivePath = contest.ExportArchive(contestExport);
                    Console.Out.WriteLine("Đã gộp package contest: " + archivePath);
                }
                var result = new { passed = errors.Count == 0, contest.Name, contest.DurationMinutes, problemCount = contest.Problems.Count, archivePath, errors, warnings };
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath, result, out string? jsonError))
                    throw new IOException(jsonError ?? "Không ghi được JSON report.");
                return errors.Count > 0 ? 2 : warnings.Count > 0 ? 1 : 0;
            }
            if (a.Kv.TryGetValue("compare-problem", out string? left))
            {
                if (!a.Kv.TryGetValue("against", out string? right)) throw new InvalidDataException("--compare-problem cần --against <đường dẫn B>.");
                var diff = ProblemVersionComparer.Compare(left, right);
                foreach (string item in diff.Added) Console.Out.WriteLine("+ " + item);
                foreach (string item in diff.Removed) Console.Out.WriteLine("- " + item);
                foreach (string item in diff.Changed) Console.Out.WriteLine("* " + item);
                foreach (string item in diff.ReproducibilityRisks) Console.Out.WriteLine("! Rủi ro tái lập: " + item);
                Console.Out.WriteLine(diff.Same ? "Hai phiên bản giống nhau." : $"Khác nhau: +{diff.Added.Count} -{diff.Removed.Count} *{diff.Changed.Count}.");
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath,
                    new { same = diff.Same, diff.Added, diff.Removed, diff.Changed, diff.ReproducibilityRisks }, out string? jsonError))
                    throw new IOException(jsonError ?? "Không ghi được JSON report.");
                return diff.Same ? 0 : 1;
            }
            if (a.Kv.TryGetValue("check-resources", out string? statementPath))
            {
                string source;
                if (Path.GetFileName(statementPath).EndsWith(".ojdraft.json", StringComparison.OrdinalIgnoreCase))
                {
                    using var statement = System.Text.Json.JsonDocument.Parse(File.ReadAllText(statementPath));
                    source = string.Join("\n", "# " + ReadJsonString(statement.RootElement, "Name"), ReadJsonString(statement.RootElement, "Description"),
                        ReadJsonString(statement.RootElement, "Input"), ReadJsonString(statement.RootElement, "Output"), ReadJsonString(statement.RootElement, "Constraints"), ReadJsonString(statement.RootElement, "Examples"));
                }
                else source = File.ReadAllText(statementPath);
                var resources = StatementResourceManager.CheckContent(source, Path.GetDirectoryName(Path.GetFullPath(statementPath))!);
                foreach (string item in resources.Missing) Console.Out.WriteLine("MISSING: " + item);
                foreach (string item in resources.Unsafe) Console.Out.WriteLine("UNSAFE: " + item);
                foreach (string item in resources.Remote) Console.Out.WriteLine("REMOTE (offline, not checked): " + item);
                Console.Out.WriteLine(resources.IsValid ? "Tài nguyên nội bộ hợp lệ." : "Có tài nguyên bị thiếu hoặc đường dẫn không an toàn.");
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath,
                    new { passed = resources.IsValid, resources.Missing, resources.Unsafe, resources.Remote }, out string? jsonError)) throw new IOException(jsonError ?? "Không ghi được JSON report.");
                return resources.IsValid ? 0 : 2;
            }
            if (a.Kv.TryGetValue("check-translations", out string? translationsPath))
            {
                var report = TranslationManager.Check(translationsPath);
                foreach (string item in report.Errors) Console.Out.WriteLine("LỖI: " + item);
                foreach (string item in report.Warnings) Console.Out.WriteLine("LƯU Ý: " + item);
                Console.Out.WriteLine(report.Passed ? "Kiểm tra bản dịch đạt." : "Kiểm tra bản dịch chưa đạt.");
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath,
                    new { passed = report.Passed, report.Errors, report.Warnings }, out string? jsonError)) throw new IOException(jsonError ?? "Không ghi được JSON report.");
                return report.Passed ? report.Warnings.Count > 0 ? 1 : 0 : 2;
            }
            if (a.Kv.TryGetValue("format-info", out string? format))
            {
                Console.Out.WriteLine("Định dạng test-data có thể nhập: " + string.Join("; ", ProblemFormatCompatibility.SupportedTestFormats));
                Console.Out.WriteLine(ProblemFormatCompatibility.CompatibilityNote(format));
                return 0;
            }
            if (a.Kv.TryGetValue("export-tests", out string? exportSource))
            {
                if (!a.Kv.TryGetValue("format", out string? formatName) || !a.Kv.TryGetValue("out", out string? outputPath))
                    throw new InvalidDataException("--export-tests cần --format <định dạng> và --out <file.zip>.");
                bool includeMetadata = a.Flags.Contains("include-metadata");
                var exported = TestPackageTools.ExportTestData(exportSource, outputPath, formatName, includeMetadata);
                Console.Out.WriteLine($"Đã xuất {exported.TestCount} test-data dạng {exported.Format}: {exported.ArchivePath}");
                Console.Out.WriteLine("Đây là gói test-data trung gian, không gồm statement, checker, validator hoặc toàn bộ metadata native của judge.");
                if (a.Kv.TryGetValue("json-report", out string? reportPath) && !WriteJsonReport(reportPath,
                    new { archivePath = exported.ArchivePath, exported.Format, exported.TestCount }, out string? jsonError)) throw new IOException(jsonError ?? "Không ghi được JSON report.");
                return 0;
            }
            if (a.Kv.ContainsKey("convert-tests"))
            {
                return RunConvertTestsCommand(a, log);
            }
            if (a.Kv.ContainsKey("detect-format"))
            {
                return RunDetectFormatCommand(a, log);
            }
            if (a.Kv.ContainsKey("package-info"))
            {
                return RunPackageInfoCommand(a, log);
            }
            if (a.Flags.Contains("plugin-update"))
            {
                return RunPluginUpdateCommand(a, log);
            }
            if (a.Flags.Contains("plugin-list"))
            {
                return RunPluginListCommand(a, log);
            }
            if (a.Kv.ContainsKey("plugin-search"))
            {
                return RunPluginSearchCommand(a, log);
            }
            if (a.Kv.ContainsKey("plugin-install"))
            {
                return RunPluginInstallCommand(a, log);
            }
            if (a.Kv.ContainsKey("plugin-remove"))
            {
                return RunPluginRemoveCommand(a, log);
            }
            if (a.Kv.ContainsKey("infer-config"))
            {
                return RunInferConfigCommand(a, log);
            }
            if (a.Kv.TryGetValue("import-tests", out string? importSource))
            {
                if (!a.Kv.TryGetValue("out", out string? importDest) || a.Kv.ContainsKey("problem"))
                    throw new InvalidDataException("--import-tests cần --out <thư mục đích mới> và không dùng --problem.");
                var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
                if (warn != null) Console.Out.WriteLine("CẢNH BÁO: " + warn);
                string importFormat = a.Kv.GetValueOrDefault("format", "auto");
                var imported = TestPackageTools.Import(importSource, importDest, st.Prefix, importFormat);
                Console.Out.WriteLine($"Đã nhập {imported.Inputs} input và {imported.Outputs} output vào {Path.GetFullPath(importDest)}.");
                foreach (string warning in imported.Warnings) Console.Out.WriteLine("  ! " + warning);
                if (a.Kv.TryGetValue("json-report", out string? jsonPath) && !WriteJsonReport(jsonPath,
                    new { exitCode = 0, imported.Inputs, imported.Outputs, imported.Warnings, destination = Path.GetFullPath(importDest) }, out string? jsonError))
                    throw new IOException(jsonError ?? "Không ghi được JSON report.");
                return 0;
            }
            if (a.Flags.Contains("stress-test"))
            {
                return RunStressTestCommand(a, log);
            }
            if (a.Flags.Contains("gen-validator"))
            {
                return RunValidatorGeneratorCommand(a, log);
            }
            if (a.Flags.Contains("gen-checker"))
            {
                return RunCheckerGeneratorCommand(a, log);
            }
            if (a.Flags.Contains("verify-solutions"))
            {
                return RunVerifySolutionsCommand(a, log);
            }
            if (a.Flags.Contains("gen-template"))
            {
                return RunTemplateGeneratorCommand(a, log);
            }
            if (a.Flags.Contains("deduplicate"))
            {
                return RunDeduplicateCommand(a, log);
            }
            if (a.Flags.Contains("estimate-limits"))
            {
                return RunEstimateLimitsCommand(a, log);
            }
            if (a.Flags.Contains("gen-examples"))
            {
                return RunGenExamplesCommand(a, log);
            }
            if (a.Kv.TryGetValue("search", out string? searchQuery))
            {
                return RunSearchCommand(a, searchQuery);
            }
        }
        catch (Exception ex) { Err("LỖI workspace: " + ex.Message + "\nStack: " + ex.StackTrace); return 2; }
        return 2;
    }

    private static string ReadJsonString(System.Text.Json.JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() ?? "" : "";

    public static int Run(string[] argv)
    {
        var a = new Args();
        if (!ParseArgs(argv, a, out string err))
        {
            Err("LỖI: " + err + "\nXem hướng dẫn: ojgen --help");
            return 2;
        }
        var log = new ConsoleLog();
        string defaultPluginPath = Path.Combine(AppContext.BaseDirectory, "plugins");
        if (!a.Kv.ContainsKey("plugin-check"))
        {
            if (a.Kv.TryGetValue("plugin", out string? pluginPath))
                foreach (string pluginMessage in ProblemPluginLoader.LoadFrom(pluginPath))
                    Console.Error.WriteLine("PLUGIN: " + pluginMessage);
            else if (Directory.Exists(defaultPluginPath))
                foreach (string pluginMessage in ProblemPluginLoader.LoadFrom(defaultPluginPath))
                    Console.Error.WriteLine("PLUGIN: " + pluginMessage);
        }
        if (argv.Length == 0 || a.Flags.Contains("help") || a.Flags.Contains("h")) { Console.Out.Write(UsageText()); return 0; }
        if (a.Flags.Contains("version")) { Console.Out.WriteLine("ojgen " + Util.Version); return 0; }
        if (a.Flags.Contains("list")) { Console.Out.Write(ListText()); return 0; }
        if (a.Flags.Contains("selftest")) return SelfTest.Run(log);
        int workspaceModes = WorkspaceModes(a);
        if (workspaceModes > 1) { Err("LỖI: chạy một lệnh workspace mỗi lần."); return 2; }
        if (workspaceModes == 1) return RunWorkspaceCommand(a, log);
        if (a.Kv.ContainsKey("preset-dir") || a.Kv.ContainsKey("library-search") || a.Kv.ContainsKey("library-tag") || (a.Kv.ContainsKey("format") && !a.Kv.ContainsKey("import-tests") && !a.Kv.ContainsKey("export-tests")) || a.Kv.ContainsKey("contest-export") && !a.Kv.ContainsKey("contest"))
        { Err("LỖI: tùy chọn workspace đang thiếu lệnh tương ứng."); return 2; }
        if (a.Flags.Contains("topics"))
        {
            if (a.Kv.ContainsKey("topic")) { Err("LỖI: không dùng --topic cùng --topics."); return 2; }
            var sources = AlgorithmTopics.All.Select(t => t.Source).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var sourceFilter = a.Kv.GetValueOrDefault("topic-source");
            if (sourceFilter != null && !sources.Contains(sourceFilter, StringComparer.OrdinalIgnoreCase))
            {
                Err("LỖI: nguồn chủ đề không hợp lệ. Nguồn có sẵn: " + string.Join(", ", sources));
                return 2;
            }
            Console.Out.Write(ListTopicsText(sourceFilter));
            return 0;
        }
        if (a.Kv.ContainsKey("topic-source"))
        {
            Err("LỖI: --topic-source chỉ dùng cùng --topics.");
            return 2;
        }
        AlgorithmTopic? selectedTopic = null;
        if (a.Kv.TryGetValue("topic", out var topicQuery))
        {
            if (a.Kv.ContainsKey("info")) { Err("LỖI: dùng --topic hoặc --info trong một lần gọi."); return 2; }
            if (!TryResolveTopic(topicQuery, out selectedTopic, out err)) { Err("LỖI: " + err); return 2; }
            if (!HasGenerationOptions(a))
            {
                Console.Out.Write(TopicInfoText(selectedTopic!));
                return 0;
            }
            if (a.Kv.ContainsKey("regen-out") || a.Kv.ContainsKey("zip-dir"))
            {
                Err("LỖI: --topic dùng để chọn khuôn sinh test, không dùng cùng --regen-out hoặc --zip-dir.");
                return 2;
            }
        }
        if (a.Kv.TryGetValue("info", out var infoId))
        {
            var ip = Problems.Find(infoId);
            if (ip == null) { Err($"LỖI: không có dạng bài '{infoId}'.\n{ListText()}"); return 2; }
            Console.Out.Write(InfoText(ip));
            return 0;
        }

        bool auditDirMode = a.Kv.ContainsKey("audit-dir");
        bool auditMode = a.Flags.Contains("audit") || auditDirMode;
        bool auditOptionsSupplied = new[] { "validator", "checker", "checker-args", "checker-timeout", "compare-solution", "statement", "contract-suite" }.Any(a.Kv.ContainsKey);
        if (a.Flags.Contains("audit") && auditDirMode)
        {
            Err("LỖI: dùng --audit khi sinh test hoặc --audit-dir khi kiểm định thư mục có sẵn.");
            return 2;
        }
        if (!auditMode && (auditOptionsSupplied || a.Flags.Contains("allow-audit-warnings")))
        {
            Err("LỖI: tùy chọn audit cần --audit hoặc --audit-dir.");
            return 2;
        }
        if (a.Kv.TryGetValue("contract-suite", out string? contractPath) && !File.Exists(contractPath))
        { Err("LỖI: không tìm thấy --contract-suite: " + contractPath); return 2; }
        if (auditDirMode && (a.Kv.ContainsKey("out") || a.Kv.ContainsKey("regen-out") || a.Kv.ContainsKey("zip-dir")))
        {
            Err("LỖI: --audit-dir không dùng cùng --out, --regen-out hoặc --zip-dir.");
            return 2;
        }
        if (auditMode && (a.Kv.ContainsKey("regen-out") || a.Kv.ContainsKey("zip-dir")))
        {
            Err("LỖI: kiểm định phát hành không dùng cùng --regen-out hoặc --zip-dir.");
            return 2;
        }

        CliProblemProfile? profile = null;
        if (a.Kv.TryGetValue("profile", out var profilePath))
        {
            try
            {
                profile = System.Text.Json.JsonSerializer.Deserialize<CliProblemProfile>(File.ReadAllText(profilePath),
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (profile == null || profile.Version != 1 || Problems.Find(profile.ProblemId) == null)
                    throw new InvalidDataException("Phiên bản hồ sơ không hỗ trợ hoặc không tìm thấy khuôn bài.");
                if (a.Kv.TryGetValue("problem", out var requestedId) && !string.Equals(requestedId, profile.ProblemId, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("--problem không khớp ProblemId trong hồ sơ.");
            }
            catch (Exception ex)
            {
                Err("LỖI hồ sơ: " + ex.Message);
                return 2;
            }
        }

        AuthoringPreset? authoringPreset = null;
        TestPlanProfile? testPlan = null;
        if (a.Kv.TryGetValue("preset", out string? presetPath))
        {
            if (profile != null || a.Kv.ContainsKey("plan")) { Err("LỖI: dùng một trong --profile, --plan hoặc --preset."); return 2; }
            try
            {
                authoringPreset = AuthoringPreset.Load(presetPath);
                if (a.Kv.TryGetValue("problem", out string? presetProblem) && !string.Equals(presetProblem, authoringPreset.ProblemId, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("--problem không khớp ProblemId trong preset.");
                if (authoringPreset.TestPlan.Groups.Count > 0) testPlan = authoringPreset.TestPlan;
            }
            catch (Exception ex) { Err("LỖI preset: " + ex.Message); return 2; }
            if (auditDirMode) { Err("LỖI: --preset dùng để sinh test; --audit-dir kiểm định thư mục có sẵn."); return 2; }
            auditMode |= authoringPreset.ValidatorPath.Length > 0 || authoringPreset.CheckerPath.Length > 0 ||
                authoringPreset.ContractSuitePath.Length > 0 || authoringPreset.CandidateSolution.Length > 0;
        }
        else if (a.Kv.TryGetValue("plan", out var planPath))
        {
            try { testPlan = TestPlanProfile.Load(planPath); }
            catch (Exception ex) { Err("LỖI kế hoạch test: " + ex.Message); return 2; }
            if (profile != null) { Err("LỖI: dùng --plan hoặc --profile trong một lần gọi, không dùng cùng nhau."); return 2; }
            if (auditDirMode) { Err("LỖI: --plan dùng để sinh test; --audit-dir kiểm định thư mục có sẵn."); return 2; }
        }

        var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
        if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);
        if (!ApplySettingsOverrides(a, st, out err)) { Err("LỖI: " + err); return 2; }
        int checkerTimeoutMs = 0;
        if (a.Kv.TryGetValue("checker-timeout", out var checkerTimeoutText))
        {
            if (!Util.ParseLL(checkerTimeoutText, out long parsedCheckerTimeout) || parsedCheckerTimeout < 1 || parsedCheckerTimeout > 3600000)
            { Err("LỖI: --checker-timeout phải là số nguyên trong [1, 3600000] ms."); return 2; }
            checkerTimeoutMs = (int)parsedCheckerTimeout;
        }
        if ((a.Kv.ContainsKey("checker-args") || a.Kv.ContainsKey("checker-timeout")) && !a.Kv.ContainsKey("checker"))
        { Err("LỖI: --checker-args và --checker-timeout cần đi cùng --checker."); return 2; }
        if (a.Flags.Contains("zip") && a.Flags.Contains("no-zip"))
        {
            Err("LỖI: không dùng đồng thời --zip và --no-zip.");
            return 2;
        }
        ZipMode zipMode = a.Flags.Contains("no-zip") ? ZipMode.No : ZipMode.Yes;
        if (a.Flags.Contains("resume") && a.Flags.Contains("force"))
        { Err("LỖI: --resume và --force không dùng cùng nhau."); return 2; }

        if (a.Kv.TryGetValue("completion", out string? shell))
        {
            string completion = CompletionText(shell);
            if (completion.Length == 0) { Err("LỖI: --completion chỉ nhận bash hoặc powershell."); return 2; }
            Console.Out.Write(completion);
            return 0;
        }
        if (a.Flags.Contains("shrink"))
        {
            return RunShrinkCommand(a, log);
        }
        if (a.Kv.TryGetValue("compare-package", out string? packageA) || a.Kv.ContainsKey("against"))
        {
            if (packageA == null || !a.Kv.TryGetValue("against", out string? packageB))
            { Err("LỖI: dùng --compare-package <A> --against <B>."); return 2; }
            try
            {
                var diff = TestPackageTools.Compare(packageA, packageB);
                Console.Out.WriteLine($"Trùng nội dung: {diff.Identical}; thêm ở B: {diff.Added.Count}; thiếu ở B: {diff.Removed.Count}; khác nội dung: {diff.Changed.Count}.");
                foreach (string item in diff.Added) Console.Out.WriteLine("  + " + item);
                foreach (string item in diff.Removed) Console.Out.WriteLine("  - " + item);
                foreach (string item in diff.Changed) Console.Out.WriteLine("  * " + item);
                int diffExitCode = diff.Same ? 0 : 1;
                if (a.Kv.TryGetValue("json-report", out string? jsonPath) && !WriteJsonReport(jsonPath,
                    new { exitCode = diffExitCode, same = diff.Same, diff.Identical, diff.Added, diff.Removed, diff.Changed }, out string? jsonError))
                { Err(jsonError ?? "Không ghi được JSON report."); return 2; }
                return diffExitCode;
            }
            catch (Exception ex) { Err("LỖI so sánh gói test: " + ex.Message); return 2; }
        }

        if (a.Kv.TryGetValue("zip-dir", out var zdir))
        {
            bool ok = Job.ZipTestFolder(zdir, st, log, out string? zipPath);
            int code = ok ? 0 : 2;
            if (a.Kv.TryGetValue("json-report", out string? jsonPath) && !WriteJsonReport(jsonPath, new { ok, zipPath }, out string? jsonError))
            { Err(jsonError ?? "Không ghi được JSON report."); return 2; }
            return code;
        }
        if (a.Kv.TryGetValue("regen-out", out var rdir))
        {
            if (!a.Kv.TryGetValue("solution", out var rsol)) { Err("LỖI: --regen-out cần --solution <file lời giải>."); return 2; }
            var regenerated = Job.RegenerateOutputs(rdir, rsol, st, zipMode, a.Flags.Contains("rebuild"), a.Flags.Contains("zip-incomplete"), log);
            if (a.Kv.TryGetValue("json-report", out string? jsonPath) && !WriteJsonReport(jsonPath, new { exitCode = regenerated.ExitCode, status = regenerated.Status.ToString(), regenerated.OutDir, regenerated.ZipPath, regenerated.InputCount, regenerated.Report }, out string? jsonError))
            { Err(jsonError ?? "Không ghi được JSON report."); return 2; }
            return regenerated.ExitCode;
        }
        string pid;
        if (a.Kv.TryGetValue("problem", out var explicitProblemId)) pid = explicitProblemId;
        else if (profile is not null) pid = profile.ProblemId;
        else if (authoringPreset is not null) pid = authoringPreset.ProblemId;
        else if (testPlan is not null) pid = testPlan.ProblemId;
        else if (selectedTopic is not null)
        {
            pid = selectedTopic.RecommendedProblemId;
            Console.Out.WriteLine($"Chủ đề {TopicKey(selectedTopic)}: dùng khuôn input gợi ý --problem {pid}.");
        }
        else
        {
            Err("LỖI: thiếu --problem <dạng>. Dùng --list để xem các dạng bài.");
            return 2;
        }
        var prob = Problems.Find(pid);
        if (prob == null) { Err($"LỖI: không có dạng bài '{pid}'.\n{ListText()}"); return 2; }
        if (selectedTopic is not null && prob.Id != selectedTopic.RecommendedProblemId)
            Console.Out.WriteLine($"Chủ đề {TopicKey(selectedTopic)} gợi ý --problem {selectedTopic.RecommendedProblemId}; đang dùng dạng --problem {prob.Id} theo yêu cầu.");

        var job = new JobSpec { Problem = prob, Cfg = prob.DefaultConfig() };
        if (profile is not null)
        {
            foreach (var param in prob.Params)
            {
                if (param.Type == ParamType.Text && profile.Texts.TryGetValue(param.Key, out var textValue)) job.Cfg.SetText(param.Key, textValue);
                else if (param.Type != ParamType.Text && profile.Ints.TryGetValue(param.Key, out var intValue)) job.Cfg.Set(param.Key, intValue);
            }
            job.ProblemName = profile.Name;
            job.ProblemCode = profile.Code;
        }
        else if (authoringPreset is not null)
        {
            foreach (var parameter in prob.Params)
            {
                if (parameter.Type == ParamType.Text && authoringPreset.Texts.TryGetValue(parameter.Key, out string? textValue)) job.Cfg.SetText(parameter.Key, textValue);
                else if (parameter.Type != ParamType.Text && authoringPreset.Ints.TryGetValue(parameter.Key, out long intValue)) job.Cfg.Set(parameter.Key, intValue);
            }
        }
        var explicitKeys = new HashSet<string>();
        var specs = prob.Params.ToDictionary(x => x.Key);
        foreach (var k in a.Order)
        {
            if (GlobalKeys.Contains(k)) continue;
            if (!specs.TryGetValue(k, out var ps))
            {
                string names = string.Concat(prob.Params.Select(x => " --" + x.Key));
                Err($"LỖI: dạng bài '{prob.Id}' không có tham số --{k}.\n  Các tham số hợp lệ:{names}\n  Xem chi tiết: ojgen --info {prob.Id}");
                return 2;
            }
            string v = a.Kv[k];
            if (ps.Type == ParamType.Text) job.Cfg.SetText(k, v);
            else if (ps.Type == ParamType.Bool)
            {
                string b = v.ToLowerInvariant();
                if (b is "1" or "true" or "yes" or "y") job.Cfg.Set(k, 1);
                else if (b is "0" or "false" or "no" or "n") job.Cfg.Set(k, 0);
                else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
            }
            else
            {
                if (!Util.ParseLL(v, out long x))
                {
                    Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ (hoặc vượt phạm vi long long).");
                    return 2;
                }
                job.Cfg.Set(k, x);
            }
            explicitKeys.Add(k);
        }
        prob.FinalizeCliConfig(job.Cfg, explicitKeys);
        if (Generator.ValidateFullConfig(prob, job.Cfg) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }
        if (testPlan != null && explicitKeys.Count > 0)
        { Err("LỖI: --plan đã chứa cấu hình cho từng nhóm; không truyền thêm tham số riêng của khuôn."); return 2; }

        long tests = authoringPreset?.TestCount ?? 10;
        if (testPlan != null && a.Kv.ContainsKey("tests"))
        { Err("LỖI: số test đã được lưu trong --plan; bỏ --tests."); return 2; }
        if (a.Kv.TryGetValue("tests", out var ts) && (!Util.ParseLL(ts, out tests) || tests < 1 || tests > Generator.MaxTests))
        {
            Err($"LỖI: --tests phải là số nguyên trong [1, {Generator.MaxTests}].");
            return 2;
        }
        job.TestCount = (int)tests;
        if (testPlan != null)
        {
            try
            {
                job.Groups = testPlan.ToGroups(prob);
                job.TestCount = testPlan.TotalTestCount;
                job.RequiredCoverageTags = testPlan.RequiredCoverageTags?.ToList() ?? new List<string>();
            }
            catch (Exception ex) { Err("LỖI kế hoạch test: " + ex.Message); return 2; }
        }
        if (a.Kv.TryGetValue("coverage-required", out string? requiredTagText))
        {
            if (TestCoverageTags.Parse(requiredTagText, out var parsedRequiredTags) is { } coverageTagError)
            { Err("LỖI nhãn độ phủ: " + coverageTagError); return 2; }
            job.RequiredCoverageTags = job.RequiredCoverageTags.Concat(parsedRequiredTags)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        else if (authoringPreset != null && job.RequiredCoverageTags.Count == 0)
            job.RequiredCoverageTags = authoringPreset.RequiredCoverageTags.ToList();
        if (a.Kv.TryGetValue("seed", out var ss))
        {
            if (!Util.ParseULL(ss, out ulong sv)) { Err("LỖI: --seed phải là số nguyên không âm."); return 2; }
            job.Seed = sv;
        }
        else if (authoringPreset?.SeedPolicy == "Fixed") job.Seed = authoringPreset.Seed;
        if (a.Flags.Contains("resume") && job.Seed == null)
        { Err("LỖI: --resume cần --seed để tái tạo đúng cùng cấu hình và thứ tự sinh."); return 2; }
        if (a.Kv.TryGetValue("solution", out var sol))
        {
            job.SolutionPath = sol;
            if (sol.Trim().Length == 0) { Err("LỖI: --solution rỗng."); return 2; }
        }
        else if (profile is not null) job.SolutionPath = profile.SolutionPath;
        else if (authoringPreset is not null) job.SolutionPath = authoringPreset.ReferenceSolution;

        if (auditDirMode)
        {
            string auditDir = a.Kv["audit-dir"];
            if (!Directory.Exists(auditDir)) { Err("LỖI: không tìm thấy thư mục --audit-dir: " + auditDir); return 2; }
            int inputCount = FileManager.ListFilesWithExt(auditDir, ".inp").Count;
            var auditSpec = new JobSpec
            {
                Problem = prob,
                Cfg = job.Cfg.Clone(),
                TestCount = a.Kv.ContainsKey("tests") ? job.TestCount : inputCount,
                GeneratedTestCount = a.Kv.ContainsKey("tests") ? job.TestCount : inputCount,
                Seed = job.Seed,
                OutDir = auditDir,
                RequiredCoverageTags = job.RequiredCoverageTags.ToList(),
            };
            var auditOptions = new CliAuditOptions
            {
                Problem = prob,
                Config = job.Cfg,
                Settings = st,
                TestDirectory = auditDir,
                ExpectedTestCount = a.Kv.ContainsKey("tests") ? job.TestCount : 0,
                ReferenceSolution = job.SolutionPath,
                ValidatorPath = a.Kv.GetValueOrDefault("validator", ""),
                CheckerPath = a.Kv.GetValueOrDefault("checker", ""),
                CheckerArguments = a.Kv.GetValueOrDefault("checker-args", "{input} {output} {answer}"),
                CheckerTimeoutMs = checkerTimeoutMs,
                ContractSuitePath = a.Kv.GetValueOrDefault("contract-suite", ""),
                CandidateSolution = a.Kv.GetValueOrDefault("compare-solution", ""),
                StatementPath = a.Kv.GetValueOrDefault("statement", ""),
                Seed = job.Seed,
                DifferentialSeed = job.Seed ?? Generator.RandomSeed(),
                GeneratedSpec = auditSpec,
                RequiredCoverageTags = job.RequiredCoverageTags,
            };
            CliAuditReport auditReport = CliReleaseAudit.Run(auditOptions, log);
            if (auditReport.Cancelled)
                return FinishWithJson(a, 1, new { exitCode = 1, cancelled = true, audit = auditReport.Items, warnings = auditReport.WarningCount });
            if (auditReport.HasErrors || (zipMode == ZipMode.Yes && auditReport.WarningCount > 0 && !a.Flags.Contains("allow-audit-warnings")))
            {
                Err("LỖI: không tạo ZIP. Sửa lỗi hoặc dùng --allow-audit-warnings để chấp nhận các cảnh báo đã xem trong AUDIT_REPORT.txt.");
                return FinishWithJson(a, 2, new { exitCode = 2, audit = auditReport.Items, warnings = auditReport.WarningCount, zipPath = (string?)null });
            }
            string? auditZip = null;
            if (zipMode == ZipMode.Yes && !Job.ZipTestFolder(auditDir, st, log, out auditZip))
                return FinishWithJson(a, 2, new { exitCode = 2, audit = auditReport.Items, warnings = auditReport.WarningCount, zipPath = auditZip });
            return FinishWithJson(a, 0, new { exitCode = 0, audit = auditReport.Items, warnings = auditReport.WarningCount, zipPath = auditZip });
        }
        string outDir = a.Kv.TryGetValue("out", out var od) ? od : Path.Combine(st.OutputRoot, prob.Id);
        if (a.Flags.Contains("resume"))
        {
            try { Directory.CreateDirectory(outDir); }
            catch (Exception ex) { Err("LỖI: không chuẩn bị được thư mục tiếp tục: " + ex.Message); return 2; }
        }
        else if (!Job.PrepareOutDir(ref outDir, a.Flags.Contains("force") ? ExistingPolicy.Overwrite : ExistingPolicy.NewDir, log, out string? outDirError))
        {
            Err("LỖI: " + (outDirError ?? "Không thể chuẩn bị thư mục đầu ra."));
            return 2;
        }
        job.OutDir = outDir;
        job.Zip = zipMode;
        job.ZipIncomplete = a.Flags.Contains("zip-incomplete");
        job.ForceRebuild = a.Flags.Contains("rebuild");
        job.ResumeGeneration = a.Flags.Contains("resume");
        if (!auditMode)
        {
            JobResult generatedOnly = Job.Run(job, st, log);
            if (a.Kv.TryGetValue("json-report", out string? jsonPath) && !WriteJsonReport(jsonPath, new
                { exitCode = generatedOnly.ExitCode, status = generatedOnly.Status.ToString(), generatedOnly.Seed, generatedOnly.OutDir, generatedOnly.ZipPath,
                  generatedOnly.InputCount, generatedOnly.Coverage, generatedOnly.Report }, out string? jsonError))
            { Err(jsonError ?? "Không ghi được JSON report."); return 2; }
            return generatedOnly.ExitCode;
        }

        job.Zip = ZipMode.No;
        JobResult generated = Job.Run(job, st, log);
        if (generated.ExitCode >= 2 || generated.Cancelled)
            return FinishWithJson(a, generated.ExitCode, new { exitCode = generated.ExitCode, cancelled = generated.Cancelled,
                status = generated.Status.ToString(), generated.Seed, generated.OutDir, generated.ZipPath, generated.InputCount, generated.Report });
        job.Seed = generated.Seed;
        var generatedAuditOptions = new CliAuditOptions
        {
            Problem = prob,
            Config = job.Cfg,
            Settings = st,
            TestDirectory = outDir,
            ExpectedTestCount = job.TestCount,
            ReferenceSolution = job.SolutionPath,
            ValidatorPath = a.Kv.GetValueOrDefault("validator", authoringPreset?.ValidatorPath ?? ""),
            CheckerPath = a.Kv.GetValueOrDefault("checker", authoringPreset?.CheckerPath ?? ""),
            CheckerArguments = a.Kv.GetValueOrDefault("checker-args", "{input} {output} {answer}"),
            CheckerTimeoutMs = checkerTimeoutMs > 0 ? checkerTimeoutMs : authoringPreset?.CheckerTimeoutMs ?? 0,
            ContractSuitePath = a.Kv.GetValueOrDefault("contract-suite", authoringPreset?.ContractSuitePath ?? ""),
            CandidateSolution = a.Kv.GetValueOrDefault("compare-solution", authoringPreset?.CandidateSolution ?? ""),
            StatementPath = a.Kv.GetValueOrDefault("statement", ""),
            Seed = generated.Seed,
            DifferentialSeed = generated.Seed,
            GeneratedSpec = job,
            RequiredCoverageTags = job.RequiredCoverageTags,
        };
        CliAuditReport generatedAudit = CliReleaseAudit.Run(generatedAuditOptions, log);
        if (generatedAudit.Cancelled)
            return FinishWithJson(a, 1, new { exitCode = 1, cancelled = true, status = generated.Status.ToString(), generated.Seed,
                generated.OutDir, generated.InputCount, generated.Coverage, generated.Report, audit = generatedAudit.Items, warnings = generatedAudit.WarningCount });
        if (generated.ExitCode != 0)
            return FinishWithJson(a, generated.ExitCode, new { exitCode = generated.ExitCode, status = generated.Status.ToString(), generated.Seed,
                generated.OutDir, generated.InputCount, generated.Coverage, generated.Report, audit = generatedAudit.Items, warnings = generatedAudit.WarningCount });
        if (generatedAudit.HasErrors || (zipMode == ZipMode.Yes && generatedAudit.WarningCount > 0 && !a.Flags.Contains("allow-audit-warnings")))
        {
            Err("LỖI: kiểm định chưa được chấp nhận nên không tạo ZIP. Xem AUDIT_REPORT.txt; dùng --allow-audit-warnings nếu đã rà soát các cảnh báo.");
            return FinishWithJson(a, 2, new { exitCode = 2, status = generated.Status.ToString(), generated.Seed, generated.OutDir,
                generated.InputCount, generated.Coverage, generated.Report, audit = generatedAudit.Items, warnings = generatedAudit.WarningCount, zipPath = (string?)null });
        }
        string? finalZipPath = generated.ZipPath;
        if (zipMode == ZipMode.Yes && !Job.ZipTestFolder(outDir, st, log, out finalZipPath))
            return FinishWithJson(a, 2, new { exitCode = 2, status = generated.Status.ToString(), generated.Seed, generated.OutDir,
                generated.InputCount, generated.Coverage, generated.Report, audit = generatedAudit.Items, warnings = generatedAudit.WarningCount, zipPath = finalZipPath });
        return FinishWithJson(a, 0, new { exitCode = 0, status = generated.Status.ToString(), generated.Seed, generated.OutDir,
            zipPath = finalZipPath, generated.InputCount, generated.Coverage, generated.Report, audit = generatedAudit.Items, warnings = generatedAudit.WarningCount });
    }

    private static int RunShrinkCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("input", out string? inputPath))
        {
            Err("LỖI: --shrink cần --input <file.inp>.");
            return 2;
        }
        if (!a.Kv.TryGetValue("solution", out string? solutionPath))
        {
            Err("LỖI: --shrink cần --solution <file lời giải>.");
            return 2;
        }
        if (!File.Exists(inputPath))
        {
            Err("LỖI: không tìm thấy file input: " + inputPath);
            return 2;
        }
        if (!File.Exists(solutionPath))
        {
            Err("LỖI: không tìm thấy lời giải: " + solutionPath);
            return 2;
        }

        string? referencePath = null;
        if (a.Kv.TryGetValue("reference", out string? refPath))
        {
            if (!File.Exists(refPath))
            {
                Err("LỖI: không tìm thấy lời giải tham chiếu: " + refPath);
                return 2;
            }
            referencePath = refPath;
        }

        Problem? problem = null;
        if (a.Kv.TryGetValue("problem", out string? problemId))
        {
            problem = Problems.Find(problemId);
            if (problem == null)
            {
                Err($"LỖI: không có dạng bài '{problemId}'.");
                return 2;
            }
        }
        else
        {
            // Try to auto-detect problem from input format
            string inputText = FileManager.ReadText(inputPath);
            problem = DetectProblemFromInput(inputText);
            if (problem == null)
            {
                Err("LỖI: không xác định được dạng bài từ input. Hãy dùng --problem <dạng>.");
                return 2;
            }
            log.Line($"Tự phát hiện dạng bài: {problem.Id} ({problem.Title})");
        }

        // Build config from CLI parameters (same logic as main generation)
        var cfg = problem.DefaultConfig();
        var explicitKeys = new HashSet<string>();
        var specs = problem.Params.ToDictionary(x => x.Key);
        foreach (var k in a.Order)
        {
            if (GlobalKeys.Contains(k) || k == "shrink" || k == "input" || k == "solution" || k == "reference" || k == "max-trials" || k == "aggressive" || k == "no-ignore-ws") continue;
            if (!specs.TryGetValue(k, out var ps))
            {
                string names = string.Concat(problem.Params.Select(x => " --" + x.Key));
                Err($"LỖI: dạng bài '{problem.Id}' không có tham số --{k}.\n  Các tham số hợp lệ:{names}\n  Xem chi tiết: ojgen --info {problem.Id}");
                return 2;
            }
            string v = a.Kv[k];
            if (ps.Type == ParamType.Text) cfg.SetText(k, v);
            else if (ps.Type == ParamType.Bool)
            {
                string b = v.ToLowerInvariant();
                if (b is "1" or "true" or "yes" or "y") cfg.Set(k, 1);
                else if (b is "0" or "false" or "no" or "n") cfg.Set(k, 0);
                else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
            }
            else
            {
                if (!Util.ParseLL(v, out long x))
                {
                    Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ (hoặc vượt phạm vi long long).");
                    return 2;
                }
                cfg.Set(k, x);
            }
            explicitKeys.Add(k);
        }
        problem.FinalizeCliConfig(cfg, explicitKeys);
        if (Generator.ValidateFullConfig(problem, cfg) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }

        var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
        if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);

        var limits = new RunLimits
        {
            TimeoutMs = st.TimeoutMs,
            MaxOutputBytes = (ulong)st.MaxOutputMB << 20,
            MemoryBytes = (ulong)st.MemoryMB << 20,
        };

        if (a.Kv.TryGetValue("timeout", out string? timeoutText) && int.TryParse(timeoutText, out int timeout))
            limits.TimeoutMs = timeout;
        if (a.Kv.TryGetValue("max-output-mb", out string? maxOutputText) && long.TryParse(maxOutputText, out long maxOutput))
            limits.MaxOutputBytes = (ulong)maxOutput << 20;
        if (a.Kv.TryGetValue("memory-mb", out string? memoryText) && long.TryParse(memoryText, out long memory))
            limits.MemoryBytes = (ulong)memory << 20;

        int maxTrials = 500;
        if (a.Kv.TryGetValue("max-trials", out string? maxTrialsText) && int.TryParse(maxTrialsText, out int parsedTrials))
            maxTrials = Math.Clamp(parsedTrials, 1, 5000);

        bool aggressive = a.Flags.Contains("aggressive");
        bool ignoreWhitespace = !a.Flags.Contains("no-ignore-ws");

        var spec = new ShrinkSpec
        {
            Problem = problem,
            Cfg = cfg,
            InputPath = inputPath,
            SolutionPath = solutionPath,
            ReferencePath = referencePath,
            Limits = limits,
            IgnoreWhitespace = ignoreWhitespace,
            MaxTrials = maxTrials,
            Aggressive = aggressive,
        };

        var result = Shrinker.Run(spec, log);

        if (a.Kv.TryGetValue("json-report", out string? jsonPath))
        {
            if (!WriteJsonReport(jsonPath, new
            {
                exitCode = result.Ok ? 0 : (result.Cancelled ? 1 : 2),
                result.Ok,
                result.Cancelled,
                result.Error,
                result.OriginalSize,
                result.MinimizedSize,
                result.Trials,
                result.SuccessfulReductions,
                result.FinalStatus,
                result.FinalMessage,
                result.TotalTime,
                minimizedPath = Path.ChangeExtension(inputPath, ".min.inp")
            }, out string? jsonError))
            {
                Err(jsonError ?? "Không ghi được JSON report.");
                return 2;
            }
        }

        if (result.Cancelled) return 1;
        if (!result.Ok)
        {
            Err("LỖI: " + result.Error);
            return 2;
        }
        return 0;
    }

    private static int RunStressTestCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --stress-test cần --problem <dạng>.");
            return 2;
        }
        if (!a.Kv.TryGetValue("solution", out string? solutionPath))
        {
            Err("LỖI: --stress-test cần --solution <file lời giải>.");
            return 2;
        }
        if (!File.Exists(solutionPath))
        {
            Err("LỖI: không tìm thấy lời giải: " + solutionPath);
            return 2;
        }

        string? referencePath = null;
        if (a.Kv.TryGetValue("reference", out string? refPath))
        {
            if (!File.Exists(refPath))
            {
                Err("LỖI: không tìm thấy lời giải tham chiếu: " + refPath);
                return 2;
            }
            referencePath = refPath;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        // Build base config from CLI parameters
        var baseConfig = problem.DefaultConfig();
        var parameterRanges = new List<ParameterRange>();
        var explicitKeys = new HashSet<string>();
        var specs = problem.Params.ToDictionary(x => x.Key);

        foreach (var k in a.Order)
        {
            if (GlobalKeys.Contains(k) || k == "stress-test" || k == "problem" || k == "solution" || k == "reference" || k == "tests" || k == "seed" || k == "timeout" || k == "max-output-mb" || k == "memory-mb" || k == "compiler" || k == "cxxflags" || k == "python" || k == "ignore-ws" || k == "no-ignore-ws") continue;
            if (!specs.TryGetValue(k, out var ps))
            {
                string names = string.Concat(problem.Params.Select(x => " --" + x.Key));
                Err($"LỖI: dạng bài '{problem.Id}' không có tham số --{k}.\n  Các tham số hợp lệ:{names}\n  Xem chi tiết: ojgen --info {problem.Id}");
                return 2;
            }
            string v = a.Kv[k];

            // Parse as range: "min,max[,step]" or comma-separated values "v1,v2,v3,..."
            if (ps.Type == ParamType.Int)
            {
                var parts = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                // If more than 3 parts, definitely explicit values (v1,v2,v3,...)
                // If exactly 3 parts, check if it looks like a valid range (step divides range evenly)
                // If 2 parts, treat as min,max range with step=1
                bool isExplicitValues = parts.Length > 3;

                if (!isExplicitValues && parts.Length >= 2)
                {
                    if (long.TryParse(parts[0], out long min) && long.TryParse(parts[1], out long max))
                    {
                        long step = 1;
                        bool validRange = true;
                        if (parts.Length >= 3 && long.TryParse(parts[2], out long parsedStep))
                        {
                            step = parsedStep;
                            // Validate that step makes sense for a range
                            if (step <= 0 || min > max)
                            {
                                // Invalid range parameters - treat as explicit values instead of error
                                validRange = false;
                            }
                            else if ((max - min) % step != 0)
                            {
                                validRange = false; // Likely explicit values like "10,20,30"
                            }
                        }
                        else if (parts.Length == 3)
                        {
                            // 3 parts but 3rd not a valid number - explicit values
                            validRange = false;
                        }

                        if (validRange)
                        {
                            parameterRanges.Add(new ParameterRange { Key = k, Min = min, Max = max, Step = step });
                            explicitKeys.Add(k);
                            continue;
                        }
                    }
                }
                // Try comma-separated explicit values (fallback if range parsing failed or not attempted)
                var values = new List<long>();
                foreach (var part in parts)
                {
                    if (long.TryParse(part, out long val)) values.Add(val);
                }
                if (values.Count > 0)
                {
                    parameterRanges.Add(new ParameterRange { Key = k, Min = 0, Max = 0, Step = 1, Values = values });
                    explicitKeys.Add(k);
                    continue;
                }
                // Single value - set in base config
                if (Util.ParseLL(v, out long singleVal))
                {
                    baseConfig.Set(k, singleVal);
                    explicitKeys.Add(k);
                    continue;
                }
                Err($"LỖI: --{k} = '{v}' không hợp lệ cho stress test (dùng 'min max [step]' hoặc 'v1,v2,v3').");
                return 2;
            }
            else if (ps.Type == ParamType.Bool)
            {
                // Boolean: comma-separated values "0,1" or "true,false"
                var parts = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var values = new List<long>();
                foreach (var part in parts)
                {
                    string b = part.ToLowerInvariant();
                    if (b is "1" or "true" or "yes" or "y") values.Add(1);
                    else if (b is "0" or "false" or "no" or "n") values.Add(0);
                    else
                    {
                        Err($"LỖI: --{k} chỉ nhận 0/1 hoặc true/false.");
                        return 2;
                    }
                }
                if (values.Count > 0)
                {
                    parameterRanges.Add(new ParameterRange { Key = k, Min = 0, Max = 0, Step = 1, Values = values });
                    explicitKeys.Add(k);
                    continue;
                }
            }
            else if (ps.Type == ParamType.Text)
            {
                // Text: comma-separated values
                var parts = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length > 0)
                {
                    parameterRanges.Add(new ParameterRange { Key = k, Min = 0, Max = 0, Step = 1, TextValues = parts.ToList() });
                    explicitKeys.Add(k);
                    continue;
                }
            }
            // Single value for non-range
            if (ps.Type == ParamType.Text) baseConfig.SetText(k, v);
            else if (ps.Type == ParamType.Bool)
            {
                string b = v.ToLowerInvariant();
                if (b is "1" or "true" or "yes" or "y") baseConfig.Set(k, 1);
                else if (b is "0" or "false" or "no" or "n") baseConfig.Set(k, 0);
                else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
            }
            else if (Util.ParseLL(v, out long x)) baseConfig.Set(k, x);
            else { Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ."); return 2; }
            explicitKeys.Add(k);
        }

        problem.FinalizeCliConfig(baseConfig, explicitKeys);
        if (Generator.ValidateFullConfig(problem, baseConfig) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }

        if (parameterRanges.Count == 0)
        {
            Err("LỖI: cần ít nhất một tham số với khoảng giá trị (--param MIN MAX [STEP] hoặc --param v1,v2,v3).");
            return 2;
        }

        int testsPerConfig = 10;
        if (a.Kv.TryGetValue("tests", out var ts) && (!Util.ParseLL(ts, out long parsedTests) || parsedTests < 1 || parsedTests > 1000))
        {
            Err("LỖI: --tests phải là số nguyên trong [1, 1000].");
            return 2;
        }
        else if (Util.ParseLL(ts, out long tt)) testsPerConfig = (int)tt;

        ulong? baseSeed = null;
        if (a.Kv.TryGetValue("seed", out var ss) && Util.ParseULL(ss, out ulong sv)) baseSeed = sv;

        var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
        if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);
        if (!ApplySettingsOverrides(a, st, out string overrideErr)) { Err("LỖI: " + overrideErr); return 2; }

        var limits = new RunLimits
        {
            TimeoutMs = st.TimeoutMs,
            MaxOutputBytes = (ulong)st.MaxOutputMB << 20,
            MemoryBytes = (ulong)st.MemoryMB << 20,
        };

        bool ignoreWhitespace = !a.Flags.Contains("no-ignore-ws") || a.Flags.Contains("ignore-ws");

        var spec = new StressTestSpec
        {
            Problem = problem,
            BaseConfig = baseConfig,
            SolutionPath = solutionPath,
            ReferencePath = referencePath,
            ParameterRanges = parameterRanges,
            TestsPerConfig = testsPerConfig,
            Limits = limits,
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(solutionPath)),
            IgnoreWhitespace = ignoreWhitespace,
            BaseSeed = baseSeed,
        };

        log.Line($"Bắt đầu stress test: {parameterRanges.Count} tham số, {testsPerConfig} test/cấu hình");
        var report = ConfigStressTester.Run(spec, log);

        if (!string.IsNullOrEmpty(report.Error))
        {
            Err("LỖI stress test: " + report.Error);
            return 2;
        }

        Console.Out.WriteLine(report.ToText());

        if (a.Kv.TryGetValue("json-report", out string? jsonPath))
        {
            if (!WriteJsonReport(jsonPath, new
            {
                exitCode = 0,
                report.Ok,
                report.Error,
                report.TotalConfigsTested,
                report.TotalTestsRun,
                report.TotalTime,
                Results = report.Results.Select(r => new
                {
                    ConfigName = r.ConfigName,
                    ConfigValues = r.ConfigValues,
                    TestCount = r.TestCount,
                    OkCount = r.OkCount,
                    TleCount = r.TleCount,
                    MleCount = r.MleCount,
                    ReCount = r.ReCount,
                    WaCount = r.WaCount,
                    PassRate = r.PassRate,
                    MaxTimeMs = r.MaxTimeMs,
                    MedianTimeMs = r.MedianTimeMs,
                    P95TimeMs = r.P95TimeMs,
                    PeakMemoryBytes = r.PeakMemoryBytes,
                    Status = r.Status
                }).ToArray()
            }, out string? jsonError))
            {
                Err(jsonError ?? "Không ghi được JSON report.");
                return 2;
            }
        }

        return report.Ok ? 0 : 1;
    }

    private static Problem? DetectProblemFromInput(string input)
    {
        string normalized = input.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        string[] lines = normalized.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return null;

        string firstLine = lines[0].Trim();
        string[] firstTokens = firstLine.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        // single_n / two_ints: single number or two numbers on first line
        if (firstTokens.Length == 1 && long.TryParse(firstTokens[0], out _))
        {
            if (lines.Length == 1) return Problems.Find("single_n");
            // Could be array, tree, etc. with n on first line
            if (lines.Length == 2) return Problems.Find("array"); // n + values
            if (lines.Length > 2) return Problems.Find("queries"); // n q + array + queries
        }
        if (firstTokens.Length == 2 && firstTokens.All(t => long.TryParse(t, out _)))
        {
            // Could be graph (n m), grid (h w), matrix (n m), two_ints (a b)
            if (lines.Length == 1) return Problems.Find("two_ints");
            // Check if subsequent lines look like edges (pairs)
            if (lines.Length > 1)
            {
                string secondLine = lines[1].Trim();
                string[] secondTokens = secondLine.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (secondTokens.Length >= 2 && secondTokens.All(t => long.TryParse(t, out _)))
                    return Problems.Find("graph"); // edges
                return Problems.Find("grid"); // grid rows
            }
        }

        // Try to detect by format
        if (lines.Length >= 2)
        {
            // Tree: n then parents
            if (lines.Length == 2 && firstTokens.Length == 1 && long.TryParse(firstTokens[0], out long n))
            {
                string[] parents = lines[1].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parents.Length == n - 1 && parents.All(p => long.TryParse(p, out _)))
                    return Problems.Find("tree");
            }
            // String: length then string, or just string
            if (firstTokens.Length == 1 && long.TryParse(firstTokens[0], out long len) && lines.Length == 2)
            {
                if (lines[1].Length == len) return Problems.Find("string");
            }
            if (lines.Length == 1 && firstTokens.Length == 1 && !firstTokens[0].Contains(' '))
                return Problems.Find("string");
        }

        // Default fallback
        return Problems.Find("custom");
    }

    private static int RunSearchCommand(Args a, string searchQuery)
    {
        string query = searchQuery.ToLowerInvariant().Trim();
        if (string.IsNullOrEmpty(query))
        {
            Err("LỖI: --search cần từ khóa tìm kiếm.");
            return 2;
        }

        var allCommands = new List<(string Command, string Category, string Description)>
        {
            // Generation commands
            ("--list", "Sinh test", "Liệt kê các dạng bài (module)"),
            ("--info <dạng>", "Sinh test", "Xem định dạng input và tham số của một dạng bài"),
            ("--problem <dạng>", "Sinh test", "Sinh bộ test với tham số"),
            ("--topic <nguồn:nhãn>", "Sinh test", "Chọn khuôn input từ chủ đề thuật toán"),
            ("--topics", "Sinh test", "Liệt kê chủ đề thuật toán từ các OJ"),
            ("--seed S", "Sinh test", "Seed ngẫu nhiên (cùng seed + cấu hình = cùng bộ test)"),
            ("--tests N", "Sinh test", "Số lượng test (1..10000)"),
            ("--solution FILE", "Sinh test", "Lời giải tạo file .out"),
            ("--out DIR", "Sinh test", "Thư mục chứa test"),
            ("--force", "Sinh test", "Ghi đè bộ test cũ"),
            ("--resume", "Sinh test", "Tiếp tục sinh từ checkpoint"),
            ("--no-zip", "Sinh test", "Không tạo file ZIP"),
            ("--zip-incomplete", "Sinh test", "Tạo ZIP khi có lỗi lời giải"),
            ("--rebuild", "Sinh test", "Biên dịch lại lời giải"),
            ("--timeout MS", "Sinh test", "Thời gian tối đa mỗi test (ms)"),
            ("--max-output-mb M", "Sinh test", "Dung lượng output tối đa (MB)"),
            ("--memory-mb M", "Sinh test", "Giới hạn bộ nhớ lời giải (MB)"),
            ("--compiler PATH", "Sinh test", "Trình biên dịch C++"),
            ("--cxxflags \"...\"", "Sinh test", "Cờ biên dịch"),
            ("--python CMD", "Sinh test", "Lệnh chạy Python"),
            ("--prefix P", "Sinh test", "Tiền tố tên file test"),
            ("--no-compress", "Sinh test", "ZIP chỉ lưu, không nén"),
            ("--settings FILE", "Sinh test", "File cấu hình"),
            ("--profile FILE", "Sinh test", "Hồ sơ .ojproblem.json"),
            ("--plan FILE", "Sinh test", "Kế hoạch nhóm .ojplan.json"),
            ("--coverage-required TAGS", "Sinh test", "Nhãn độ phủ bắt buộc"),
            ("--json-report FILE", "Sinh test", "Ghi kết quả JSON"),
            ("--plugin PATH", "Sinh test", "Nạp plugin generator"),
            ("--<tham số> GIÁ_TRỊ", "Sinh test", "Tham số riêng của dạng bài"),

            // Audit commands
            ("--audit", "Kiểm định", "Kiểm định bộ vừa sinh trước khi tạo ZIP"),
            ("--audit-dir DIR", "Kiểm định", "Kiểm định thư mục test có sẵn"),
            ("--validator FILE", "Kiểm định", "Chạy validator trên input hợp lệ/sai"),
            ("--checker FILE", "Kiểm định", "Chạy checker trên từng test"),
            ("--checker-args TEXT", "Kiểm định", "Mẫu argv: {input} {output} {answer} {test}"),
            ("--checker-timeout MS", "Kiểm định", "Timeout checker (ms)"),
            ("--statement FILE", "Kiểm định", "Bản nháp .ojdraft.json"),
            ("--contract-suite FILE", "Kiểm định", "Ca JSON validator/checker"),
            ("--compare-solution FILE", "Kiểm định", "Đối chiếu với --solution"),
            ("--allow-audit-warnings", "Kiểm định", "Cho phép ZIP khi chỉ còn cảnh báo"),

            // Package commands
            ("--zip-dir DIR", "Đóng gói", "Đóng gói ZIP thư mục test"),
            ("--regen-out DIR", "Đóng gói", "Tạo lại .out cho thư mục test"),
            ("--import-tests SRC --out DST", "Đóng gói", "Nhập test OJ vào thư mục chuẩn"),
            ("--compare-package A --against B", "Đóng gói", "So sánh hai bộ test"),
            ("--export-tests DIR --format F --out ZIP", "Đóng gói", "Xuất test-data interchange"),

            // Workspace commands
            ("--preset-save TÊN --problem P", "Workspace", "Lưu preset ra đề"),
            ("--preset FILE", "Workspace", "Dùng preset đã lưu"),
            ("--preset-list", "Workspace", "Liệt kê preset đã lưu"),
            ("--library DIR", "Workspace", "Tìm/lọc đề theo nhãn"),
            ("--library-search QUERY", "Workspace", "Tìm kiếm trong thư viện"),
            ("--library-tag TAG", "Workspace", "Lọc theo tag"),
            ("--library-clone FILE --out FILE", "Workspace", "Nhân bản project"),
            ("--ci-project FILE", "Workspace", "Kiểm định headless CI"),
            ("--contest FILE", "Workspace", "Kiểm tra workspace nhiều bài"),
            ("--contest-export ZIP", "Workspace", "Gộp package contest"),
            ("--compare-problem A --against B", "Workspace", "So sánh hai bản đề/project"),
            ("--check-resources FILE", "Workspace", "Kiểm tra tài nguyên statement"),
            ("--check-translations FILE", "Workspace", "Kiểm tra bản dịch"),
            ("--format-info", "Workspace", "Thông tin định dạng test-data"),

            // Plugin commands
            ("--plugin-check DLL_OR_DIR", "Plugin", "Kiểm tra plugin/API"),
            ("--plugin PATH", "Plugin", "Nạp plugin generator"),

            // Shrink commands
            ("--shrink --input FILE --solution FILE", "Thu nhỏ", "Thu nhỏ test case giữ nguyên lỗi"),
            ("--reference FILE", "Thu nhỏ", "Lời giải tham chiếu (cho WA)"),
            ("--max-trials N", "Thu nhỏ", "Số lần thử tối đa"),
            ("--aggressive", "Thu nhỏ", "Thu nhỏ mạnh hơn"),
            ("--no-ignore-ws", "Thu nhỏ", "Không bỏ qua khoảng trắng"),

            // Stress test commands
            ("--stress-test --problem P --solution FILE", "Stress test", "Stress test tham số tìm biên độ fail"),
            ("--reference FILE", "Stress test", "Lời giải tham chiếu phát hiện WA"),
            ("--minN 10,100,10", "Stress test", "Khoảng tham số MIN,MAX,STEP"),
            ("--minN 10,50,100", "Stress test", "Giá trị tường minh v1,v2,v3"),

            // Generator commands (new features for problem creators)
            ("--gen-validator --problem P", "Sinh Validator/Checker", "Sinh C++ validator tự động từ dạng bài"),
            ("--gen-checker --problem P --checker-type T", "Sinh Validator/Checker", "Sinh C++ checker tự động (Exact, FloatingPoint, MultiSet, ...)"),
            ("--verify-solutions --problem P --solutions F1,F2", "Sinh Validator/Checker", "Chạy nhiều lời giải, so sánh output tìm bug"),
            ("--gen-template --problem P --language L", "Sinh Template", "Sinh template lời giải mẫu (C++, Python, Java, Kotlin, Pascal, Rust, Go, C#)"),
            ("--deduplicate --problem P --solution FILE", "Deduplication", "Loại bỏ test trùng lặp/đồng dư"),
            ("--estimate-limits --problem P --solution FILE", "Ước lượng Limit", "Ước lượng time/memory limit tự động"),

            // Format conversion commands
            ("--convert-tests SRC --to F --out ZIP", "Định dạng", "Chuyển đổi bộ test giữa các format OJ"),
            ("--detect-format SRC", "Định dạng", "Phát hiện tự động format bộ test"),
            ("--package-info SRC", "Định dạng", "Xem thông tin chi tiết bộ test"),

            // Plugin marketplace commands
            ("--plugin-search <từ khóa>", "Plugin", "Tìm plugin generator trên GitHub"),
            ("--plugin-install <repo|url>", "Plugin", "Cài plugin từ GitHub repository"),
            ("--plugin-update", "Plugin", "Cập nhật tất cả plugin đã cài"),
            ("--plugin-list", "Plugin", "Liệt kê plugin đã cài"),
            ("--plugin-remove <tên>", "Plugin", "Gỡ plugin"),

            // AI-assisted config inference
            ("--infer-config <statement>", "Phân tích", "Phân tích đề bài gợi ý config sinh test"),

            // Utility commands
            ("--search <từ khóa>", "Tiện ích", "Tìm kiếm lệnh/tùy chọn theo từ khóa"),
            ("--completion bash|powershell", "Tiện ích", "Tạo gợi ý lệnh cho shell"),
            ("--selftest", "Tiện ích", "Tự kiểm tra module"),
            ("--help", "Tiện ích", "Hiển thị hướng dẫn"),
            ("--version", "Tiện ích", "Hiển thị phiên bản"),
        };

        var matches = allCommands
            .Where(c => c.Command.ToLowerInvariant().Contains(query) ||
                       c.Category.ToLowerInvariant().Contains(query) ||
                       c.Description.ToLowerInvariant().Contains(query))
            .ToList();

        if (matches.Count == 0)
        {
            Console.Out.WriteLine($"Không tìm thấy lệnh nào liên quan đến: '{searchQuery}'");
            Console.Out.WriteLine("Thử: ojgen --help hoặc ojgen --search <từ khóa khác>");
            return 0;
        }

        var grouped = matches.GroupBy(c => c.Category).OrderBy(g => g.Key);
        Console.Out.WriteLine($"Kết quả tìm kiếm cho '{searchQuery}' ({matches.Count} kết quả):\n");

        foreach (var group in grouped)
        {
            Console.Out.WriteLine($"=== {group.Key} ===");
            foreach (var cmd in group)
            {
                Console.Out.WriteLine($"  {cmd.Command,-45} {cmd.Description}");
            }
            Console.Out.WriteLine();
        }

        return 0;
    }

    private static int RunValidatorGeneratorCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --gen-validator cần --problem <dạng bài>.");
            return 2;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        string? outPath = a.Kv.TryGetValue("out", out var outVal) ? outVal : null;
        string? customName = a.Kv.TryGetValue("checker-name", out var nameVal) ? nameVal : null;

        try
        {
            var config = problem.DefaultConfig();
            string validatorCode = ValidatorGenerator.GenerateValidator(problem, config, customName);

            if (outPath != null)
            {
                string fullPath = Path.GetFullPath(outPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                AtomicFile.WriteAllText(fullPath, validatorCode, new System.Text.UTF8Encoding(false));
                log.Line($"Đã sinh validator: {fullPath}");
            }
            else
            {
                Console.Out.Write(validatorCode);
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new { exitCode = 0, problem = problem.Id, output = outPath ?? "stdout", validator = customName ?? problem.Id + "_validator" }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI sinh validator: " + ex.Message);
            return 2;
        }
    }

    private static int RunCheckerGeneratorCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --gen-checker cần --problem <dạng bài>.");
            return 2;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        if (!a.Kv.TryGetValue("checker-type", out string? checkerTypeStr))
        {
            Err("LỖI: --gen-checker cần --checker-type <loại>. Các loại: Exact, ExactStrict, FloatingPoint, FloatingPointStrict, MultiSet, Permutation, GraphOutput, YesNo, CaseInsensitive, Custom.");
            return 2;
        }

        if (!Enum.TryParse<CheckerType>(checkerTypeStr, true, out var checkerType))
        {
            Err($"LỖI: loại checker không hợp lệ: '{checkerTypeStr}'.");
            return 2;
        }

        var options = new CheckerOptions
        {
            Type = checkerType,
            CheckerName = a.Kv.TryGetValue("checker-name", out var nameVal) ? nameVal : $"{problemId}_checker"
        };

        if (a.Kv.TryGetValue("eps", out string? epsStr) && double.TryParse(epsStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double eps))
            options.Eps = eps;

        if (a.Kv.TryGetValue("relative-eps", out string? relEpsStr))
            options.RelativeEps = relEpsStr.Equals("1", StringComparison.OrdinalIgnoreCase) || relEpsStr.Equals("true", StringComparison.OrdinalIgnoreCase);

        if (checkerType == CheckerType.Custom)
        {
            if (a.Kv.TryGetValue("custom-template", out string? template))
                options.CustomTemplate = template;
        }

        string? outPath = a.Kv.TryGetValue("out", out var outVal) ? outVal : null;

        try
        {
            string checkerCode = CheckerGenerator.GenerateChecker(options, options.CheckerName);

            if (outPath != null)
            {
                string fullPath = Path.GetFullPath(outPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                AtomicFile.WriteAllText(fullPath, checkerCode, new System.Text.UTF8Encoding(false));
                log.Line($"Đã sinh checker: {fullPath}");
            }
            else
            {
                Console.Out.Write(checkerCode);
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new { exitCode = 0, problem = problem.Id, checkerType = checkerType.ToString(), output = outPath ?? "stdout", checkerName = options.CheckerName }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI sinh checker: " + ex.Message);
            return 2;
        }
    }

    private static int RunVerifySolutionsCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("solutions", out string? solutionsStr))
        {
            Err("LỖI: --verify-solutions cần --solutions <file1,file2,file3...> (danh sách cách nhau bằng dấu phẩy).");
            return 2;
        }

        var solutionPaths = solutionsStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (solutionPaths.Count < 2)
        {
            Err("LỖI: cần ít nhất 2 lời giải để so sánh.");
            return 2;
        }

        foreach (var path in solutionPaths)
        {
            if (!File.Exists(path))
            {
                Err($"LỖI: không tìm thấy lời giải: {path}");
                return 2;
            }
        }

        Problem? problem = null;
        Config? config = null;
        int testCount = 100;
        ulong? seed = null;

        if (a.Kv.TryGetValue("problem", out string? problemId))
        {
            problem = Problems.Find(problemId);
            if (problem == null)
            {
                Err($"LỖI: không có dạng bài '{problemId}'.");
                return 2;
            }
            config = problem.DefaultConfig();

            // Apply problem-specific parameters from CLI
            var explicitKeys = new HashSet<string>();
            var specs = problem.Params.ToDictionary(x => x.Key);
            foreach (var k in a.Order)
            {
                if (GlobalKeys.Contains(k) || k == "verify-solutions" || k == "solutions" || k == "problem" || k == "tests" || k == "seed" || k == "reference" || k == "checker-type" || k == "eps" || k == "relative-eps") continue;
                if (!specs.TryGetValue(k, out var ps)) continue;
                string v = a.Kv[k];
                if (ps.Type == ParamType.Text) config.SetText(k, v);
                else if (ps.Type == ParamType.Bool)
                {
                    string b = v.ToLowerInvariant();
                    if (b is "1" or "true" or "yes" or "y") config.Set(k, 1);
                    else if (b is "0" or "false" or "no" or "n") config.Set(k, 0);
                    else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
                }
                else if (Util.ParseLL(v, out long x)) config.Set(k, x);
                else { Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ."); return 2; }
                explicitKeys.Add(k);
            }
            problem.FinalizeCliConfig(config, explicitKeys);
            if (Generator.ValidateFullConfig(problem, config) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }
        }

        if (a.Kv.TryGetValue("tests", out string? ts) && (!Util.ParseLL(ts, out long parsedTests) || parsedTests < 1 || parsedTests > 10000))
        {
            Err("LỖI: --tests phải là số nguyên trong [1, 10000].");
            return 2;
        }
        else if (Util.ParseLL(ts, out long tt)) testCount = (int)tt;

        if (a.Kv.TryGetValue("seed", out string? ss) && Util.ParseULL(ss, out ulong sv)) seed = sv;

        string? referencePath = a.Kv.TryGetValue("reference", out var refPath) ? refPath : null;
        if (referencePath != null && !File.Exists(referencePath))
        {
            Err("LỖI: không tìm thấy lời giải tham chiếu: " + referencePath);
            return 2;
        }

        var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
        if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);
        if (!ApplySettingsOverrides(a, st, out string overrideErr)) { Err("LỖI: " + overrideErr); return 2; }

        bool ignoreWhitespace = !a.Flags.Contains("no-ignore-ws");

        try
        {
            var report = MultiSolutionVerifier.Run(
                problem ?? throw new InvalidDataException("Cần --problem để sinh input test."),
                config ?? throw new InvalidDataException("Cần --problem để có cấu hình bài."),
                solutionPaths,
                st,
                testCount,
                seed,
                log,
                CancellationToken.None,
                ignoreWhitespace,
                referencePath);

            Console.Out.WriteLine(report.ToText());

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = report.Ok ? 0 : (report.Cancelled ? 1 : 1),
                    report.Ok,
                    report.Cancelled,
                    report.Error,
                    report.TestsRun,
                    report.TestsPassed,
                    report.TestsFailed,
                    report.TotalTime,
                    Mismatches = report.Mismatches.Take(50).Select(m => new
                    {
                        m.TestIndex,
                        m.Detail,
                        m.SolutionOutputs
                    }).ToArray(),
                    Solutions = report.Results.Select(r => new
                    {
                        r.SolutionName,
                        r.OkCount,
                        r.TleCount,
                        r.MleCount,
                        r.ReCount,
                        r.WaCount,
                        r.MaxTimeMs,
                        r.PeakMemoryBytes
                    }).ToArray()
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return report.Ok ? 0 : 1;
        }
        catch (Exception ex)
        {
            Err("LỖI verify solutions: " + ex.Message);
            return 2;
        }
    }

    private static int RunTemplateGeneratorCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --gen-template cần --problem <dạng bài>.");
            return 2;
        }

        if (!a.Kv.TryGetValue("language", out string? langStr))
        {
            Err("LỖI: --gen-template cần --language <cpp|python|java|kotlin|pascal|rust|go|csharp>.");
            return 2;
        }

        if (!Enum.TryParse<SolutionLanguage>(langStr, true, out var language))
        {
            Err($"LỖI: ngôn ngữ không hợp lệ: '{langStr}'. Hỗ trợ: cpp, python, java, kotlin, pascal, rust, go, csharp");
            return 2;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        var config = problem.DefaultConfig();
        var explicitKeys = new HashSet<string>();
        var specs = problem.Params.ToDictionary(x => x.Key);
        foreach (var k in a.Order)
        {
            if (GlobalKeys.Contains(k) || k == "gen-template" || k == "problem" || k == "language" || k == "out" || k == "no-fast-io" || k == "no-comments" || k == "interactive") continue;
            if (!specs.TryGetValue(k, out var ps)) continue;
            string v = a.Kv[k];
            if (ps.Type == ParamType.Text) config.SetText(k, v);
            else if (ps.Type == ParamType.Bool)
            {
                string b = v.ToLowerInvariant();
                if (b is "1" or "true" or "yes" or "y") config.Set(k, 1);
                else if (b is "0" or "false" or "no" or "n") config.Set(k, 0);
                else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
            }
            else if (Util.ParseLL(v, out long x)) config.Set(k, x);
            else { Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ."); return 2; }
            explicitKeys.Add(k);
        }
        problem.FinalizeCliConfig(config, explicitKeys);
        if (Generator.ValidateFullConfig(problem, config) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }

        string? outPath = a.Kv.TryGetValue("out", out var outVal) ? outVal : null;
        bool includeFastIO = !a.Flags.Contains("no-fast-io");
        bool includeComments = !a.Flags.Contains("no-comments");
        bool isInteractive = a.Flags.Contains("interactive");

        try
        {
            var options = new TemplateOptions
            {
                Language = language,
                ProblemId = problem.Id,
                ProblemTitle = problem.Title,
                FormatDescription = problem.FormatDescription,
                Params = problem.Params,
                Config = config,
                IncludeFastIO = includeFastIO,
                IncludeComments = includeComments,
                IsInteractive = isInteractive,
            };

            string template = TemplateGenerator.GenerateTemplate(options);

            if (outPath != null)
            {
                string fullPath = Path.GetFullPath(outPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                AtomicFile.WriteAllText(fullPath, template, new System.Text.UTF8Encoding(false));
                log.Line($"Đã sinh template: {fullPath}");
            }
            else
            {
                Console.Out.Write(template);
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new { exitCode = 0, problem = problem.Id, language = language.ToString(), output = outPath ?? "stdout" }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI sinh template: " + ex.Message);
            return 2;
        }
    }

    private static int RunDeduplicateCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --deduplicate cần --problem <dạng bài>.");
            return 2;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        string testDir = a.Kv.TryGetValue("out", out var outVal) ? outVal : Path.Combine(Settings.Load(a.Kv.GetValueOrDefault("settings"), out _).OutputRoot, problem.Id);
        if (!Directory.Exists(testDir))
        {
            Err($"LỖI: không tìm thấy thư mục test: {testDir}");
            return 2;
        }

        string? solutionPath = a.Kv.TryGetValue("solution", out var solVal) ? solVal : null;
        if (solutionPath != null && !File.Exists(solutionPath))
        {
            Err($"LỖI: không tìm thấy lời giải: {solutionPath}");
            return 2;
        }

        bool dryRun = a.Flags.Contains("dry-run");
        bool keepSmallest = !a.Flags.Contains("no-keep-smallest");
        bool checkSemantic = !a.Flags.Contains("no-semantic");

        try
        {
            var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
            if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);

            var options = new DeduplicationOptions
            {
                TestDirectory = testDir,
                SolutionPath = solutionPath,
                Settings = st,
                Log = log,
                CheckSemantic = checkSemantic && solutionPath != null,
                DryRun = dryRun,
                KeepSmallest = keepSmallest,
            };

            var result = TestDeduplicator.Run(options);

            Console.Out.WriteLine(result.ToText());

            if (result.Error != null)
            {
                Err("LỖI: " + result.Error);
                return 2;
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    result.OriginalCount,
                    result.UniqueCount,
                    result.DuplicateCount,
                    result.RedundantCount,
                    result.ReductionRatio,
                    result.OriginalSizeBytes,
                    result.UniqueSizeBytes,
                    result.SizeReductionRatio,
                    DuplicateGroups = result.DuplicateGroups.Select(g => new { g.Hash, g.Count, g.TotalSize, g.Files, g.Representative }).ToArray(),
                    RedundantGroups = result.RedundantGroups.Select(g => new { g.OutputPattern, g.Count, g.Files }).ToArray(),
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI deduplication: " + ex.Message);
            return 2;
        }
    }

    private static int RunEstimateLimitsCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --estimate-limits cần --problem <dạng bài>.");
            return 2;
        }

        if (!a.Kv.TryGetValue("solution", out string? solutionPath))
        {
            Err("LỖI: --estimate-limits cần --solution <file lời giải>.");
            return 2;
        }

        if (!File.Exists(solutionPath))
        {
            Err($"LỖI: không tìm thấy lời giải: {solutionPath}");
            return 2;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        var config = problem.DefaultConfig();
        var explicitKeys = new HashSet<string>();
        var specs = problem.Params.ToDictionary(x => x.Key);
        foreach (var k in a.Order)
        {
            if (GlobalKeys.Contains(k) || k == "estimate-limits" || k == "problem" || k == "solution" || k == "tests" || k == "time-safety" || k == "memory-safety" || k == "scale-min" || k == "scale-max" || k == "scale-steps" || k == "timeout" || k == "memory-mb") continue;
            if (!specs.TryGetValue(k, out var ps)) continue;
            string v = a.Kv[k];
            if (ps.Type == ParamType.Text) config.SetText(k, v);
            else if (ps.Type == ParamType.Bool)
            {
                string b = v.ToLowerInvariant();
                if (b is "1" or "true" or "yes" or "y") config.Set(k, 1);
                else if (b is "0" or "false" or "no" or "n") config.Set(k, 0);
                else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
            }
            else if (Util.ParseLL(v, out long x)) config.Set(k, x);
            else { Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ."); return 2; }
            explicitKeys.Add(k);
        }
        problem.FinalizeCliConfig(config, explicitKeys);
        if (Generator.ValidateFullConfig(problem, config) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }

        int testsPerConfig = 10;
        if (a.Kv.TryGetValue("tests", out string? ts))
        {
            if (!Util.ParseLL(ts, out long parsedTests) || parsedTests < 1 || parsedTests > 100)
            {
                Err("LỖI: --tests phải là số nguyên trong [1, 100].");
                return 2;
            }
            testsPerConfig = (int)parsedTests;
        }

        double timeSafety = 5.0;
        if (a.Kv.TryGetValue("time-safety", out string? tsStr) && double.TryParse(tsStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double tsVal))
            timeSafety = tsVal;

        double memorySafety = 2.0;
        if (a.Kv.TryGetValue("memory-safety", out string? msStr) && double.TryParse(msStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double msVal))
            memorySafety = msVal;

        int scaleMin = 1;
        if (a.Kv.TryGetValue("scale-min", out string? sminStr) && int.TryParse(sminStr, out int smin))
            scaleMin = smin;

        int scaleMax = 10;
        if (a.Kv.TryGetValue("scale-max", out string? smaxStr) && int.TryParse(smaxStr, out int smax))
            scaleMax = smax;

        int scaleSteps = 5;
        if (a.Kv.TryGetValue("scale-steps", out string? sstepsStr) && int.TryParse(sstepsStr, out int ssteps))
            scaleSteps = ssteps;

        try
        {
            var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
            if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);
            if (!ApplySettingsOverrides(a, st, out string overrideErr)) { Err("LỖI: " + overrideErr); return 2; }

            var options = new LimitEstimatorOptions
            {
                Problem = problem,
                BaseConfig = config,
                SolutionPath = solutionPath,
                Settings = st,
                Log = log,
                TestsPerConfig = testsPerConfig,
                MinScaleFactor = scaleMin,
                MaxScaleFactor = scaleMax,
                ScaleSteps = scaleSteps,
                TimeSafetyFactor = timeSafety,
                MemorySafetyFactor = memorySafety,
            };

            var result = LimitEstimator.Run(options);

            Console.Out.WriteLine(result.ToText());

            if (!result.Ok)
            {
                Err("LỖI: " + result.Error);
                return 2;
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    result.Ok,
                    result.Error,
                    result.TotalTime,
                    result.ConfigsTested,
                    result.TestsPerConfig,
                    Points = result.Points.Select(p => new
                    {
                        p.ConfigName,
                        p.NRange,
                        p.AvgTimeMs,
                        p.MaxTimeMs,
                        p.P95TimeMs,
                        p.AvgMemoryBytes,
                        p.PeakMemoryBytes,
                        p.OkCount,
                        p.TleCount,
                        p.MleCount,
                        p.ReCount
                    }).ToArray(),
                    Recommendation = result.Recommendation != null ? new
                    {
                        result.Recommendation.RecommendedTimeLimitMs,
                        result.Recommendation.RecommendedMemoryBytes,
                        result.Recommendation.TimeSafetyFactor,
                        result.Recommendation.MemorySafetyFactor,
                        result.Recommendation.DetectedComplexity,
                        result.Recommendation.Confidence,
                        result.Recommendation.Rationale
                    } : null
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI estimate limits: " + ex.Message);
            return 2;
        }
    }

    private static int RunGenExamplesCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("problem", out string? problemId))
        {
            Err("LỖI: --gen-examples cần --problem <dạng bài>.");
            return 2;
        }

        var problem = Problems.Find(problemId);
        if (problem == null)
        {
            Err($"LỖI: không có dạng bài '{problemId}'.");
            return 2;
        }

        var config = problem.DefaultConfig();
        var explicitKeys = new HashSet<string>();
        var specs = problem.Params.ToDictionary(x => x.Key);
        foreach (var k in a.Order)
        {
            if (GlobalKeys.Contains(k) || k == "gen-examples" || k == "problem" || k == "count" || k == "seed" || k == "solution" || k == "format" || k == "out" || k == "no-output" || k == "no-explanation") continue;
            if (!specs.TryGetValue(k, out var ps)) continue;
            string v = a.Kv[k];
            if (ps.Type == ParamType.Text) config.SetText(k, v);
            else if (ps.Type == ParamType.Bool)
            {
                string b = v.ToLowerInvariant();
                if (b is "1" or "true" or "yes" or "y") config.Set(k, 1);
                else if (b is "0" or "false" or "no" or "n") config.Set(k, 0);
                else { Err($"LỖI: --{k} chỉ nhận 0 hoặc 1."); return 2; }
            }
            else if (Util.ParseLL(v, out long x)) config.Set(k, x);
            else { Err($"LỖI: --{k} = '{v}' không phải số nguyên hợp lệ."); return 2; }
            explicitKeys.Add(k);
        }
        problem.FinalizeCliConfig(config, explicitKeys);
        if (Generator.ValidateFullConfig(problem, config) is { } ce) { Err("LỖI cấu hình: " + ce); return 2; }

        int exampleCount = 3;
        if (a.Kv.TryGetValue("count", out string? countStr))
        {
            if (!int.TryParse(countStr, out exampleCount) || exampleCount < 1 || exampleCount > 10)
            {
                Err("LỖI: --count phải là số nguyên trong [1, 10].");
                return 2;
            }
        }

        ulong? seed = null;
        if (a.Kv.TryGetValue("seed", out string? seedStr) && Util.ParseULL(seedStr, out ulong parsedSeed))
        {
            seed = parsedSeed;
        }

        string? solutionPath = a.Kv.TryGetValue("solution", out var solVal) ? solVal : null;
        if (solutionPath != null && !File.Exists(solutionPath))
        {
            Err($"LỖI: không tìm thấy lời giải: {solutionPath}");
            return 2;
        }

        ExampleOutputFormat outputFormat = ExampleOutputFormat.Markdown;
        if (a.Kv.TryGetValue("format", out string? formatStr))
        {
            if (!Enum.TryParse<ExampleOutputFormat>(formatStr, true, out outputFormat))
            {
                Err($"LỖI: định dạng không hợp lệ: '{formatStr}'. Hỗ trợ: md, txt, tex, html");
                return 2;
            }
        }

        string? outPath = a.Kv.TryGetValue("out", out var outVal) ? outVal : null;
        bool includeOutput = !a.Flags.Contains("no-output");
        bool includeExplanation = !a.Flags.Contains("no-explanation");

        try
        {
            var st = Settings.Load(a.Kv.GetValueOrDefault("settings"), out string? warn);
            if (!string.IsNullOrEmpty(warn)) Console.Out.WriteLine(warn);

            var options = new ExampleGenerationOptions
            {
                Problem = problem,
                Config = config,
                ExampleCount = exampleCount,
                Seed = seed ?? 0,
                OutputFormat = outputFormat,
                IncludeOutput = includeOutput,
                IncludeExplanation = includeExplanation,
                SolutionPath = solutionPath,
                Settings = st,
                Log = log,
            };

            var result = ExampleGenerator.Run(options);

            if (outPath != null)
            {
                string fullPath = Path.GetFullPath(outPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                AtomicFile.WriteAllText(fullPath, result.FormattedOutput, new System.Text.UTF8Encoding(false));
                log.Line($"Đã ghi ví dụ vào: {fullPath}");
            }
            else
            {
                Console.Out.Write(result.FormattedOutput);
            }

            if (!result.Ok)
            {
                Err("LỖI: " + result.Error);
                return 2;
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    result.Ok,
                    result.Error,
                    result.Elapsed,
                    ExampleCount = result.Examples.Count,
                    OutputFormat = outputFormat.ToString(),
                    Examples = result.Examples.Select(e => new
                    {
                        e.Index,
                        e.Name,
                        e.Tags,
                        e.Input,
                        e.Output,
                        e.Explanation
                    }).ToArray()
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI sinh ví dụ: " + ex.Message);
            return 2;
        }
    }

    private static int RunConvertTestsCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("convert-tests", out string? source))
        {
            Err("LỖI: --convert-tests cần đường dẫn nguồn.");
            return 2;
        }
        if (!a.Kv.TryGetValue("to", out string? targetFormat))
        {
            Err("LỖI: --convert-tests cần --to <định dạng đích>.");
            return 2;
        }
        if (!a.Kv.TryGetValue("out", out string? outputPath))
        {
            Err("LỖI: --convert-tests cần --out <file.zip>.");
            return 2;
        }

        string? sourceFormat = a.Kv.TryGetValue("from", out var fromVal) ? fromVal : null;
        bool includeMetadata = a.Flags.Contains("include-metadata");

        if (!TestPackageTools.SupportedExportFormats.Contains(targetFormat.ToLowerInvariant()))
        {
            Err($"LỖI: định dạng đích không được hỗ trợ. Hỗ trợ: {string.Join(", ", TestPackageTools.SupportedExportFormats)}");
            return 2;
        }

        try
        {
            var result = TestPackageTools.ConvertFormat(source, outputPath, targetFormat, sourceFormat, includeMetadata);
            Console.Out.WriteLine($"Đã chuyển đổi {result.TestCount} test từ {sourceFormat ?? "auto"} sang {result.Format}: {result.ArchivePath}");

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    source = Path.GetFullPath(source),
                    sourceFormat = sourceFormat ?? "auto-detected",
                    targetFormat = result.Format,
                    testCount = result.TestCount,
                    output = result.ArchivePath
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI chuyển đổi: " + ex.Message);
            return 2;
        }
    }

    private static int RunDetectFormatCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("detect-format", out string? path))
        {
            Err("LỖI: --detect-format cần đường dẫn thư mục hoặc file ZIP.");
            return 2;
        }

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            Err($"LỖI: không tìm thấy: {path}");
            return 2;
        }

        try
        {
            var detected = TestPackageTools.DetectFormat(path);
            Console.Out.WriteLine($"Format: {detected.DisplayName} ({detected.FormatId})");
            Console.Out.WriteLine($"Mô tả: {detected.Description}");
            Console.Out.WriteLine($"Là ZIP: {detected.IsZip}");
            Console.Out.WriteLine("Cấu trúc:");
            foreach (var hint in detected.StructureHints)
                Console.Out.WriteLine($"  {hint.Key}: {hint.Value}");

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    path = Path.GetFullPath(path),
                    formatId = detected.FormatId,
                    displayName = detected.DisplayName,
                    description = detected.Description,
                    isZip = detected.IsZip,
                    structureHints = detected.StructureHints
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI phát hiện format: " + ex.Message);
            return 2;
        }
    }

    private static int RunPackageInfoCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("package-info", out string? path))
        {
            Err("LỖI: --package-info cần đường dẫn thư mục hoặc file ZIP.");
            return 2;
        }

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            Err($"LỖI: không tìm thấy: {path}");
            return 2;
        }

        try
        {
            string info = TestPackageTools.GetPackageInfo(path);
            Console.Out.Write(info);

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                // Parse info for JSON
                var detected = TestPackageTools.DetectFormat(path);
                var items = TestPackageTools.ListTests(Path.GetFullPath(path));
                var inputs = items.Where(p => p.Key.EndsWith(".inp", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p => p.Key, FileManager.NaturalComparer).ToList();

                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    path = Path.GetFullPath(path),
                    formatId = detected.FormatId,
                    displayName = detected.DisplayName,
                    description = detected.Description,
                    isZip = detected.IsZip,
                    inputCount = inputs.Count,
                    outputCount = items.Count(p => p.Key.EndsWith(".out", StringComparison.OrdinalIgnoreCase)),
                    totalSizeBytes = inputs.Sum(i => new FileInfo(i.Value.StartsWith("zip:") ? i.Value[4..].Split('|')[0] : i.Value).Length)
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI đọc thông tin package: " + ex.Message);
            return 2;
        }
    }

    private static int RunPluginSearchCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("plugin-search", out string? query))
        {
            Err("LỖI: --plugin-search cần từ khóa tìm kiếm.");
            return 2;
        }

        // This would typically search GitHub API for OjGen plugins
        // For now, provide a helpful message with search URLs
        Console.Out.WriteLine($"Tìm kiếm plugin cho: '{query}'");
        Console.Out.WriteLine();
        Console.Out.WriteLine("Để tìm plugin OjGen, bạn có thể:");
        Console.Out.WriteLine($"  1. Tìm trên GitHub: https://github.com/search?q=ojgen+plugin+{Uri.EscapeDataString(query)}&type=repositories");
        Console.Out.WriteLine($"  2. Tìm trên NuGet: https://www.nuget.org/packages?q=OjGen.Plugin.{Uri.EscapeDataString(query)}");
        Console.Out.WriteLine();
        Console.Out.WriteLine("Sau khi tìm thấy repository/plugin, cài đặt bằng:");
        Console.Out.WriteLine("  ojgen --plugin-install <owner/repo>[@tag]");
        Console.Out.WriteLine("  hoặc");
        Console.Out.WriteLine("  ojgen --plugin-install <url_to_dll_or_zip>");

        if (a.Kv.TryGetValue("json-report", out string? jsonPath))
        {
            if (!WriteJsonReport(jsonPath, new
            {
                exitCode = 0,
                query = query,
                message = "Use GitHub search URL to find plugins"
            }, out string? jsonError))
            {
                Err(jsonError ?? "Không ghi được JSON report.");
                return 2;
            }
        }
        return 0;
    }

    private static int RunPluginInstallCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("plugin-install", out string? source))
        {
            Err("LỖI: --plugin-install cần repository (owner/repo[@tag]) hoặc URL đến DLL/ZIP.");
            return 2;
        }

        string pluginDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OjGen", "Plugins");
        Directory.CreateDirectory(pluginDir);

        try
        {
            // If it's a GitHub repo (owner/repo or owner/repo@tag)
            if (source.Contains('/') && !source.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !source.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && !source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                // This would require git and dotnet CLI to clone and build
                Console.Out.WriteLine($"Cài đặt từ GitHub: {source}");
                Console.Out.WriteLine("Tính năng này yêu cầu git và .NET SDK được cài đặt.");
                Console.Out.WriteLine("Hiện tại, hãy tải thủ công file .dll hoặc .zip và dùng:");
                Console.Out.WriteLine($"  ojgen --plugin-install <đường_dẫn_đến_file.dll_hoặc.zip>");
                return 0;
            }
            else if (source.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                // Download from URL
                Console.Out.WriteLine($"Tải từ URL: {source}");
                using var http = new HttpClient();
                var bytes = http.GetByteArrayAsync(source).GetAwaiter().GetResult();
                string fileName = Path.GetFileName(new Uri(source).LocalPath);
                if (string.IsNullOrEmpty(fileName) || (!fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && !fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                    fileName = "plugin.zip";
                string destPath = Path.Combine(pluginDir, fileName);
                File.WriteAllBytes(destPath, bytes);
                Console.Out.WriteLine($"Đã tải về: {destPath}");

                if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    string extractDir = Path.Combine(pluginDir, Path.GetFileNameWithoutExtension(fileName));
                    if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true);
                    ZipFile.ExtractToDirectory(destPath, extractDir);
                    Console.Out.WriteLine($"Đã giải nén đến: {extractDir}");
                }
            }
            else if (File.Exists(source))
            {
                // Copy local file
                string fileName = Path.GetFileName(source);
                string destPath = Path.Combine(pluginDir, fileName);
                File.Copy(source, destPath, true);
                Console.Out.WriteLine($"Đã sao chép plugin: {destPath}");

                if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    string extractDir = Path.Combine(pluginDir, Path.GetFileNameWithoutExtension(fileName));
                    if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true);
                    ZipFile.ExtractToDirectory(destPath, extractDir);
                    Console.Out.WriteLine($"Đã giải nén đến: {extractDir}");
                }
            }
            else
            {
                Err($"LỖI: không tìm thấy file hoặc URL không hợp lệ: {source}");
                return 2;
            }

            // Verify plugin can be loaded
            Console.Out.WriteLine("Kiểm tra plugin...");
            var messages = ProblemPluginLoader.LoadFrom(pluginDir);
            foreach (string msg in messages) Console.Out.WriteLine("  " + msg);

            bool failed = messages.Any(m => m.StartsWith("Không nạp", StringComparison.OrdinalIgnoreCase) ||
                m.StartsWith("Không tìm thấy plugin", StringComparison.OrdinalIgnoreCase) ||
                m.Contains("ID dạng bài rỗng hoặc trùng", StringComparison.OrdinalIgnoreCase));

            if (failed)
            {
                Console.Out.WriteLine("CẢNH BÁO: Plugin có thể không tương thích. Kiểm tra lại.");
                return 1;
            }

            Console.Out.WriteLine("Plugin đã được cài đặt và kiểm tra thành công!");
            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI cài đặt plugin: " + ex.Message);
            return 2;
        }
    }

    private static int RunPluginUpdateCommand(Args a, IJobLog log)
    {
        string pluginDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OjGen", "Plugins");
        if (!Directory.Exists(pluginDir))
        {
            Console.Out.WriteLine("Chưa có plugin nào được cài đặt.");
            return 0;
        }

        Console.Out.WriteLine("Cập nhật plugin... (tính năng này sẽ được cải tiến trong phiên bản sau)");
        Console.Out.WriteLine("Hiện tại, hãy cài lại plugin mới nhất bằng --plugin-install");

        if (a.Kv.TryGetValue("json-report", out string? jsonPath))
        {
            if (!WriteJsonReport(jsonPath, new
            {
                exitCode = 0,
                message = "Manual update required - use --plugin-install with latest version"
            }, out string? jsonError))
            {
                Err(jsonError ?? "Không ghi được JSON report.");
                return 2;
            }
        }
        return 0;
    }

    private static int RunPluginListCommand(Args a, IJobLog log)
    {
        string pluginDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OjGen", "Plugins");
        if (!Directory.Exists(pluginDir))
        {
            Console.Out.WriteLine("Chưa có plugin nào được cài đặt.");
            return 0;
        }

        var dllFiles = Directory.EnumerateFiles(pluginDir, "*.dll", SearchOption.AllDirectories).ToList();
        var zipFiles = Directory.EnumerateFiles(pluginDir, "*.zip", SearchOption.AllDirectories).ToList();

        if (dllFiles.Count == 0 && zipFiles.Count == 0)
        {
            Console.Out.WriteLine("Chưa có plugin nào được cài đặt.");
            return 0;
        }

        Console.Out.WriteLine("Plugin đã cài đặt:");
        foreach (var file in dllFiles)
        {
            string relPath = Path.GetRelativePath(pluginDir, file);
            Console.Out.WriteLine($"  DLL: {relPath}");
        }
        foreach (var file in zipFiles)
        {
            string relPath = Path.GetRelativePath(pluginDir, file);
            Console.Out.WriteLine($"  ZIP: {relPath}");
        }

        if (a.Kv.TryGetValue("json-report", out string? jsonPath))
        {
            if (!WriteJsonReport(jsonPath, new
            {
                exitCode = 0,
                plugins = dllFiles.Select(f => new { type = "dll", path = Path.GetRelativePath(pluginDir, f) })
                    .Concat(zipFiles.Select(f => new { type = "zip", path = Path.GetRelativePath(pluginDir, f) })).ToArray()
            }, out string? jsonError))
            {
                Err(jsonError ?? "Không ghi được JSON report.");
                return 2;
            }
        }
        return 0;
    }

    private static int RunPluginRemoveCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("plugin-remove", out string? name))
        {
            Err("LỖI: --plugin-remove cần tên plugin (tên file DLL hoặc thư mục).");
            return 2;
        }

        string pluginDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OjGen", "Plugins");
        if (!Directory.Exists(pluginDir))
        {
            Err("Không tìm thấy thư mục plugin.");
            return 2;
        }

        bool found = false;
        // Try to find DLL
        string dllPath = Path.Combine(pluginDir, name);
        if (!dllPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) dllPath += ".dll";
        if (File.Exists(dllPath))
        {
            File.Delete(dllPath);
            found = true;
            Console.Out.WriteLine($"Đã xóa: {dllPath}");
        }

        // Try to find ZIP
        string zipPath = Path.Combine(pluginDir, name);
        if (!zipPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) zipPath += ".zip";
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
            found = true;
            Console.Out.WriteLine($"Đã xóa: {zipPath}");
        }

        // Try to find extracted directory
        string dirPath = Path.Combine(pluginDir, name);
        if (Directory.Exists(dirPath))
        {
            Directory.Delete(dirPath, true);
            found = true;
            Console.Out.WriteLine($"Đã xóa thư mục: {dirPath}");
        }

        if (!found)
        {
            Err($"Không tìm thấy plugin: {name}");
            return 2;
        }

        Console.Out.WriteLine("Đã gỡ plugin thành công.");
        return 0;
    }

    private static int RunInferConfigCommand(Args a, IJobLog log)
    {
        if (!a.Kv.TryGetValue("infer-config", out string? statementPath))
        {
            Err("LỖI: --infer-config cần đường dẫn file statement (.ojdraft.json, .md, .tex).");
            return 2;
        }

        if (!File.Exists(statementPath))
        {
            Err($"LỖI: không tìm thấy file: {statementPath}");
            return 2;
        }

        try
        {
            string ext = Path.GetExtension(statementPath).ToLowerInvariant();
            string content = File.ReadAllText(statementPath);
            var inference = InferConfigFromStatement(content, ext);

            Console.Out.WriteLine("=== PHÂN TÍCH ĐỀ BÀI GỢI Ý CẤU HÌNH ===");
            Console.Out.WriteLine();

            if (inference.ProblemType != null)
                Console.Out.WriteLine($"Loại bài gợi ý: {inference.ProblemType}");
            if (inference.RecommendedProblemId != null)
                Console.Out.WriteLine($"Khuôn input gợi ý: --problem {inference.RecommendedProblemId}");
            Console.Out.WriteLine();

            Console.Out.WriteLine("Tham số gợi ý:");
            foreach (var param in inference.Parameters)
            {
                Console.Out.WriteLine($"  --{param.Key} {param.Value}");
            }

            if (inference.Constraints.Count > 0)
            {
                Console.Out.WriteLine();
                Console.Out.WriteLine("Ràng buộc phát hiện được:");
                foreach (var c in inference.Constraints)
                    Console.Out.WriteLine($"  - {c}");
            }

            if (inference.SuggestedCoverageTags.Count > 0)
            {
                Console.Out.WriteLine();
                Console.Out.WriteLine("Nhãn độ phủ gợi ý (--coverage-required):");
                Console.Out.WriteLine($"  {string.Join(", ", inference.SuggestedCoverageTags)}");
            }

            if (inference.Warnings.Count > 0)
            {
                Console.Out.WriteLine();
                Console.Out.WriteLine("Cảnh báo:");
                foreach (var w in inference.Warnings)
                    Console.Out.WriteLine($"  ! {w}");
            }

            if (a.Kv.TryGetValue("json-report", out string? jsonPath))
            {
                if (!WriteJsonReport(jsonPath, new
                {
                    exitCode = 0,
                    problemType = inference.ProblemType,
                    recommendedProblemId = inference.RecommendedProblemId,
                    parameters = inference.Parameters,
                    constraints = inference.Constraints,
                    suggestedCoverageTags = inference.SuggestedCoverageTags,
                    warnings = inference.Warnings
                }, out string? jsonError))
                {
                    Err(jsonError ?? "Không ghi được JSON report.");
                    return 2;
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            Err("LỖI phân tích đề bài: " + ex.Message);
            return 2;
        }
    }

    private sealed class ConfigInferenceResult
    {
        public string? ProblemType { get; set; }
        public string? RecommendedProblemId { get; set; }
        public Dictionary<string, string> Parameters { get; set; } = new();
        public List<string> Constraints { get; set; } = new();
        public List<string> SuggestedCoverageTags { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    private static ConfigInferenceResult InferConfigFromStatement(string content, string extension)
    {
        var result = new ConfigInferenceResult();

        // Normalize content
        string normalized = content.Replace("\r\n", "\n").Replace('\r', '\n');

        // Parse based on file type
        if (extension == ".ojdraft.json" || extension == ".json")
        {
            return InferFromOjDraftJson(content);
        }
        else if (extension == ".md" || extension == ".markdown")
        {
            return InferFromMarkdown(normalized);
        }
        else if (extension == ".tex" || extension == ".latex")
        {
            return InferFromLatex(normalized);
        }
        else
        {
            // Try to parse as JSON first, then markdown
            try
            {
                using var doc = JsonDocument.Parse(content);
                return InferFromOjDraftJson(content);
            }
            catch
            {
                return InferFromMarkdown(normalized);
            }
        }
    }

    private static ConfigInferenceResult InferFromOjDraftJson(string content)
    {
        var result = new ConfigInferenceResult();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        // Extract fields
        string name = root.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "";
        string description = root.TryGetProperty("Description", out var d) ? d.GetString() ?? "" : "";
        string input = root.TryGetProperty("Input", out var inp) ? inp.GetString() ?? "" : "";
        string output = root.TryGetProperty("Output", out var outp) ? outp.GetString() ?? "" : "";
        string constraints = root.TryGetProperty("Constraints", out var c) ? c.GetString() ?? "" : "";
        string examples = root.TryGetProperty("Examples", out var e) ? e.GetString() ?? "" : "";

        // Try to get time/memory limits
        if (root.TryGetProperty("TimeLimitMs", out var tl) && tl.ValueKind == JsonValueKind.Number)
            result.Parameters["timeout"] = tl.GetInt32().ToString();
        if (root.TryGetProperty("MemoryLimitMb", out var ml) && ml.ValueKind == JsonValueKind.Number)
            result.Parameters["memory-mb"] = ml.GetInt32().ToString();

        // Analyze constraints for N, values, etc.
        string allText = string.Join(" ", name, description, input, output, constraints, examples);
        AnalyzeConstraints(allText, result);

        // Detect problem type from input/output format
        DetectProblemType(input, output, result);

        return result;
    }

    private static ConfigInferenceResult InferFromMarkdown(string content)
    {
        var result = new ConfigInferenceResult();

        // Extract sections from markdown
        var sections = ExtractMarkdownSections(content);
        string allText = string.Join(" ", sections.Values);

        // Look for time/memory limits
        var timeMatch = Regex.Match(allText, @"(time limit|thời gian)\s*[:\-]?\s*(\d+(?:\.\d+)?)\s*(ms|s|giây)", RegexOptions.IgnoreCase);
        if (timeMatch.Success)
        {
            double val = double.Parse(timeMatch.Groups[2].Value);
            string unit = timeMatch.Groups[3].Value.ToLowerInvariant();
            int ms = unit.StartsWith("s") || unit.StartsWith("g") ? (int)(val * 1000) : (int)val;
            result.Parameters["timeout"] = ms.ToString();
        }

        var memMatch = Regex.Match(allText, @"(memory limit|bộ nhớ|memory)\s*[:\-]?\s*(\d+(?:\.\d+)?)\s*(mb|gb|kb)", RegexOptions.IgnoreCase);
        if (memMatch.Success)
        {
            double val = double.Parse(memMatch.Groups[2].Value);
            string unit = memMatch.Groups[3].Value.ToLowerInvariant();
            int mb = unit == "gb" ? (int)(val * 1024) : unit == "kb" ? (int)(val / 1024) : (int)val;
            result.Parameters["memory-mb"] = mb.ToString();
        }

        AnalyzeConstraints(allText, result);
        DetectProblemType(sections.GetValueOrDefault("Input", ""), sections.GetValueOrDefault("Output", ""), result);

        return result;
    }

    private static ConfigInferenceResult InferFromLatex(string content)
    {
        var result = new ConfigInferenceResult();

        // Extract text from LaTeX (remove commands, keep content)
        string text = Regex.Replace(content, @"\\[a-zA-Z]+\*?(?:\[[^\]]*\])?(?:\{[^}]*\})*", " ");
        text = Regex.Replace(text, @"\$[^$]*\$", " "); // Remove math
        text = Regex.Replace(text, @"\\begin\{.*?\}.*?\\end\{.*?\}", " ", RegexOptions.Singleline);

        // Look for limits
        var timeMatch = Regex.Match(text, @"(time limit|thời gian)\s*[:\-]?\s*(\d+(?:\.\d+)?)\s*(ms|s)", RegexOptions.IgnoreCase);
        if (timeMatch.Success)
        {
            double val = double.Parse(timeMatch.Groups[2].Value);
            string unit = timeMatch.Groups[3].Value.ToLowerInvariant();
            int ms = unit == "s" ? (int)(val * 1000) : (int)val;
            result.Parameters["timeout"] = ms.ToString();
        }

        var memMatch = Regex.Match(text, @"(memory limit|bộ nhớ)\s*[:\-]?\s*(\d+(?:\.\d+)?)\s*(MB|GB|KB)", RegexOptions.IgnoreCase);
        if (memMatch.Success)
        {
            double val = double.Parse(memMatch.Groups[2].Value);
            string unit = memMatch.Groups[3].Value.ToUpperInvariant();
            int mb = unit == "GB" ? (int)(val * 1024) : unit == "KB" ? (int)(val / 1024) : (int)val;
            result.Parameters["memory-mb"] = mb.ToString();
        }

        AnalyzeConstraints(text, result);

        // Try to find input/output format in LaTeX
        var inputMatch = Regex.Match(text, @"\\section\{Input\}.*?(?=\\section|\\end\{document\}|$)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var outputMatch = Regex.Match(text, @"\\section\{Output\}.*?(?=\\section|\\end\{document\}|$)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        DetectProblemType(inputMatch.Value, outputMatch.Value, result);

        return result;
    }

    private static Dictionary<string, string> ExtractMarkdownSections(string content)
    {
        var sections = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string currentSection = "";
        var lines = content.Split('\n');
        var sb = new StringBuilder();

        foreach (var line in lines)
        {
            var headingMatch = Regex.Match(line, @"^#+\s*(.+)$");
            if (headingMatch.Success)
            {
                if (currentSection.Length > 0)
                    sections[currentSection] = sb.ToString();
                currentSection = headingMatch.Groups[1].Value.Trim();
                sb.Clear();
            }
            else
            {
                sb.AppendLine(line);
            }
        }
        if (currentSection.Length > 0)
            sections[currentSection] = sb.ToString();

        return sections;
    }

    private static void AnalyzeConstraints(string text, ConfigInferenceResult result)
    {
        // Common patterns for N, array sizes, value ranges
        var patterns = new[]
        {
            // N constraints
            (@"(\d+)\s*[≤<=]\s*[Nn]\s*[≤<=]\s*(\d+)", "N range"),
            (@"[Nn]\s*[≤<=]\s*(\d+)", "N max"),
            (@"[Nn]\s*=\s*(\d+)", "N fixed"),
            (@"1\s*[≤<=]\s*[Nn]\s*[≤<=]\s*(\d+)", "N range from 1"),
            // Array/value constraints
            (@"[Aa][iij]\s*[≤<=]\s*(\d+)", "array values max"),
            (@"\|[Aa][iij]\|\s*[≤<=]\s*(\d+)", "abs values max"),
            (@"[\-]?(\d+)\s*[≤<=]\s*[Aa][iij]", "values min"),
            // Graph constraints
            (@"[Mm]\s*[≤<=]\s*(\d+)", "M max (edges)"),
            (@"[Nn]\s*[≤<=]\s*(\d+).*?[Mm]\s*[≤<=]\s*(\d+)", "N,M max"),
            // String length
            (@"[Ss]|[Ll]ength.*?[≤<=]\s*(\d+)", "string length max"),
            // Query count
            (@"[Qq]\s*[≤<=]\s*(\d+)", "Q max (queries)"),
            // Coordinates
            (@"[XxYy]\s*[≤<=]\s*(\d+)", "coordinates max"),
        };

        foreach (var (pattern, desc) in patterns)
        {
            var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
            foreach (Match m in matches)
            {
                if (m.Groups.Count >= 2 && long.TryParse(m.Groups[1].Value, out long val))
                {
                    result.Constraints.Add($"{desc}: {m.Value}");
                    // Extract parameter suggestions
                    if (pattern.Contains("[Nn]") && !result.Parameters.ContainsKey("maxN"))
                    {
                        if (pattern.Contains("[≤<=]") && m.Groups.Count >= 3 && long.TryParse(m.Groups[2].Value, out long max))
                        {
                            result.Parameters["minN"] = m.Groups[1].Value;
                            result.Parameters["maxN"] = max.ToString();
                        }
                        else
                        {
                            result.Parameters["maxN"] = val.ToString();
                        }
                    }
                    else if (pattern.Contains("[Mm]") && !result.Parameters.ContainsKey("maxM"))
                    {
                        result.Parameters["maxM"] = val.ToString();
                    }
                    else if (pattern.Contains("[Qq]") && !result.Parameters.ContainsKey("maxQ"))
                    {
                        result.Parameters["maxQ"] = val.ToString();
                    }
                    else if (pattern.Contains("[Aa][iij]") && !result.Parameters.ContainsKey("maxVal"))
                    {
                        result.Parameters["maxVal"] = val.ToString();
                    }
                    else if (pattern.Contains("abs") && !result.Parameters.ContainsKey("maxVal"))
                    {
                        result.Parameters["maxVal"] = val.ToString();
                    }
                }
            }
        }

        // Special cases
        if (Regex.IsMatch(text, @"tree|cây", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("tree");
        if (Regex.IsMatch(text, @"graph|đồ thị", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("graph");
        if (Regex.IsMatch(text, @"dijkstra|shortest path|đường đi ngắn nhất", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("shortest-path");
        if (Regex.IsMatch(text, @"dp|dynamic programming|quy hoạch động", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("dp");
        if (Regex.IsMatch(text, @"greedy|tham lam", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("greedy");
        if (Regex.IsMatch(text, @"binary search|tìm kiếm nhị phân", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("binary-search");
        if (Regex.IsMatch(text, @"segment tree|cây đoạn|fenwick|bit", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("data-structure");
        if (Regex.IsMatch(text, @"sort|sắp xếp", RegexOptions.IgnoreCase))
            result.SuggestedCoverageTags.Add("sorting");

        // Add standard coverage tags
        result.SuggestedCoverageTags.Add("small");
        result.SuggestedCoverageTags.Add("boundary");
        result.SuggestedCoverageTags.Add("random");
    }

    private static void DetectProblemType(string inputFormat, string outputFormat, ConfigInferenceResult result)
    {
        string combined = (inputFormat + " " + outputFormat).ToLowerInvariant();

        // Check for known problem types
        if (combined.Contains("graph") || combined.Contains("đồ thị") || combined.Contains("edge") || combined.Contains("cạnh") || combined.Contains("vertex") || combined.Contains("đỉnh"))
        {
            result.ProblemType = "Graph";
            result.RecommendedProblemId = "graph";
        }
        else if (combined.Contains("tree") || combined.Contains("cây") || combined.Contains("parent") || combined.Contains("cha"))
        {
            result.ProblemType = "Tree";
            result.RecommendedProblemId = "tree";
        }
        else if (combined.Contains("array") || combined.Contains("mảng") || combined.Contains("sequence") || combined.Contains("dãy"))
        {
            result.ProblemType = "Array";
            result.RecommendedProblemId = "array";
        }
        else if (combined.Contains("string") || combined.Contains("xâu") || combined.Contains("chuỗi"))
        {
            result.ProblemType = "String";
            result.RecommendedProblemId = "string";
        }
        else if (combined.Contains("matrix") || combined.Contains("ma trận") || combined.Contains("grid") || combined.Contains("lưới"))
        {
            result.ProblemType = "Matrix/Grid";
            result.RecommendedProblemId = "matrix";
        }
        else if (combined.Contains("query") || combined.Contains("truy vấn") || combined.Contains("q "))
        {
            result.ProblemType = "Queries";
            result.RecommendedProblemId = "queries";
        }
        else if (combined.Contains("prefix sum") || combined.Contains("tiền tố") || combined.Contains("prefix"))
        {
            result.ProblemType = "Prefix Sum";
            result.RecommendedProblemId = "prefixsum";
        }
        else if (combined.Contains("chess") || combined.Contains("cờ") || combined.Contains("knight") || combined.Contains("mã"))
        {
            result.ProblemType = "Chess";
            result.RecommendedProblemId = "chessmoves";
        }
        else
        {
            result.ProblemType = "Custom/Generic";
            result.RecommendedProblemId = "custom";
        }
    }
}

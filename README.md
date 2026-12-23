# OJGEN 3.3.3 — Trình tạo test cho lập trình thi đấu

OJGEN 3.3.3 là công cụ tạo bộ test tự động cho lập trình thi đấu, được chuyển đổi và phát triển từ phiên bản C++ sang **C# (.NET 10)**, đi kèm giao diện đồ họa WPF hiện đại.

OJGEN 3.3.3 tập trung sửa lỗi và củng cố độ tin cậy cho quy trình soạn đề, sinh test, chạy lời giải, kiểm định và đóng gói. Bản này cũng bổ sung hồi quy cho các lỗi đã xử lý.

Ứng dụng hỗ trợ tạo dữ liệu kiểm thử, chạy lời giải chuẩn để sinh output, quản lý bộ test và đóng gói ZIP. OJGEN cung cấp cả giao diện đồ họa (GUI) và dòng lệnh (CLI), phù hợp với nhu cầu sử dụng trực tiếp lẫn tự động hóa.

## 1. Tính năng chính

- **Giao diện GUI:** Thiết kế WPF với chủ đề Sáng, Tối và Tự động.
- **Dòng lệnh CLI:** Hỗ trợ sử dụng bằng CMD, PowerShell và các script.
- **19 cấu trúc input:** số nguyên, hai số, mảng/hoán vị, nhiều bộ test, hai mảng/ma trận, xâu, lưới ký tự, cặp/đoạn, truy vấn, đồ thị, cây, tùy chỉnh và các khuôn cờ vua.
- **Danh mục chủ đề QBOJ, VNOI, Codeforces, LQDOJ, LTOJ và DMOJ:** chọn tag thuật toán trong GUI hoặc CLI để OjGen gợi ý khuôn input gần nhất; xem bài mẫu từ giao diện hoặc dòng lệnh.
- **Tái lập dữ liệu:** Có thể tạo lại bộ test tương ứng bằng cùng seed và cấu hình.
- **Tạo input/output:** Sinh file `.inp` và chạy lời giải chuẩn để tạo file `.out`.
- **Đóng gói ZIP:** Gom các file test để lưu trữ và chia sẻ.
- **Tùy chỉnh cấu hình:** Số lượng test, seed, timeout, giới hạn output, bộ nhớ và các tham số riêng.
- **Wizard thiết lập bài:** Đặt tên/mã bài, chọn khuôn input, chỉnh giới hạn, gắn lời giải chuẩn và lưu/mở hồ sơ `.ojproblem.json` để dùng lại.
- **Kế hoạch nhóm test:** Chia bộ test thành tối đa 100 nhóm; mỗi nhóm có số lượng, seed riêng tùy chọn, cấu hình, nhãn phủ và thứ tự riêng. Có thể gán điểm tổng 100 và khai báo nhóm tiên quyết; OjGen kiểm tra nhóm thiếu, vòng phụ thuộc và tổng điểm.
- **Lưu và tái sử dụng kế hoạch:** Lưu/mở danh sách nhóm dạng `.ojplan.json` theo khuôn bài; nhân bản nhóm, đổi thứ tự, gán điểm và khai báo nhóm tiên quyết.
- **Rà soát trước khi tạo:** Xem lại đường dẫn, số lượng và input mẫu đã qua xác thực cho từng nhóm trước khi ghi file; OjGen tiếp tục xác thực mọi input và kiểm tra ZIP sau khi tạo.
- **Test mẫu / test nhập tay:** Mở hoặc dán input, chọn cấu hình để xác thực, đánh dấu sample; lời giải chuẩn tạo `.out` cùng các test sinh tự động.
- **Kiểm thử đối chiếu:** Chạy lời giải chuẩn và lời giải cần thử trên cùng các test nhỏ, so sánh output và lưu các input gây khác biệt để tái hiện.
- **Rút gọn phản ví dụ:** Khi hai lời giải cho output khác nhau, OjGen thử giảm mảng, xâu, cạnh đồ thị và giá trị số; giữ cả input gốc lẫn bản thu nhỏ.
- **Shrinker cấu trúc:** Thu nhỏ cây, ma trận, lưới, truy vấn và nhiều bộ test; chỉ chạy lại các ứng viên còn hợp lệ theo khuôn.
- **Báo cáo độ phủ:** Đo kích thước như n/m/q/t từ input ở định dạng đã nhận diện, so với min/max của cấu hình từng nhóm, ước lượng khoảng số học đã chạm và nêu cận nhỏ/lớn còn thiếu. Nhóm được nhận diện bằng tên hoặc nhãn; đây là phép đo heuristic, không chứng minh đã phủ đủ logic của đề.
- **Nhãn độ phủ:** Gắn nhãn như `small`, `boundary`, `stress` hoặc `adversarial` cho từng nhóm; đặt nhãn bắt buộc để audit cảnh báo nhóm còn thiếu.
- **Soạn đề và xem trước:** Viết mô tả, định dạng input/output, ràng buộc và ví dụ; xem trước HTML với tiêu đề, danh sách, bảng, liên kết, ảnh HTTPS và một tập công thức TeX cơ bản; lưu bản nháp Markdown/JSON, giữ nguyên văn bản đa ngôn ngữ và kiểm tra nhất quán với cấu hình bài, test mẫu.
- **Dự án soạn đề:** Lưu/mở `.ojproject` gồm cấu hình, kế hoạch nhóm, test tay/sample, statement, đường dẫn lời giải/test và lựa chọn audit; OjGen autosave và có thể khôi phục phiên làm việc.
- **Preset và thư viện đề:** Lưu cấu hình, nhóm test, seed, nhãn độ phủ và checker vào `.ojpreset.json`; CLI tìm project/bản nháp trong thư viện cục bộ và nhân bản project mà không giữ lại lịch sử test cũ.
- **Workspace contest:** Lưu danh sách nhiều `.ojproject`, thứ tự bài, thời lượng và mã bài trong JSON; CLI kiểm tra mã/thứ tự trùng, project bị thiếu và khuôn generator không hợp lệ.
- **So sánh phiên bản đề:** So sánh file hoặc hai thư mục project/release, liệt kê phần thêm, xóa, sửa và cảnh báo khi đổi test/kế hoạch/tham số có thể ảnh hưởng khả năng tái lập seed.
- **Quản lý tài nguyên statement:** Rà liên kết Markdown/HTML tới ảnh và tệp cục bộ, báo file thiếu, đường dẫn ra ngoài project và URL ngoài chưa kiểm tra được khi offline.
- **Quản lý bản dịch:** Liên kết draft theo locale, kiểm tra các mục còn trống, giới hạn thời gian/bộ nhớ và input/output trong code block mẫu; cảnh báo khi dãy số giới hạn khác bản gốc.
- **CI headless:** `ojgen --ci-project problem.ojproject --json-report audit.json` chạy audit từ dự án GUI, chép test vào thư mục tạm và trả exit code rõ ràng cho CI.
- **Ca hợp đồng validator/checker:** Khai báo input/output cần được chấp nhận hoặc từ chối trong `.ojcontract.json`; GUI tạo file mẫu, audit chạy các ca trên validator/checker đã chọn.
- **Đóng gói bài:** Xuất statement Markdown/HTML, hồ sơ `.ojproblem.json`, test, ví dụ và tùy chọn lời giải chuẩn, validator, checker thành thư mục hoặc ZIP.
- **Xuất Kattis Problem Package:** Tạo gói theo định dạng 2025-09 release candidate, kèm test sample/secret, metadata, lời giải và validator. Upstream vẫn đánh dấu `2025-09` là release candidate, còn `legacy`/`legacy-icpc` là stable hiện hành; hãy kiểm tra judge đích trước khi nhập ([PPF versions](https://icpc.io/problem-package-format/), [changelog](https://icpc.io/problem-package-format/spec/changelog.html)).
- **Kiểm định trước phát hành:** Trước khi đóng gói, OjGen rà cấu trúc đề, định dạng input, đủ output, test trùng, độ phủ nhỏ/biên/stress, SHA-256 và khả năng tái lập input với cùng seed; lỗi chặn đóng gói, cảnh báo cần được xác nhận. Nếu chọn validator, OjGen chạy trên mọi input hợp lệ và một số input sai; có thể thêm lời giải độc lập để đối chiếu trên 100 test nhỏ. Checker chạy trên từng input/output chính thức theo mẫu đối số có thể cấu hình và timeout.
- **Kiểm tra package thực tế:** Kiểm tra metadata, cặp test, thư mục định dạng và checksum trong thư mục gói OjGen/Kattis trước khi tạo ZIP; package kèm inventory CSV và provenance JSON có SHA-256 từng test.
- **Đồ thị có ràng buộc:** Sinh đồ thị liên thông, liên thông mạnh, đơn, có trọng số, DAG và hai phía; chọn mật độ thưa/vừa/dày hoặc tự đặt minM/maxM. Validator từ chối cấu hình bất khả thi, chu trình DAG hoặc cạnh cùng phía.
- **Đóng gói phát hành:** `scripts/package-release.ps1` kiểm tra phiên bản nguồn, chạy bộ hồi quy, publish GUI/CLI self-contained, smoke test, tạo cấu trúc ZIP cố định và checksum. GitHub Actions chỉ tạo draft release sau khi các bước đạt.
- **Theo dõi tính toàn vẹn:** Mỗi bộ test có `SHA256SUMS.txt`; gói phát hành có `PACKAGE_SHA256SUMS.txt` cùng `AUDIT_REPORT.txt`. `PACKAGE.txt` ghi seed, phiên bản/runtime/OS và SHA-256 của các lời giải, validator, checker đã chọn.
- **Khung validator/checker:** Tạo validator điền sẵn định dạng/cấu hình khuôn; chạy contract hợp lệ và các biến thể sai mà khuôn nhận diện được. Checker có mẫu Testlib, sai số số thực, token không thứ tự và nhiều đáp án hợp lệ.
- **Tạo lại output:** Chạy lại lời giải trên bộ test có sẵn.
- **Nhật ký và tiến độ:** Theo dõi quá trình chạy, xem thông báo và hủy tác vụ trong GUI.
- **Kiểm kê và trực quan hóa test:** Lọc theo tên/nhóm/nhãn, xem kích thước, min/max số, test trùng và output thiếu; đổi tên hoặc nhóm hàng loạt, xuất CSV, vẽ đồ thị/cây, lưới và phân phối số.
- **So sánh ma trận lời giải:** Chạy nhiều lời giải trên cùng test, chọn lời giải chuẩn, gắn nhãn lời giải đúng/sai và xem AC/WA/TLE/RE theo từng test. So sánh token sau chuẩn hóa khoảng trắng; bài nhiều đáp án cần checker riêng.
- **Kiểm tra lại test cũ:** Xác thực input theo khuôn và chạy checker trên output hiện có mà không sinh lại input hoặc output.
- **Benchmark theo nhóm:** Báo median, p95 và working set đỉnh tổng thể/theo nhóm; `ojgen_info.txt` ghi hệ điều hành, runtime, kiến trúc và số CPU logic để đọc kết quả đúng bối cảnh.
- **Runner nhiều file:** Tạo `.ojrun.json` để đặt lệnh build/run và working directory không qua shell; ví dụ C++ nhiều file ở [examples/multi-file.ojrun.json](examples/multi-file.ojrun.json). Placeholder gồm `{sourceDir}`, `{workDir}`, `{exe}`.
- **Hỗ trợ nhiều ngôn ngữ:** Chạy C/C++, Python, Java source launcher, Kotlin, Pascal, C# đơn file, Rust, Go, run profile và chương trình đã biên dịch; compiler/runtime cần được cài trên máy.
- **Tiếp tục toàn bộ pipeline:** GUI và CLI `--resume` kiểm tra checkpoint/fingerprint rồi bỏ qua input và output đã có hash đúng; đổi seed, cấu hình hoặc lời giải sẽ khiến output được chạy lại.
- **Nhập/xuất test-data OJ:** Nạp `.in`/`.inp` và `.ans`/`.out` từ thư mục hoặc ZIP; xuất quy ước test-data trung gian cho Polygon/Testlib, DOMjudge, DMOJ hoặc OjGen. Gói này không chuyển statement, scoring, validator/checker hay metadata đầy đủ của judge.
- **Plugin generator:** Nạp DLL có lớp triển khai `IOjGenProblemPlugin` và trả về các lớp con `Problem`; CLI dùng `--plugin PATH`, GUI tự dò thư mục `plugins`.
- **Plugin SDK có phiên bản:** Plugin có thể khai báo `ProblemPluginSdk.ApiVersion`; `ojgen --plugin-check DLL_OR_DIR` kiểm tra tương thích trước khi cấu hình sử dụng.
- **Plugin API mở rộng (v3.3.3):** Hệ thống extension hoàn chỉnh với 6 điểm mở rộng — `IOjGenValidator` (xác thực input ngữ nghĩa), `IOjGenChecker` (checker tùy chỉnh), `IOjGenExporter` (xuất format test-data), `IOjGenSolutionRunner` (runner ngôn ngữ mới), `IOjGenEventHook` (hook vòng đời), `IOjGenProblemPluginMetadata` (metadata phiên bản/tác giả). `PluginExtensionRegistry` cho truy cập toàn cục; hook tích hợp vào pipeline sinh test và chạy lời giải.
- **Tìm kiếm lệnh CLI (v3.3.3):** `ojgen --search <từ khóa>` tìm kiếm nhanh 60+ lệnh/tùy chọn theo tên, danh mục, mô tả; kết quả nhóm theo danh mục. Ví dụ: `ojgen --search zip`, `ojgen --search stress`, `ojgen --search solution`, `ojgen --search audit`.
- **Viết plugin:** Hướng dẫn tạo DLL, triển khai interface và đặt plugin có trong [PLUGIN_GUIDE.md](PLUGIN_GUIDE.md).
- **Hàng đợi GUI:** Tự lưu và khôi phục qua lần mở app; đổi thứ tự, seed, thư mục output, kế hoạch nhóm, xóa mục và giữ mục lỗi để sửa/chạy lại.
- **JSON và shell completion:** `--json-report FILE` ghi báo cáo máy đọc được; `--completion bash|powershell` tạo gợi ý lệnh.
- **Stress test tham số (v3.3.3):** `ojgen --stress-test --problem <dạng> --solution <file> [--reference <file>] [--tests N] [--seed S] [--<tham số> MIN,MAX[,STEP]|v1,v2,v3...] [--json-report FILE]` — chạy Cartesian product các cấu hình tham số, ghi bảng thống kê (OK/TLE/MLE/RE/WA, median/p95 time, memory), phân tích biên tự động tìm ngưỡng TLE/MLE/WA đầu tiên. Hỗ trợ format range `MIN,MAX,STEP` hoặc giá trị tường minh `v1,v2,v3...`; so sánh WA với `--reference`; xuất JSON cho CI.

## 2. Các phiên bản

### GUI — Giao diện đồ họa
- Ứng dụng Windows có giao diện trực quan.
- Hỗ trợ cấu hình tham số, theo dõi tiến độ và xem trước nội dung test.
- Phù hợp với người dùng muốn thao tác qua cửa sổ ứng dụng.

### CLI — Dòng lệnh
- Sử dụng các lệnh để tạo test, chạy lời giải, tạo lại output và đóng gói ZIP.
- Phù hợp với người dùng quen CMD/PowerShell hoặc muốn tự động hóa quy trình kiểm thử.

Các phiên bản tải xuống được cung cấp trong mục **Releases** của repository.

## 3. Các dạng bài được hỗ trợ

OjGen chia bộ chọn thành **dạng chính → nhánh con** theo cấu trúc input. Các tuỳ chọn trong từng nhánh tiếp tục mô tả biến thể dữ liệu.

| Dạng chính | Nhánh con | Biến thể hiện có |
|---|---|---|
| Số và bộ giá trị | `single_n`, `two_ints` | Một số; cặp số có thể ràng buộc thứ tự |
| Dãy và truy vấn | `array`, `queries`, `prefix_sum_range`, `prefix_subsequence_range` | Mảng ngẫu nhiên/hoán vị/tăng/giảm; cập nhật/truy vấn đoạn; input QBOJ `sumarr`; input QBOJ TDC với truy vấn tổng dãy con bằng tiền tố các phần tử dương |
| Xâu và ký tự | `string` | Charset chữ, số, nhị phân, DNA hoặc tập ký tự tự chọn; độ dài cố định/ngẫu nhiên |
| Ma trận và lưới | `matrix`, `grid` | Ma trận số, hai mảng song song, lưới ký tự có thể đặt `S` và `T` |
| Danh sách cặp và đoạn | `pairs` | Cặp số tổng quát hoặc đoạn `[l, r]` |
| Đồ thị và cây | `graph`, `tree` | Đồ thị có hướng/vô hướng, trọng số, đơn/liên thông, DAG, hai phía; cây đường thẳng, hình sao, nhị phân hoặc ngẫu nhiên |
| Nhiều bộ test | `multi_test` | Mỗi bộ con là dãy số hoặc xâu |
| Dữ liệu tùy chỉnh | `custom`, `chess_moves`, `chess_piece_moves`, `chess_knight_targets`, `chess_knight_reachability`, `chess_knight_shortest` | Khoảng số chung/riêng; đếm hoặc liệt kê nước đi các quân cờ; kiểm tra và tìm đường đi của quân Mã trên bàn 8×8 |

Các tiêu đề QBOJ như `greedy`, `prefixsum`, `slidwin`, `two point`, `backtr` và `dynamic` là **chủ đề/thuật toán**. Chúng không chỉ ra duy nhất cấu trúc input, nên được dùng để gợi ý nhánh dữ liệu sau khi đọc đề, không thay cho dạng chính.

GUI và CLI dùng chung bộ chọn tag thuật toán từ [danh sách bài QBOJ](http://qboj.zapto.org/problems/), [VNOI](https://oj.vnoi.info/tags/), [problemset Codeforces](https://codeforces.com/api/problemset.problems), [LQDOJ](https://lqdoj.edu.vn/problems/), [LTOJ](https://ltoj.edu.vn/problems/) và [DMOJ](https://dmoj.ca/problems/). Đối chiếu ngày 31-10-2026 trên toàn bộ 160 trang danh sách LQDOJ (bật “Hiển thị dạng bài”) cho thấy 163 nhãn trong bộ lọc, trong đó 156 nhãn gắn với ít nhất một bài; OjGen có đủ 156 nhãn đang dùng và một bài mẫu để mở trực tiếp cho mỗi nhãn. Rà soát đủ 501 bài trên 11 trang danh sách LTOJ (bật “Hiển thị dạng bài”) cho thấy 29 nhãn đang được dùng; catalog có đủ 29 nhãn và một bài mẫu thật để mở cho từng nhãn. Rà soát đủ 5.275 bài trên 106 trang DMOJ (bật “Hiện kiểu bài tập”) cho thấy 20 nhãn được gắn với bài; catalog có đủ 20 nhãn và một bài mẫu thật cho từng nhãn. “Uncategorized” không phải chủ đề nên không được đưa vào catalog. Mỗi tag chỉ gợi ý khuôn input gần nhất hiện có, không xác định định dạng hay lời giải của đề mẫu; hãy đối chiếu đề và giới hạn trước khi sinh test. Để tạo file output, hãy chọn lời giải chuẩn tương ứng trong ô **Lời giải chuẩn**.

| Dạng bài | Mô tả |
|---|---|
| `single_n` | Bài toán sử dụng tham số số nguyên N |
| `two_ints` | Bài toán sử dụng hai số nguyên |
| `array` | Bài toán liên quan đến mảng |
| `queries` | Bài toán có các truy vấn |
| `prefix_sum_range` | Mảng và truy vấn tổng đoạn theo khuôn QBOJ `sumarr` |
| `prefix_subsequence_range` | Khuôn truy vấn tiền tố theo bài QBOJ `Tổng Dãy Con` (TDC) |
| `string` | Bài toán xử lý chuỗi |
| `matrix` | Ma trận số hoặc hai mảng cùng độ dài |
| `multi_test` | Nhiều bộ test, mỗi bộ là mảng số hoặc xâu |
| `grid` | Lưới ký tự, tùy chọn ô bắt đầu `S` và đích `T` |
| `pairs` | Danh sách cặp số hoặc đoạn `[l, r]` |
| `tree` | Cây dạng danh sách cạnh hoặc danh sách cha, có thể có trọng số |
| `custom` | Tạo dữ liệu theo các khoảng giá trị tùy chỉnh |
| `chess_moves` | Tọa độ `x y` của quân Mã trên bàn 8×8; output là số ô có thể đi |
| `chess_piece_moves` | Chọn quân Mã, Vua, Xe, Tượng hoặc Hậu; input tọa độ `x y`, output số ô đi được trên bàn cờ trống |
| `chess_knight_targets` | Tọa độ `x y` của quân Mã; output số ô và danh sách tọa độ đích theo thứ tự tăng dần |
| `chess_knight_reachability` | Hai tọa độ `x1 y1 x2 y2`; kiểm tra Mã có thể đi tới đích trong một nước |
| `chess_knight_shortest` | Hai tọa độ `x1 y1 x2 y2`; tìm số nước Mã ít nhất trên bàn cờ trống |
| `graph` | Bài toán liên quan đến đồ thị |

Với dạng `custom`, người dùng có thể thiết lập nhiều khoảng giá trị, chẳng hạn `1:10,50:100,-20:20`.
Với dạng `chess_moves`, input là một cặp tọa độ `x y`; chọn vị trí ngẫu nhiên, ở góc, ở cạnh hoặc vùng trung tâm. Lời giải chuẩn đã chọn sẽ tạo output là số nước đi hợp lệ.
Các khuôn `chess_piece_moves`, `chess_knight_targets`, `chess_knight_reachability` và `chess_knight_shortest` bổ sung các bài cùng chủ đề. Chúng giả sử bàn cờ trống, không có quân cản; khuôn đếm quân cờ cho phép chọn Mã, Vua, Xe, Tượng hoặc Hậu.
Với `array`, có thể tạo hoán vị `1..n`; `matrix` hỗ trợ cả dạng hai mảng trên hai dòng.

Trang QBOJ có các nhãn `backtr`, `basic`, `binary`, `chaotic`, `Chưa phân loại`, `codeendcode`, `doublearr`, `dynamic`, `Estinum`, `greedy`, `Hash`, `map`, `mark`, `markstr`, `math`, `normal`, `Numerals`, `numstr`, `prefixcount`, `prefixmaxmin`, `prefixsum`, `Recipe`, `rule`, `slidwin`, `Sort`, `special num`, `subarr`, `subarr1`, `two point` và `word`. OjGen đưa các nhãn có ý nghĩa chủ đề vào bộ chọn và loại `Chưa phân loại`; tại thời điểm đọc, `Hash` và `normal` không gắn với bài nào trong 1.069 dòng danh sách. Những nhãn này không quy định một khuôn input duy nhất; OjGen chọn mẫu theo cấu trúc dữ liệu để dùng được cho nhiều bài trong cùng nhóm.

## 4. Ví dụ sử dụng CLI

Liệt kê các dạng bài và chủ đề thuật toán:

```bash
ojgen --list
ojgen --topics
ojgen --topics --topic-source LQDOJ
ojgen --topics --topic-source LTOJ
ojgen --topics --topic-source DMOJ
```

Xem một chủ đề, bài mẫu và khuôn input được gợi ý:

```bash
ojgen --topic "LQDOJ:greedy (tham lam)"
```

Sinh test từ khuôn được gợi ý bởi chủ đề (có thể chỉ rõ `--problem` để chọn khuôn khác):

```bash
ojgen --topic "LQDOJ:greedy (tham lam)" --tests 20 --seed 2024
ojgen --topic "LTOJ:Hai con trỏ"
ojgen --topic "DMOJ:Quy hoạch động"
ojgen --topic "LTOJ:Quy hoạch động" --tests 20 --seed 2024
```

Xem thông tin của một dạng bài:

```bash
ojgen --info array
```

Sinh 20 test với seed cố định:

```bash
ojgen --problem array --tests 20 --seed 2024
```

Sinh test và chạy lời giải chuẩn:

```bash
ojgen --problem array --tests 20 --seed 2024 --solution sol.cpp
```

Sinh test tùy chỉnh:

```bash
ojgen --problem custom --tests 50 --bounds "1:10,50:100,-20:20" --solution sol.py
```

Tạo lại output:

```bash
ojgen --regen-out <thư_mục_test> --solution sol.cpp
```

Đóng gói thư mục test thành ZIP:

```bash
ojgen --zip-dir <thư_mục_test>
```

Kiểm định trước khi phát hành (lệnh chỉ tạo ZIP sau khi kiểm tra đạt):

```bash
ojgen --problem array --tests 30 --seed 2024 --solution sol.cpp --audit --no-zip
```

Lệnh trên chỉ kiểm định và ghi báo cáo để bạn rà lại. Sau đó đóng gói thư mục đã kiểm tra:

```bash
ojgen --audit-dir output/array --problem array --tests 30 --seed 2024 --solution sol.cpp --allow-audit-warnings
```

Kiểm định thư mục đã có. Có thể nạp tham số từ hồ sơ `.ojproblem.json`; `--tests` đặt số lượng input mong đợi và `--seed` bật so sánh tái lập:

```bash
ojgen --audit-dir output/array --profile problem.ojproblem.json --tests 30 --seed 2024 --solution sol.cpp
```

Thêm các bước tùy chọn: `--validator validator.py` chạy validator trên mọi input và một số biến thể sai; `--compare-solution brute.cpp` so với `--solution` trên 100 test nhỏ; `--checker checker.cpp` chạy checker trên từng test và ghi trạng thái/thời gian từng test vào audit. `--contract-suite validation.ojcontract.json` chạy các ca chấp nhận/từ chối đã khai báo cho validator/checker. Mẫu mặc định là `--checker-args "{input} {output} {answer}"`; placeholder `{input}`, `{output}`, `{answer}`, `{test}` được truyền như argv, không qua shell. `--checker-timeout MS` đặt giới hạn mỗi lần chạy; mặc định dùng `--timeout`. Checker được thử với output chính thức cho cả `{output}` và `{answer}`. `--statement draft.ojdraft.json` kiểm tra nội dung bản nháp được lưu từ giao diện. Cảnh báo chặn ZIP theo mặc định; sau khi đọc `AUDIT_REPORT.txt`, dùng `--allow-audit-warnings` để xác nhận. Lỗi kiểm định vẫn luôn chặn ZIP.

Gói kiểm định gồm `AUDIT_REPORT.txt`, `PACKAGE.txt`, `PACKAGE_SHA256SUMS.txt` và `SHA256SUMS.txt`. Khi chạy `--zip-dir`, OjGen kiểm tra các manifest có sẵn và không đóng gói nếu nội dung đã đổi.

Chạy tự kiểm tra:

```bash
ojgen --selftest
```

Xem toàn bộ tùy chọn bằng `ojgen --help`.

Nhập test từ thư mục hoặc ZIP rồi so sánh hai bộ:

```bash
ojgen --import-tests old-tests.zip --out imported-tests
ojgen --compare-package imported-tests new-tests
ojgen --export-tests imported-tests --format dmoj --out dmoj-testdata.zip
ojgen --preset-save "graph stress" --problem graph --tests 80 --seed 2026 --connected 1 --weighted 1
ojgen --preset-list
ojgen --library ./problems --library-search graph
ojgen --compare-problem ./release-a --against ./release-b
ojgen --check-resources problem.ojdraft.json
ojgen --check-translations translations.ojtranslation.json
ojgen --ci-project problem.ojproject --json-report audit.json

Stress test tham số tìm biên độ fail (v3.3.3):
```bash
ojgen --stress-test --problem array --solution sol.cpp --tests 20 --minN 10,100000 --maxN 20,200000
ojgen --stress-test --problem graph --solution sol.cpp --tests 10 --minN 10,1000,50 --maxN 20,2000,50 --minM 5,5000,50 --maxM 10,10000,50
ojgen --stress-test --problem array --solution sol.cpp --reference ref.cpp --tests 50 --minN 10,100000 --json-report stress.json
```
```

Tạo báo cáo cho script và gợi ý tham số shell:

```bash
ojgen --problem array --tests 100 --seed 2024 --json-report result.json
ojgen --completion powershell
```

Tìm kiếm lệnh/tùy chọn nhanh chóng (v3.3.3):

```bash
ojgen --search zip          # Tìm các lệnh liên quan ZIP
ojgen --search stress       # Tìm các lệnh stress test
ojgen --search solution     # Tìm các lệnh liên quan solution
ojgen --search audit        # Tìm các lệnh audit
ojgen --search plugin       # Tìm các lệnh plugin
ojgen --search topic        # Tìm các lệnh topic
ojgen --search library      # Tìm các lệnh library
ojgen --search search       # Tìm chính lệnh search
```

Tiếp tục sau khi sinh bị dừng bằng cách dùng lại cùng seed, tham số và thư mục output:

```bash
ojgen --problem array --tests 100 --seed 2024 --out output/array --resume
```

`--resume` cần seed cố định. Bật ngay từ lần chạy đầu để OjGen lưu checkpoint từng input/output; khi chạy lại, OjGen xác minh cấu hình, lời giải, giới hạn chạy và SHA-256 rồi chỉ chạy lại output còn thiếu hoặc không khớp.

Tạo bộ DAG hoặc đồ thị hai phía:

```bash
ojgen --problem graph --directed 1 --dag 1 --connected 1 --tests 50 --seed 2026
ojgen --problem graph --bipartite 1 --simple 1 --connected 1 --tests 50 --seed 2026
ojgen --problem graph --density 1 --connected 1 --tests 50 --seed 2026  # đồ thị thưa
ojgen --problem graph --density 3 --connected 1 --tests 50 --seed 2026  # đồ thị dày
```

## 5. Yêu cầu sử dụng

- Hệ điều hành Windows tương thích với phiên bản được tải xuống.
- Nếu chạy lời giải C++, cần trình biên dịch C++ phù hợp, chẳng hạn `g++`.
- Nếu chạy lời giải Python, cần cài Python phù hợp.
- Nếu chạy lời giải Java, cần JDK 11 trở lên có Java source launcher trong `PATH`; nếu chạy C# `.cs` đơn file, cần .NET SDK 10.
- Khả năng chạy mà không cần cài .NET Runtime phụ thuộc vào phiên bản ứng dụng được phát hành.

**Lưu ý:** Việc theo dõi mức sử dụng bộ nhớ không nhất thiết tạo ra giới hạn bộ nhớ cứng trên Windows. Nên kiểm tra bộ test được sinh trước khi sử dụng trong các kỳ thi hoặc hệ thống chấm bài.

## 6. Kiểm thử và trạng thái xác minh

Kết quả xác minh bản 3.3.3:

- `tests/run_tests.sh`: 65/65 kiểm tra đầu-cuối đạt.
- `ojgen --selftest`: 290/290 kiểm tra đạt trên CLI đã publish.
- `tests/check_wpf_static.py`: kiểm tra XAML, tên điều khiển, sự kiện, tài nguyên và theme đạt tại thời điểm kiểm tra.
- CLI đã publish chạy smoke test tạo bộ test, kiểm validator, đối chiếu lời giải trên 100 trường hợp, kiểm tính tái lập và tạo/xác minh gói kiểm định thành công.
- GUI đã publish mở được, xem trước và tạo thành công 3 file `.inp` với seed `2024`; manifest SHA-256 khớp cả 3 file, ZIP hợp lệ và có đủ test cùng metadata. Smoke test không dùng lời giải nên không tạo `.out`.

So sánh 145 cấu hình với phiên bản C++ là kết quả đã ghi nhận trước đây; chưa chạy lại trong đợt xác minh 3.1.0 này.

Kết quả xác minh mã nguồn 3.2.0 trên Windows:

- `tests/run_tests.sh`: 82/82 kiểm tra đầu-cuối đạt; `ojgen --selftest`: 319/319 kiểm tra đạt.
- `tests/check_wpf_static.py`: kiểm tra XAML hợp lệ tại thời điểm kiểm tra.
- Đã publish thử GUI và CLI win-x64; CLI báo đúng phiên bản và vượt self-test, GUI vượt smoke test khởi động.
- Gói ZIP có cả `GUI/OjGen.exe` và `CLI/ojgen.exe`, đủ tài liệu, manifest SHA-256 của các tệp và checksum riêng cho ZIP.
- Các lệnh publish có cảnh báo NU1900 vì môi trường không truy cập được NuGet để tải dữ liệu lỗ hổng; restore, build, publish và smoke test vẫn hoàn tất.

Kết quả xác minh bản 3.3.3 trên Windows:

- `ojgen --selftest`: 420/420 kiểm tra đạt (module, xác thực, seed, ZIP, shrinker).
- `tests/run_tests.sh`: 82/82 kiểm tra đầu-cuối đạt.
- Plugin API: Nạp DLL, đăng ký 5 extension types (Validator, Checker, Exporter, SolutionRunner, EventHook), sinh bài `example_graph` từ plugin thành công.
- Stress-test CLI: Range format (`MIN,MAX,STEP`) và explicit values (`v1,v2,v3...`), Cartesian product, reference solution WA detection, JSON report.
- Event hooks: Được kích hoạt trong pipeline sinh test (`OnBeforeGenerate`, `OnAfterGenerate`) và chạy lời giải (`OnBeforeRunSolution`, `OnAfterRunSolution`).

Để tạo gói phát hành Windows x64 sau khi build và kiểm tra đạt, chạy `scripts/package-release.ps1`. Trên GitHub, workflow **Build and draft release** chạy toàn bộ kiểm tra, tạo ZIP/checksum và mở draft release; workflow không phát hành công khai tự động.

## 7. Về cách tải
- Cách 1: Tìm release trong repo và tải bản mới nhất về (đuôi .zip)
- Cách 2: Dùng lệnh winget:

```bash
winget install --id Namtudifreefire.OjGen -e --source winget
```
Lưu ý: Nếu tải bằng cách 2 (Winget) thì bản được tải về chỉ là bản v3.1.0, nếu muốn phiên bản app mới nhất thì dùng cách 1. Khi nào update winget thì sẽ có thông báo.

## 7. Ghi công và giấy phép

OJGEN 3.3.3 được phát triển dựa trên dự án C++ gốc **[Trinh-tao-contest-Classic-](https://github.com/Namtudifreefire/Trinh-tao-contest-Classic-)**.

- **Tác giả ban đầu:** `minhquackk`.
- **Tác giả/chủ sở hữu dự án nguồn được ghi nhận:** `Namtudifreefire/thienthuongthienha_duyngadocton_`.
- **Tham khảo giao diện và chủ đề:** [TQLTK](https://github.com/Namtudifreefire/TQLTK).
- **Giấy phép:** MIT — xem file [`LICENSE`](LICENSE) trong repository.

OJGEN 3.3.3 là phiên bản chuyển đổi và mở rộng từ dự án gốc. Vui lòng giữ nguyên thông tin bản quyền, ghi công tác giả và các thông báo giấy phép liên quan khi phân phối lại.


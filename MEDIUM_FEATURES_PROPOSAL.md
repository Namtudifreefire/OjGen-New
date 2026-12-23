# Medium-Priority Features for Problem Creators (Người ra đề)

## 1. Test Case Format Converter / Exporter Enhancement
- **Mô tả**: Chuyển đổi bộ test giữa các format OJ phổ biến (Polygon, DOMjudge, Kattis, DMOJ, Codeforces, AtCoder)
- **Tính năng**:
  - Import/Export: Polygon package, DOMjudge testdata, Kattis problem package, DMOJ, Codeforces gym
  - Tự động detect format khi import
  - Giữ metadata: time limit, memory limit, scorer, validator, checker
- **Ưu tiên**: Cao trong nhóm trung bình

## 2. Solution Template Generator
- **Mô tả**: Tự sinh boilerplate code cho lời giải mẫu theo nhiều ngôn ngữ
- **Tính năng**:
  - Template cho C++, Python, Java, Kotlin, Pascal, Rust, Go, C#
  - Tự include headers phổ biến (bits/stdc++.h, sys.stdin.buffer, etc.)
  - Fast I/O template
  - Comment hướng dẫn cấu trúc input/output từ problem schema
  - Template cho interactive problems
- **Ưu tiên**: Cao trong nhóm trung bình

## 3. Test Case Deduplication & Minimization
- **Mô tả**: Loại bỏ test case trùng lặp/đồng dư, giảm kích thước package
- **Tính năng**:
  - Detect input trùng lặp (hash-based)
  - Detect test case "đồng dư" (cùng output pattern, cùng code path)
  - Giữ lại test case đại diện cho từng equivalence class
  - Báo cáo % giảm dung lượng
- **Ưu tiên**: Cao trong nhóm trung bình

## 4. Time/Memory Limit Estimator (Auto-calibration)
- **Mô tả**: Chạy lời giải tham chiếu để gợi ý time/memory limit hợp lý
- **Tính năng**:
  - Chạy solution trên nhiều test size (small → large)
  - Đồ thị time vs n, memory vs n
  - Gợi ý limit = max_time * 3-5 (safety factor)
  - Phát hiện complexity class (O(n), O(n log n), O(n²), etc.)
- **Ưu tiên**: Trung bình

## 5. Custom Generator Plugin Marketplace/Manager
- **Mô tả**: Quản lý plugin generator từ community
- **Tính năng**:
  - `ojgen plugin search <query>` - tìm plugin trên GitHub/npm
  - `ojgen plugin install <repo>` - cài từ GitHub
  - `ojgen plugin update` - cập nhật tất cả
  - `ojgen plugin list` - liệt kê đã cài
  - Verification sandbox trước khi load
- **Ưu tiên**: Trung bình

## 6. Problem Statement → Test Config Inference (AI-assisted)
- **Mô tả**: Phân tích statement/constraints để gợi ý config sinh test
- **Tính năng**:
  - Parse constraints từ statement (.ojdraft.json, markdown, LaTeX)
  - Gợi ý minN, maxN, minVal, maxVal, special cases
  - Detect problem type từ mô tả (graph, DP, greedy, etc.)
  - Gợi ý coverage tags cần thiết
- **Ưu tiên**: Trung bình

## 7. Interactive Problem Support
- **Mô tả**: Hỗ trợ sinh test cho bài interactive
- **Tính năng**:
  - Generator cho interactive protocol
  - Validator cho interactive exchange
  - Template solution cho interactive
  - Mock judge cho local test
- **Ưu tiên**: Thấp-Trung bình

## 8. Batch Problem Generation from Template
- **Mô tả**: Tạo nhiều bài toán liên quan từ một template
- **Tính năng**:
  - Parameterized problem family (ví dụ: "Sum of array" với N=10, 100, 1000, 10000)
  - Auto-generate subtasks với difficulty tăng dần
  - Contest package generation
- **Ưu tiên**: Thấp-Trung bình

## 9. Test Case Mutation/Fuzzing Engine
- **Mô tả**: Tự động tạo edge case bằng cách mutate test case hiện có
- **Tính năng**:
  - Boundary mutation (min-1, max+1, 0, -1, overflow)
  - Structure mutation (shuffle, reverse, duplicate, remove)
  - Semantic mutation (cho graph: add/remove edge, change weight)
  - Feedback-directed fuzzing (dùng coverage từ solution)
- **Ưu tiên**: Thấp-Trung bình

## 10. Visual Test Case Explorer (GUI增强)
- **Mô tả**: Cải thiện OjGen.App để xem/sửa test case trực quan
- **Tính năng**:
  - Tree view: input structure visualization
  - Side-by-side input/output diff
  - Inline edit với validation real-time
  - Export selected test cases
- **Ưu tiên**: Thấp (UI-focused)

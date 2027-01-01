# PROJECT PLAN — WEBSITE OFFLINE DOWNLOADER

## Mục tiêu

Xây dựng ứng dụng ASP.NET Core MVC cho phép người dùng qua trình duyệt gửi job tải một website tĩnh, crawl trang gốc và trang nội bộ tối đa hai cấp, lưu HTML/tài nguyên trên máy chủ, viết lại liên kết để xem offline và quản lý snapshot. Máy khách thứ hai truy cập server qua IPv4 trong cùng LAN.

Workspace `D:\WEBSITE_OFFLINE_DOWNLOADER` là root. Giai đoạn 1 đã hoàn thành; Giai đoạn 2 đã tạo nền solution .NET 8 trong `Source/`. Đã triển khai crawler, preview và quản lý website qua MVC. Xem Testing/FINAL_REPORT.md để đối chiếu mức kiểm chứng.

## Quyết định thiết kế cho MVP

- **Stack:** C# và ASP.NET Core MVC trên .NET 8, DI, `HttpClient`, `BackgroundService` cùng hàng đợi bounded.
- **Cấu trúc:** ba project `WebsiteOfflineDownloader.Web`, `WebsiteOfflineDownloader.Core`, `WebsiteOfflineDownloader.Tests`, đặt dưới `Source/`.
- **Cơ sở dữ liệu:** SQLite + EF Core 8 và migrations theo yêu cầu mới nhất. chỉ ứng dụng ASP.NET Core trên máy chủ kết nối DB. Nội dung website không lưu trong DB.
- **Crawler:** HtmlAgilityPack cho HTML; AngleSharp.Css cho CSS; BFS theo hostname gốc, depth 0–2.
- **Tài nguyên:** lấy CSS/JS/ảnh/font được tham chiếu. Asset công khai trên CDN có thể lấy nhưng không crawl HTML từ asset host. Mỗi request và redirect qua chính sách SSRF.
- **LAN:** HTTP trên `0.0.0.0:5000`, chỉ cho Private profile/firewall và mạng tin cậy. MVP không yêu cầu đăng nhập; mọi thao tác POST phải dùng antiforgery.
- **Tiến độ:** API polling mỗi 1–2 giây; chưa dùng SignalR.
- **Storage:** `DownloadedWebsites/` dưới workspace, mỗi snapshot có ID/path riêng; chỉ lưu relative path trong DB.
- **Giới hạn đề xuất:** tối đa 200 trang HTML, 2.000 tài nguyên, 15 MiB mỗi response, 250 MiB mỗi snapshot, tối đa 2 job đồng thời, tối đa 5 redirect; timeout kết nối 10 giây và request 30 giây. Các số này là cấu hình MVP, backend phải enforce.
- **Robots:** tuân thủ `Disallow`; robots 404 là không có policy; lỗi mạng/timeout/5xx fail-closed; tôn trọng crawl-delay và vẫn áp rate limit tối thiểu.
- **Preview:** chỉ phục vụ file trong snapshot đã chọn; preview được sandbox/cô lập để nội dung HTML/JS tải về không có quyền điều khiển app.

## Phạm vi

### MVP

- Sáu màn hình: Dashboard, Download Website, Download Progress, Downloaded Websites, Website Details/Offline Preview và Settings.
- Tạo job nền, quan sát tiến độ/counters/log và hủy an toàn.
- Crawl BFS 0/1/2, dedupe URL, download assets, rewrite local links và preview.
- SQLite lưu metadata; ứng dụng quản lý snapshot, tìm kiếm, xem chi tiết, xóa và tính dung lượng.
- Demo thật từ máy thứ hai qua LAN.
- README, hướng dẫn demo, sơ đồ kiến trúc/DB/crawler, test suite và test report.

### Ngoài MVP

- SignalR, cloud, public Internet deployment, phân quyền nhiều user, xác thực website nguồn, vượt CAPTCHA/paywall, crawler mọi SPA và đảm bảo mọi nội dung động hoạt động offline.
- ZIP có thể bổ sung sau khi luồng crawl/preview ổn định.

## Các giai đoạn

| Giai đoạn | Công việc | Kết quả |
| --- | --- | --- |
| 1. Phân tích | Yêu cầu, kiến trúc, DB, nhiệm vụ nhóm, rủi ro và test strategy | Năm tài liệu trong `Documents/` (hiện tại) |
| 2. Khởi tạo | .NET 8 solution, Web/Core/Tests, DI, EF Core SQLite, AngleSharp.Css | Build, chạy MVC và kiểm tra SQLite bằng SELECT 1 |
| 3. UI | Sáu màn hình MVC/Razor responsive | UI gọi backend, không có số liệu giả |
| 4. Crawler | URL policy, BFS, HTML parse, depth/duplicate | Trang nội bộ tải theo depth |
| 5. Assets/offline | CSS/JS/image, CSS URL, rewrite, storage, preview | Snapshot tĩnh mở được offline |
| 6. Database/tích hợp | Migration ba bảng, job state, logs, counters, cancel, UI polling | Luồng end-to-end trên server |
| 7. LAN | Bind/firewall, hai máy vật lý, hướng dẫn | Demo client-server thật |
| 8. Kiểm thử/bàn giao | Unit/integration/security/LAN, sửa lỗi, docs | Kết quả thật trong `Testing/` |

## Tiêu chí hoàn thành

- URL HTTP(S) hợp lệ tạo job và snapshot riêng; sai scheme/URL/host bị từ chối rõ ràng.
- BFS dừng đúng depth; dedupe không tải URL/resource lặp; giới hạn page/bytes/time/concurrency được enforce.
- HTML liên kết nội bộ và asset được tải tham chiếu đến local path đúng; preview hoạt động khi máy server mất Internet.
- Job được chạy ngoài request MVC; API polling phản ánh counters thật; cancel an toàn.
- EF Core migrations tạo đúng SQLite schema; xóa website không tác động website khác.
- Hai máy vật lý trong cùng LAN truy cập và điều khiển job thật.
- Unit/integration tests và báo cáo chỉ đánh dấu PASS sau khi chạy.

## Workspace hiện tại và ranh giới thay đổi

Rà soát ngày 2026-12-31: workspace có `Source/`, `Documents/`, `Database/`, `Testing/`, `DownloadedWebsites/`. Trong `Source/` và root còn scaffold Python/Flask từ chỉ dẫn trước (`Source/run.py`, `Source/app/`, `requirements.txt`, `.venv/`); SQLite `Database/offline_downloader.sqlite3` cũng tồn tại. Các file này không bị xóa/ghi đè; SQLite cũ không thuộc cấu hình SQLite mới.

SDK 8.0.428, SQLite và AngleSharp.Css đã được kiểm tra ở Phase 2. Schema nghiệp vụ sẽ được tạo ở Phase 6.

## Rủi ro kỹ thuật

- SSRF và DNS rebinding: phải chặn private/loopback/link-local/reserved, tắt auto-redirect và kiểm tra từng hop; phải cân nhắc pin IP được kiểm tra để tránh DNS TOCTOU.
- Rewrite URL phức tạp khi có query, fragment, URL encoding, collision path, CSS import/font và relative URL từ stylesheet.
- JavaScript/API động và login không được đảm bảo offline; cần báo tài nguyên không tải/unsupported thay vì báo thành công giả.
- `BackgroundService` + channel trong một process không resume sau restart; khi restart, job đang chạy cần thành interrupted và partial snapshot cần trạng thái rõ.
- SQLite cần transaction ngắn, `DbContext` scope riêng mỗi job, bounded workers và cấu hình connection bảo mật.
- Preview HTML/JS không tin cậy có thể cùng origin với app; cần sandbox CSP/iframe hoặc origin tách biệt.
- HTTP LAN không mã hóa và không auth trong MVP; chỉ chạy mạng riêng tin cậy, không mở Internet.

## Cổng chuyển giai đoạn

Theo cập nhật của người dùng, các phase 3–8 triển khai liên tiếp. Đã có bản Release. Nghiệm thu LAN hai máy và thử ngắt Internet vật lý còn mở.

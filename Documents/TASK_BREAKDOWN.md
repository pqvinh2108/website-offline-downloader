# PHÂN RÃ CÔNG VIỆC — WEBSITE OFFLINE DOWNLOADER

## Giai đoạn 1 — Phân tích và thiết kế (hoàn thành)

- [x] Rà workspace, xác định thư mục và file hiện có.
- [x] Phân tích yêu cầu nghiệp vụ, stack, client-server, bảo mật và acceptance criteria.
- [x] Thiết kế MVC kết hợp Core Crawler Engine.
- [x] Chọn SQLite + EF Core 8, thiết kế bảng/quan hệ/index.
- [x] Xây dựng phân công bốn thành viên, kế hoạch 8 giai đoạn và test strategy.
- [x] Tạo năm tài liệu Giai đoạn 1 trong `Documents/`.
- [x] Duyệt bản cập nhật SQLite và cho phép tiếp tục Phase 2.

## Giai đoạn 2 — Khởi tạo project (hoàn thành)

- [x] Xác nhận/cài .NET 8 SDK 8.0.428.
- [x] Tạo `Source/WebsiteOfflineDownloader.sln` và ba project Web MVC, Core class library, Tests xUnit.
- [x] Thêm AngleSharp.Css và xác minh EF Core SQLite/Design, HtmlAgilityPack, xUnit và Microsoft.NET.Test.Sdk tương thích .NET 8.
- [x] Cấu hình DI, logging, SQLite provider/connection string và MVC routing/static files.
- [x] Xác minh SELECT 1 trên file SQLite mới và cập nhật hướng dẫn chạy.
- [x] Chuẩn bị công cụ EF Core 8 cho migration ở Phase 6.
- [x] Cấu hình storage root, host `0.0.0.0` và port 5000.
- [x] Restore/build/test/run lại với SQLite và lưu kết quả Phase 2 trong `Documents/PHASE2_REPORT.md`.
- [x] Giữ nguyên scaffold Python/file cũ; project .NET nằm ở các path riêng.

## Giai đoạn 3 — Phát triển giao diện

- [x] Tạo Razor layout responsive desktop-first, sidebar, typography, Bootstrap 5, màu xanh/trắng/xám.
- [x] Dashboard hiển thị thống kê truy vấn SQLite thật.
- [x] Trang Download Website: URL, depth 0/1/2, validation và submit.
- [x] Trang Progress: polling API 1–2 giây, status/current URL/counters/log và nút cancel hoạt động.
- [x] Trang Website Management: search/list/detail/preview/delete/storage stats.
- [ ] Trang Website Details và Settings; kiểm tra mọi nút có backend tương ứng.
- [x] Thêm antiforgery, trạng thái loading/empty/error và hiển thị lỗi dễ hiểu.

## Giai đoạn 4 — Core Crawler Engine

- [x] URL validation/normalization và policy hostname.
- [x] HttpClient guarded: redirect kiểm tra từng bước, timeout, byte cap và cancellation.
- [x] Tôn trọng robots.txt, rate limit, page/resource limit.
- [x] Bounded `Channel<(Guid, Limits)>` và `BackgroundService` worker với DI scope riêng.
- [x] BFS cấp 0/1/2, queue/set URL phát hiện/đã tải và duplicate counters.
- [x] HtmlAgilityPack trích liên kết HTML/assets; lọc file không phải HTML khỏi page crawl.
- [x] Cập nhật status/counters/log trong SQLite; lỗi resource không làm dừng toàn job.

## Giai đoạn 5 — Tải tài nguyên và preview offline

- [x] Tải CSS, JavaScript, image, font và tài nguyên tham chiếu được hỗ trợ.
- [x] AngleSharp.Css xử lý `url()`/imports theo URL stylesheet gốc.
- [x] Website storage dùng ID/path an toàn, atomic writes, metadata và size.
- [x] Rewrite href/src/srcset/picture/CSS references sang local relative path.
- [x] Preview route có path containment và CSP/iframe sandbox/origin isolation.
- [ ] Xác minh snapshot khi ngắt Internet; báo rõ tài nguyên động/không tải được.

## Giai đoạn 6 — Database và tích hợp

- [x] Hoàn thiện EF entities, DbContext, repository/query services và migrations SQLite.
- [x] Tích hợp MVC controllers với Core contracts qua DI.
- [x] Lưu trạng thái job, counters, lỗi tóm tắt, Website metadata và file index.
- [x] Poll API, terminal states, cancel token, partial snapshot và recovery khi server restart.
- [x] Tính dung lượng/file counts thực; không dùng dữ liệu mẫu.
- [ ] Kiểm tra SQL transactions, concurrency và quyền DB tối thiểu.

## Giai đoạn 7 — Mạng LAN

- [ ] Kestrel bind `0.0.0.0:5000`; firewall chỉ mở TCP 5000 trên Private profile.
- [x] Viết hướng dẫn lấy IPv4 server, chạy app, mở firewall và kết nối client cùng LAN.
- [ ] Test máy 1 làm server, máy 2 làm client vật lý: submit/poll/cancel/preview.
- [x] Không mở cổng database cho client; ghi rõ HTTP/no-auth chỉ dùng trên LAN tin cậy.

## Giai đoạn 8 — Kiểm thử và bàn giao

- [x] Unit tests cho URL normalization, SSRF rules, BFS depth và path mapping.
- [x] Integration tests với website fixture local: redirect, duplicate, page depth, resource và lỗi HTTP.
- [ ] Test EF migration, FK/cascade, job status, SQLite persistence và concurrent workers.
- [ ] Test rewrite HTML/CSS, preview offline, resource thiếu và path traversal/reparse point.
- [x] Test cancel, limits, robots, timeout, 403/404/500, hai snapshot không ghi đè.
- [ ] Test truy cập từ hai máy vật lý, sau đó offline preview khi mất Internet.
- [x] Ghi PASS/FAIL/BLOCKED kèm môi trường, bước chạy và bằng chứng vào `Testing/`.
- [x] Hoàn thiện README, hướng dẫn người dùng/demo, sơ đồ kiến trúc/DB/crawler và slide/báo cáo.

## Phân chia nhóm bốn người

| Thành viên | Phụ trách chính | Điểm tích hợp |
| --- | --- | --- |
| 1 | Phân tích, kiến trúc, MVC/Razor dashboard/layout và tích hợp UI | ViewModels, controllers, Core interfaces |
| 2 | Core crawler, URL normalization, BFS, HtmlAgilityPack, dedupe | `ICrawlManager`, queue messages, progress events |
| 3 | CSS/JS/image/font, CSS processing, rewrite, storage và preview | URL-to-local map, `IWebsiteStorage`, preview contract |
| 4 | SQLite/EF migrations, job persistence/API, LAN, tests/docs | Entities, repositories, integration test và demo |

Các thành viên cùng làm trên một solution, thống nhất interfaces/DTO và merge/integrate thường xuyên; không phát triển module tách rời không thể kết nối.

## Luồng nghiệp vụ tổng quát

1. Browser POST URL/depth → MVC validate/antiforgery → tạo Website/CrawlJob trong SQLite → enqueue.
2. Background worker chạy BFS, tải HTML/assets qua HttpClient guarded, dedupe và ghi snapshot.
3. Worker rewrite local links và cập nhật counters/log/status thật.
4. Browser poll API 1–2s; có thể POST cancel.
5. User xem list/detail/preview hoặc xóa snapshot; preview/delete bị giới hạn trong website root.

## Chiến lược kiểm thử và cổng hoàn tất

- Unit: URL/SSRF, BFS/depth, duplicate, rewrite/path.
- Service/integration: HTTP fixture cục bộ, redirects, lỗi một phần, cancellation, file storage.
- Database: migration SQLite, quan hệ/FK, cascade, query dashboard và dữ liệu đồng thời.
- Security: IP cấm/redirect, path traversal, file executable, CSRF, preview sandbox.
- Acceptance: sáu màn hình, offline preview, giới hạn, hai máy vật lý.
- Các giai đoạn 3–8 được thực hiện liên tiếp theo yêu cầu cập nhật. Xem Testing/FINAL_REPORT.md về phạm vi kiểm thử.

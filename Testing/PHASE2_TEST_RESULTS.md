# Kiểm thử Phase 2 SQLite ngày 31/12/2026

Windows, SDK 8.0.428. [Lệnh tái hiện](../Documents/SETUP_GUIDE.md).

| Kiểm tra | Kết quả |
|---|---|
| Restore solution và tool | PASS sau khi được phép truy cập NuGet, lần đầu NU1301 |
| dotnet ef --version | 8.0.34 |
| Build Debug --no-restore | PASS, 0 lỗi, 0 cảnh báo |
| xUnit | PASS 4/4, 0 bỏ qua |
| Phase2Smoke.ps1 | PASS, HTTP 200 và data-db-ready=yes tại 127.0.0.1:15082 |

Hai test gốc kiểm tra tham chiếu MVC và anchor HTML. Hai test mới kiểm tra URL ảnh tương đối trong CSS, file SQLite tạm và PRAGMA foreign_keys = 1. VSTest dùng thư mục tạm vì thiếu VSTEST_ARTIFACTS_DIRECTORY. Chưa kiểm thử migration, crawl, preview hoặc hai máy.

## Lịch sử trước khi chuyển SQLite

### Kết quả kiểm tra – Giai đoạn 2

Ngày ghi nhận: 31-12-2026

| Kiểm tra | Kết quả | Ghi chú |
|---|---|---|
| `dotnet restore Source/WebsiteOfflineDownloader.sln` | PASS | Dependency restore thành công trong workspace. |
| `dotnet build Source/WebsiteOfflineDownloader.sln` | PASS | Lần chạy xác nhận: 0 warning, 0 error. |
| `dotnet test Source/WebsiteOfflineDownloader.sln` | PASS | 2 passed, 0 failed. |
| `dotnet run` Web project | PASS | Kestrel khởi động tại `http://0.0.0.0:5000`. |
| GET `/` | PASS | HTTP 200, nội dung có tên sản phẩm. |
| Bootstrap CSS, site.css, site.js | PASS | Các URL static được kiểm tra trả HTTP 200. |
| SQL Server query/migration | NOT VERIFIED | `sqlcmd` báo lỗi TLS/certificate từ ODBC Driver 18; chưa có entity/migration. |
| Máy khách vật lý thứ hai qua LAN | NOT RUN | Cần thực hiện trong giai đoạn Network. |

Hai test tự động hiện có là smoke test ranh giới Core/MVC và parse anchor bằng HtmlAgilityPack. Các kết quả PASS chỉ áp dụng cho đúng những kiểm tra đã chạy ở trên; không đại diện cho crawler hoặc preview offline.

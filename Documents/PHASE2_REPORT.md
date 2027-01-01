# Phase 2 hoàn thành ngày 31/12/2026

Web chuyển sang EF Core SQLite 8.0.34, cấu hình đường dẫn theo workspace, bật khóa ngoại và truy vấn SELECT 1 trên Dashboard. Core thêm AngleSharp.Css 0.17.0. Tests có thêm Unit và Integration. Đã khai báo dotnet-ef 8.0.34 trong manifest.

Restore và build thành công, 4/4 test đạt, MVC trả HTTP 200 với SQLite sẵn sàng. Xem [báo cáo](../Testing/PHASE2_TEST_RESULTS.md). Tệp SQLite mới chưa có bảng nghiệp vụ. Migration thuộc Phase 6. Chờ duyệt Phase 3.

## Lịch sử trước khi chuyển SQLite

### Báo cáo Giai đoạn 2 – Khởi tạo project

Ngày ghi nhận: 31-12-2026

## Kết quả

Đã khởi tạo solution .NET 8 trong `Source/WebsiteOfflineDownloader.sln` với ba project:

| Project | Loại | Target | Tham chiếu |
|---|---|---|---|
| `WebsiteOfflineDownloader.Web` | ASP.NET Core MVC | `net8.0` | Core |
| `WebsiteOfflineDownloader.Core` | Class Library | `net8.0` | Không tham chiếu MVC |
| `WebsiteOfflineDownloader.Tests` | xUnit | `net8.0` | Core |

Đã thêm package EF Core SQL Server/Design 8.0.34, HtmlAgilityPack 1.13.2, Microsoft.NET.Test.Sdk 18.13.0, xUnit 2.9.3 và xunit.runner.visualstudio 4.0.2. Đã cấu hình DI, MVC routing, static files, `HttpClient`, SQL Server provider, bind `0.0.0.0:5000` và storage root `DownloadedWebsites/`.

Dashboard hiển thị trạng thái ứng dụng, runtime, storage path và việc connection string được nạp. Bootstrap và static assets phục vụ nội bộ từ ứng dụng.

## Kiểm tra đã chạy

| Hạng mục | Kết quả | Bằng chứng/giới hạn |
|---|---|---|
| `dotnet restore` | Thành công | Các dependency solution được restore. |
| `dotnet build` | Thành công | 0 warning, 0 error ở lần build xác nhận. |
| `dotnet test` | Thành công | 2 passed, 0 failed; đây mới là smoke tests. |
| `dotnet run` | Thành công | Kestrel chạy tại `http://0.0.0.0:5000`. |
| HTTP Dashboard | Thành công | `GET /` trả 200 và có tên sản phẩm. |
| Bootstrap/CSS/JS | Thành công | Các URL Bootstrap CSS, `css/site.css`, `js/site.js` trả 200. |
| SQL query/migration | Chưa xác minh | Connection string và EF provider đã cấu hình nhưng app không tự truy vấn DB. Thử `sqlcmd` gặp lỗi TLS/certificate ODBC Driver 18; chưa tạo migration hoặc xác nhận DB. |
| Truy cập LAN từ máy vật lý thứ hai | Chưa thực hiện | Chỉ xác minh endpoint local; cần kiểm thử cùng LAN và firewall ở giai đoạn Network. |

## Tệp chính

- `Source/WebsiteOfflineDownloader.sln`
- `Source/WebsiteOfflineDownloader.Web/Program.cs`, `appsettings.json`, MVC controller/view và static assets
- `Source/WebsiteOfflineDownloader.Core/WebsiteOfflineDownloader.Core.csproj`
- `Source/WebsiteOfflineDownloader.Tests/Services/DependencySmokeTests.cs`
- `README.md`
- `Documents/SETUP_GUIDE.md`

## Vấn đề và phạm vi còn lại

Kết nối SQL Server thật chưa được chứng minh do lỗi thương lượng TLS/certificate khi kiểm tra bằng `sqlcmd`. Cần xử lý cấu hình client/server phù hợp và kiểm tra bằng EF Core ở giai đoạn persistence; không xem việc service SQL Express đang chạy là bằng chứng truy vấn thành công. Phase 2 chưa tạo schema, migration hay chức năng crawler. Chưa có kiểm thử trình duyệt tự động hoặc LAN hai máy.

Giai đoạn 2 đã dừng tại nền khởi tạo, không triển khai nghiệp vụ Giai đoạn 3.

# WebVault · Website Offline Downloader

Ứng dụng ASP.NET Core MVC .NET 8 tải và lưu các trang HTML tĩnh cùng tài nguyên trên máy chủ. Trình duyệt trong LAN dùng cùng thư viện. Sáu màn hình dùng Razor, Bootstrap 5, CSS và JavaScript cục bộ.

## Tiếp tục phát triển

Đăng nhập GitHub bằng tài khoản đã được cấp quyền. Mở PowerShell và chạy

```powershell
git clone https://github.com/pqvinh2108/website-offline-downloader.git
cd website-offline-downloader
git switch -c feature/ten-chuc-nang
```

Mở `Source/WebsiteOfflineDownloader.sln` hoặc dùng lệnh bên dưới. Xem [việc còn lại](Documents/TASK_BREAKDOWN.md) và [báo cáo kiểm thử](Testing/FINAL_REPORT.md). Sau khi build và test, commit thay đổi, chạy `git push -u origin HEAD` và tạo pull request vào `main`. Cần quyền Write để đẩy nhánh. Database và website đã tải được tạo riêng trên từng máy.

## Bản trình diễn

Tải WebVault.zip trong [GitHub Releases](https://github.com/pqvinh2108/website-offline-downloader/releases/latest) và giải nén vào thư mục có quyền ghi. Cài ASP.NET Core Runtime 8, chạy Start.cmd, sau đó mở http://127.0.0.1:5000. Chạy `.\Start.cmd LAN` trong PowerShell khi cần phục vụ máy khách trong mạng riêng tin cậy. Bản ZIP tạo dữ liệu riêng trong thư mục giải nén.

## Chạy từ mã nguồn trên Windows

Cài .NET SDK 8.0.428 theo global.json, mở PowerShell tại thư mục chứa README. Lần khôi phục đầu cần NuGet.

```powershell
$env:DOTNET_CLI_HOME = "$PWD\.dotnet-cli"
$env:NUGET_PACKAGES = "$PWD\.nuget\packages"
dotnet restore Source/WebsiteOfflineDownloader.sln
dotnet tool restore
dotnet build Source/WebsiteOfflineDownloader.sln --no-restore
dotnet test Source/WebsiteOfflineDownloader.sln --no-build
$env:Hosting__Urls = "http://127.0.0.1:5000"
dotnet run --project Source/WebsiteOfflineDownloader.Web --no-build --no-launch-profile
```

Mở [Dashboard](http://127.0.0.1:5000). Dừng bằng Ctrl+C. Ứng dụng tự áp dụng EF migrations lúc khởi động. Chạy một tiến trình Web trên mỗi database. Nếu từng cấu hình SQL Server, bỏ biến ConnectionStrings__DefaultConnection cũ khỏi phiên PowerShell trước khi chạy.

## Dùng thử

1. Vào Cài đặt và chọn giới hạn. Khi demo nhanh, dùng 3 trang, 8 tài nguyên, 20 MiB và 15 giây mỗi yêu cầu.
2. Vào Tải website, nhập https://example.org/ hoặc một website tĩnh bạn có quyền tải. Chọn 0 cho riêng trang gốc, 1 đến 10 cho các cấp con (mặc định 2).
3. Xem tiến trình cập nhật mỗi 1,5 giây. Phần trăm là ước tính theo hai bước tải trang và tài nguyên. Có thể hủy. Kết quả Partial cho biết còn lỗi hoặc gặp giới hạn.
4. Vào Thư viện, tìm theo URL và mở Chi tiết. Thử điều hướng trong khung xem. Bản lưu đã tải đủ dùng được khi máy chủ mất Internet, miễn là Web vẫn chạy và máy khách giữ kết nối LAN.
5. Xóa bản lưu khi cần. Thao tác có xác nhận, xóa cả thư mục và metadata. Mỗi lần tải có mã riêng.

## Dữ liệu

- Source/WebsiteOfflineDownloader.Web chứa MVC, worker, DI, SQLite, migrations và endpoint preview.
- Source/WebsiteOfflineDownloader.Core chứa mô hình, BFS, URL policy, robots, HTML/CSS và lưu tệp.
- Source/WebsiteOfflineDownloader.Tests chứa xUnit. Testing chứa báo cáo và script kiểm tra bổ sung.
- Database/WebsiteOfflineDownloader.db lưu metadata. DownloadedWebsites/{id}/ lưu nội dung. .local/limits.json lưu cấu hình. Sao lưu cả ba khi đã dừng Web. Python/Flask và offline_downloader.sqlite3 cũ độc lập với ứng dụng.
- Chỉ xem qua ứng dụng. JavaScript vẫn được lưu nhưng bị vô hiệu hóa trong iframe. Không mở trực tiếp HTML tải về từ nguồn lạ.

## Phạm vi

HTML cùng hostname, HTTP/HTTPS cổng chuẩn, tối đa 200 trang, 2.000 tài nguyên, 15 MiB mỗi phản hồi và 250 MiB mỗi bản lưu. Hai worker, hàng đợi tối đa 32. Mạng nội bộ chỉ dành cho giao diện quản lý. Crawler chặn IP nội bộ. Không đăng nhập, không chạy SPA hay vượt CAPTCHA. CSS phức tạp, URL sinh từ JS, nội dung động, liên kết chuyển hostname và tài nguyên ngoài giới hạn có thể thiếu. Khi khởi động lại, job dở chuyển Interrupted và cần tải lại.

[Hướng dẫn LAN và demo](Documents/SETUP_GUIDE.md) · [Kiến trúc](Documents/ARCHITECTURE.md) · [ERD](Documents/DATABASE_DESIGN.md) · [Kết quả kiểm thử](Testing/FINAL_REPORT.md) · [Slide PowerPoint](Documents/WebVault.pptx)

# Kết quả bàn giao · 01/01/2027

Windows, .NET SDK 8.0.428, ASP.NET Core MVC net8.0, EF Core SQLite 8.0.34. Các báo cáo Phase 1 và 2 là lịch sử. Bản bàn giao dùng SQLite và chạy migration khi khởi động.

| Phase | Kết quả thực tế |
|---|---|
| 3 | Sáu Razor View biên dịch. 4/4 test nền đạt. Kiểm thử giao diện thực hiện ở Phase 8. |
| 4 | BFS, kiểm tra địa chỉ, robots. Sửa lỗi tuple và cảnh báo xUnit, build sạch, 14/14 đạt. |
| 5 | Đọc lại bản lưu từ thư mục tạm, kiểm tra liên kết hai chiều, CSS ảnh, traversal. 15/15 đạt. |
| 6 | Tạo và áp dụng InitialSQLite. 16/16 đạt. Kiểm tra worker, hủy, HTTP 403, redirect tới localhost, hai bản tải cùng URL, cascade. MVC trả HTTP 200. |
| 7 | 16/16 đạt. Dashboard truy cập qua 192.168.100.70 cổng 15084 trên chính máy chủ. Không thay đổi firewall. |
| 8 | Debug và Release đều build 0 lỗi, 0 cảnh báo và 24/24 xUnit đạt. dotnet ef migrations has-pending-model-changes không phát hiện chênh lệch. ZIP giải nén và chạy DLL trả HTTP 200 với SQLite sẵn sàng. |

## Kiểm thử tích hợp

- Testing/LiveSmoke.ps1 dùng database riêng. Lần đầu mạng sandbox bị chặn. Chạy lại với quyền mạng đã tải example.org, trả preview 200 có CSP sandbox và xóa được bản lưu.
- Testing/browser_check.py chạy Chrome headless với Playwright, database tạm, 3 trang, 8 tài nguyên. Cài đặt lưu thành công, URL 127.0.0.1 bị từ chối. Tìm kiếm không khớp trả trạng thái trống. Xác nhận xóa và hủy tác vụ hoạt động. Dashboard không tràn ngang ở chiều rộng 390 px.
- Lần kiểm tra đầu dùng selector h1 không có trên trang ví dụ. Đã đổi sang kiểm tra title và nội dung body. Đã sửa đường dẫn dự phòng của font bị bỏ qua. Lần chạy cuối example.org đạt Completed, 1 HTML, 1 JS, 2.541 byte, 0 lỗi. JS không chạy trong khung sandbox.
- books.toscrape.com đạt Partial vì chạm giới hạn trang và tài nguyên, 3 HTML, 3 CSS, 5 ảnh, 392.702 byte. Chặn yêu cầu trình duyệt ra ngoài máy chủ thử rồi nhấp liên kết đến p1.html. Trang, CSS và ảnh đều trả 200 qua /preview/. Không tính đây là ngắt Internet vật lý.
- Test bổ sung kiểm tra timeout, giới hạn byte, redirect lặp, HTTP 403/404/500 và lỗi robots. VSTest thông báo dùng thư mục tạm do thiếu VSTEST_ARTIFACTS_DIRECTORY, không có test bị bỏ qua.

Ảnh từ phiên thử thật có tại [Dashboard](Dashboard.png) và [Preview](Preview.png).

## Tái hiện

Từ thư mục dự án, dùng [README](../README.md) để build Debug. Chạy từng script PowerShell trong tiến trình riêng. Không chạy song song với server đang dùng cùng DB.

```powershell
dotnet build Source/WebsiteOfflineDownloader.sln -c Release
dotnet test Source/WebsiteOfflineDownloader.sln -c Release --no-build
powershell -NoProfile -File Testing/Phase2Smoke.ps1
powershell -NoProfile -File Testing/LiveSmoke.ps1
powershell -NoProfile -File Testing/LanSmoke.ps1 -Address 192.168.100.70
```

Thay IPv4 thực khi chạy LanSmoke. LiveSmoke và browser_check cần Internet và nội dung nguồn có thể thay đổi. Bài kiểm tra trình duyệt bổ sung dùng Python 3.11, Playwright 1.66.1 và Chrome. Tạo slide bằng Documents/create_slides.py với python-pptx 1.0.2. Ứng dụng không phụ thuộc Python.

## Phần chưa nghiệm thu

- BLOCKED vì chưa có máy khách vật lý thứ hai. Cần chạy [kịch bản LAN](../Documents/SETUP_GUIDE.md) và ghi lại IP, firewall, thao tác, khả năng đọc khi ngắt WAN.
- Chưa kiểm tra tải đồng thời dài hạn, symlink/reparse point thực trên Windows, mất điện giữa thao tác xóa và khôi phục từ backup. Chưa thử nghiệm hộp thoại PowerPoint trên máy chiếu. Đã mở lại 8 slide bằng python-pptx.
- Phạm vi website tĩnh, không bảo đảm web động, CSS đặc biệt, tài nguyên cần đăng nhập hoặc nội dung tạo bởi script. Không triển khai công khai. Kiểm tra robots hỗ trợ nhóm user-agent, allow, disallow, wildcard, ký hiệu cuối chuỗi và crawl-delay cơ bản.

# Chạy ứng dụng và demo LAN

Thực hiện các lệnh restore, build và test trong [README](../README.md) trên máy chủ. Chỉ máy chủ cần .NET và quyền ghi Database, DownloadedWebsites và .local. Các tệp CSS/JS giao diện được phục vụ cục bộ.

## Máy chủ

1. Chọn LAN riêng tin cậy. HTTP không mã hóa, ứng dụng chưa có tài khoản. Mọi máy truy cập được có thể xem, tải và xóa dữ liệu. Không chuyển tiếp cổng ra Internet.
2. Chạy ipconfig và ghi IPv4 của card LAN đang dùng. Máy kiểm tra có địa chỉ 192.168.100.70, địa chỉ này có thể đổi. Dừng bản chạy local trước khi chuyển chế độ.
3. Mở PowerShell tại thư mục dự án và chạy

```powershell
$env:Hosting__Urls = "http://0.0.0.0:5000"
dotnet run --project Source/WebsiteOfflineDownloader.Web --no-build --no-launch-profile
```

4. Nếu Windows Firewall chặn kết nối và được phép quản trị, chỉ mở TCP 5000 trên mạng Private cho LocalSubnet. Có thể tạo rule tạm trong PowerShell quản trị và gỡ sau demo.

```powershell
New-NetFirewallRule -Name WebVaultDemo -DisplayName WebVaultDemo -Direction Inbound -Action Allow -Protocol TCP -LocalPort 5000 -Profile Private -RemoteAddress LocalSubnet
```

## Máy khách vật lý

Dùng trình duyệt đến http://192.168.100.70:5000 với IPv4 thực của máy chủ. Không dùng localhost trên máy khách. Không chia sẻ file SQLite. Nếu truy cập lỗi, kiểm tra hai máy cùng mạng, profile Private, firewall, cổng và chế độ client isolation của Wi-Fi.

```powershell
Test-NetConnection 192.168.100.70 -Port 5000
```

## Kịch bản nghiệm thu

- Chụp IPv4 hai máy và màn hình trình duyệt có URL máy chủ. Từ máy khách nhập URL nội bộ để xác nhận bị từ chối.
- Đặt giới hạn nhỏ theo README. Thử tải https://example.org/ rồi mở Chi tiết. Thử một website tĩnh nhiều trang cho phép tải, ví dụ https://books.toscrape.com/ ở độ sâu 2. Giới hạn thấp có thể cho Partial. Để demo tải đủ, dùng website nhỏ được phép và đặt giới hạn cao hơn số tệp.
- Quan sát tiến trình trên hai máy. Hủy một job khác. Kiểm tra bản lưu trước không bị ghi đè.
- Ngắt riêng Internet bên ngoài, giữ kết nối LAN. Tải lại khung xem, nhấp liên kết đến trang con đã lưu và đối chiếu ảnh/CSS. Ghi kết quả thực vào biên bản.
- Xóa riêng bản thử từ máy khách, xác nhận máy chủ cập nhật thư viện. Dừng Web rồi gỡ rule nếu đã tạo.

```powershell
Remove-NetFirewallRule -Name WebVaultDemo
```

## Chẩn đoán

Khi gặp Failed, đọc lỗi trong Chi tiết. robots.txt trả 404 được xử lý như không có quy tắc, lỗi kết nối hoặc 5xx sẽ chặn tải. Không tắt kiểm tra SSL hoặc nới bảo vệ IP để thử. Với lỗi database, kiểm tra biến môi trường, đường dẫn và quyền ghi. Sau khi khởi động lại, tải lại trang để nhận token biểu mẫu mới.

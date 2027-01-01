# KIẾN TRÚC HỆ THỐNG — WEBSITE OFFLINE DOWNLOADER

## 1. Kiến trúc phân lớp và cấu trúc solution

Solution đặt dưới `Source/` và gồm ba project:

- **WebsiteOfflineDownloader.Web:** ASP.NET Core MVC, controllers, Razor Views, static files, API, cấu hình hosting, DI, EF Core persistence và migrations.
- **WebsiteOfflineDownloader.Core:** mô hình nghiệp vụ, interfaces, URL processing, crawler, parser, asset downloader, link rewriter và storage service. Không đặt nghiệp vụ crawl trong controller.
- **WebsiteOfflineDownloader.Tests:** xUnit unit/service/integration tests và fixture.

```text
workspace root/
├─ Source/
│  ├─ WebsiteOfflineDownloader.sln
│  ├─ WebsiteOfflineDownloader.Web/
│  │  ├─ Controllers/  Views/  wwwroot/  Data/Migrations/
│  │  └─ Program.cs  appsettings.json
│  ├─ WebsiteOfflineDownloader.Core/
│  │  ├─ Crawler/  Models/  Storage/
│  │  └─ WebsiteOfflineDownloader.Core.csproj
│  └─ WebsiteOfflineDownloader.Tests/
│     ├─ Unit/  Integration/  Fixtures/
│     └─ WebsiteOfflineDownloader.Tests.csproj
├─ Database/ (thiết kế và script migration SQLite)
├─ DownloadedWebsites/ (snapshot trên ổ đĩa server)
├─ Documents/
└─ Testing/
```

`Source/` là nơi chứa solution; không tạo một project root khác lồng trong workspace. Scaffold Python/Flask hiện có được giữ nguyên, không ghi đè trong Giai đoạn 1.

## 2. Sơ đồ thành phần

```mermaid
flowchart LR
    C1[Trình duyệt máy 1] -->|HTTP LAN :5000| W[ASP.NET Core MVC]
    C2[Trình duyệt máy 2] -->|HTTP LAN :5000| W
    W -->|validate, dispatch, query| CORE[Core services]
    W -->|EF Core 8| DB[(SQLite trên máy chủ)]
    CORE --> Q[Channel bounded]
    Q --> BG[BackgroundService worker]
    BG -->|HttpClient, SSRF guard| SITE[Website nguồn HTTP/HTTPS]
    BG -->|ghi file| FS[(DownloadedWebsites)]
    BG -->|counters/log/state| DB
    W -->|preview route đã giới hạn| FS
```

Máy khách chỉ kết nối MVC qua HTTP; không kết nối trực tiếp SQLite. SQLite không cần mở cổng cho client trong luồng ứng dụng.

## 3. Module và trách nhiệm

### Project Web

- HomeController nhận biểu mẫu, trả Razor và JSON tại /Home/Status/{id}. PreviewController kiểm tra IManifest trước khi phục vụ nội dung.
- Services/Downloads là BackgroundService với Channel dung lượng 32 và hai worker. Mỗi lần tải có scope DI và token hủy riêng. Queue ở bộ nhớ, metadata và trạng thái lưu ở SQLite. Job dở chuyển Interrupted sau restart.
- Library thực hiện truy vấn và xóa. Preferences lưu cấu hình mới ngoài wwwroot. WebsiteOfflineDbContext quản lý các bảng, migration và kiểm tra manifest.

### Project Core

- Crawler/Network.cs chứa Policy, Robots và Source triển khai ISource. HttpClient kết nối tới IP đã kiểm tra và xử lý thủ công các redirect.
- Crawler/Engine.cs điều phối BFS, chuẩn hóa, chống lặp và báo cáo tiến trình. HtmlAgilityPack đọc trang.
- Storage/Archive.cs triển khai IArchive, ánh xạ URL sang tên phẳng, phân tích CSS bằng AngleSharp.Css và thay URL phổ biến bằng biểu thức chính quy. Disk giới hạn truy cập theo ID và tên do ứng dụng sinh.
- Models/Snapshot.cs định nghĩa Website, CrawlJob, DownloadedFile và Limits.

## 4. Mô hình Client–Server cho hai máy vật lý

```mermaid
sequenceDiagram
    participant B as Browser máy 2
    participant W as MVC server máy 1
    participant Q as Job queue/worker
    participant S as Website nguồn
    participant D as SQLite
    participant F as Snapshot storage
    B->>W: POST URL + depth (antiforgery)
    W->>D: Tạo Website/CrawlJob trạng thái Queued
    W->>Q: Enqueue job
    W-->>B: Trả WebsiteId/URL tiến trình
    loop Mỗi 1–2 giây
        B->>W: GET trạng thái WebsiteId
        W->>D: Đọc counters/status/log
        W-->>B: JSON tiến trình thật
    end
    Q->>S: HTTP(S) fetch qua SSRF guard
    Q->>F: Lưu HTML/assets và rewrite
    Q->>D: Cập nhật counters và terminal state
    B->>W: Mở preview theo WebsiteId + relative path
    W->>F: Kiểm tra containment và đọc file
    W-->>B: Phục vụ snapshot đã sandbox
```

Kestrel bind `0.0.0.0:5000`; máy khách mở `http://<IPv4-LAN-của-máy-1>:5000`. Chỉ mở TCP 5000 trên firewall profile Private. MVP không có tài khoản, nên chỉ dùng LAN tin cậy; mọi client trong LAN có thể gửi/hủy/xóa tác vụ. Không expose SQLite cho LAN.

## 5. Luồng crawler

1. Controller xác thực model/antiforgery, tạo Website và CrawlJob ở trạng thái `Queued`, sau đó gửi request vào queue bounded.
2. Worker đổi job sang `Running`, tạo thư mục snapshot theo ID và lấy service scope/DbContext riêng.
3. URL validator chỉ cho HTTP/HTTPS, chặn IP nội bộ/nguy hiểm và kiểm tra robots. Redirect được xử lý thủ công, kiểm tra ở từng hop.
4. BFS bắt đầu ở `(rootUrl, depth=0)`. Chỉ page HTML cùng hostname gốc được đưa vào queue; page chỉ enqueue khi depth còn trong giới hạn.
5. Parser trích CSS/JS/ảnh/font. Tài nguyên từ CDN public có thể tải qua cùng SSRF/size checks, nhưng HTML từ asset host không được crawl.
6. Dedupe dùng tập canonical URL riêng cho page/resource. Request có giới hạn timeout/bytes/rate/concurrency và token hủy.
7. Storage ghi file bằng tên an toàn; LinkRewriter đổi href/src và CSS `url()` sang relative local path từ vị trí file đích.
8. Worker cập nhật SQLite counters/log/status bằng transaction ngắn. Kết thúc ở `Completed`, `Partial`, `Failed`, `Cancelled` hoặc `Interrupted`.
9. Browser polling API 1–2 giây; phần trăm là ước tính vì số trang phát hiện có thể tăng, counters và terminal state là số liệu chính.

## 6. Preview, lưu trữ và database

- `Websites.LocalPath` và `DownloadedFiles.LocalPath` chỉ chứa đường dẫn tương đối do server sinh, không nhận path từ client.
- Preview nhận `WebsiteId` và relative file path; server canonicalize path và xác nhận nằm dưới snapshot root, từ chối traversal/reparse-point escape.
- Nội dung tải về không tin cậy. Preview phải dùng iframe sandbox/CSP hoặc origin cô lập để JavaScript trên snapshot không có quyền gọi API quản trị cùng origin.
- SQLite lưu Websites, CrawlJobs, DownloadedFiles; file bytes lưu ở `DownloadedWebsites/`.
- `DbContext` scoped, không dùng chung giữa worker threads; worker mở scope riêng cho mỗi job. Migration quản lý schema.
- Xóa DB và file system không có transaction chung; storage service phải xác minh path và có trạng thái/cleanup có thể phục hồi.

## 7. Chính sách an toàn

- Tắt auto redirect trong `HttpClientHandler`/`SocketsHttpHandler`; validate HTTP(S), DNS/IP và hostname ở từng redirect.
- Chặn loopback, private, link-local, multicast/reserved và metadata destinations. Phải pin IP đã kiểm tra bằng handler tùy chỉnh để giảm DNS TOCTOU.
- Áp connect/request timeout, response stream byte cap, page/resource/site cap, redirect cap, bounded queue, concurrency và per-host delay.
- Không gửi cookie/credentials của người dùng tới website nguồn; không vượt login/CAPTCHA/paywall/anti-bot.
- SQL connection string nằm trong user secrets/environment/server secret store; không commit password hay trả về browser.
- Dùng antiforgery cho mutation; GET chỉ đọc; không trả stack trace/path/secret cho client.

## 8. Quy ước tích hợp

- Phase 3 dựng sáu Razor Views và trạng thái trống. Chỉ bật thao tác khi đã nối dịch vụ thật. Phase 6 nghiệm thu luồng đầy đủ. Settings lưu giới hạn hợp lệ trong cấu hình riêng ngoài wwwroot cho job mới. Chỉ đọc đường dẫn và cổng từ cấu hình máy chủ.
- Preview chỉ đọc file đã tải theo manifest. Áp dụng CSP sandbox cả khi mở trực tiếp, iframe sandbox không cấp quyền script, form hay điều hướng cấp trên. Chặn kết nối ra ngoài và vô hiệu hóa liên kết chưa tải. Lưu JS để bảo toàn tài nguyên.
- Nhật ký dùng ILogger. API đọc tóm tắt lỗi và hoạt động gần nhất từ metadata trong ba bảng.

# REQUIREMENTS — WEBSITE OFFLINE DOWNLOADER

## 1. Mục đích và tác nhân

Ứng dụng ASP.NET Core MVC chạy trên máy chủ Windows. Trình duyệt trên server hoặc máy khách cùng LAN gửi yêu cầu; server thực hiện crawl và lưu snapshot lên ổ đĩa. Tác nhân gồm người dùng LAN, MVC server/job worker, website nguồn, SQLite và file storage.

## 2. Yêu cầu chức năng

| ID | Yêu cầu |
| --- | --- |
| FR01 | Nhận URL, chỉ chấp nhận HTTP/HTTPS, chuẩn hóa URL và báo lỗi đầu vào/truy cập rõ ràng. |
| FR02 | Tải HTML URL gốc ở depth 0 và lưu entry page thành `index.html`. |
| FR03 | Trích anchor links; crawl HTML cùng hostname gốc theo BFS, cấu hình depth 0/1/2, không enqueue depth 3. |
| FR04 | Loại scheme không phải HTTP(S), link `mailto/tel/javascript`, fragment-only và file không phải trang HTML khỏi page queue. |
| FR05 | Chuẩn hóa trước so sánh; dùng set/hash để phân biệt enqueued, fetched và failed URL; không tải duplicate page/resource hai lần trong một snapshot. |
| FR06 | Tải stylesheet, JavaScript ngoài, ảnh và font/tài nguyên CSS được hỗ trợ. Asset host công khai ngoài hostname được phép nếu qua cùng security policy; không crawl HTML từ asset host. |
| FR07 | Parse HTML bằng HtmlAgilityPack, CSS bằng AngleSharp.Css; resolve CSS URL theo URL stylesheet nguồn. |
| FR08 | Viết lại href nội bộ, stylesheet/script/image src, `srcset`/`picture` nếu khả thi và CSS `url()` thành relative local path; giữ anchor fragment hợp lệ. |
| FR09 | Lưu mỗi lần tải trong thư mục snapshot riêng dưới `DownloadedWebsites/`; tạo metadata có source URL, thời gian, status, depth và counters. DB chỉ lưu metadata/file index, không lưu blob website. |
| FR10 | Tạo job qua request MVC/API nhưng thực thi ở `BackgroundService`/bounded queue; controller chỉ validate/dispatch. |
| FR11 | API polling 1–2 giây cung cấp status, current URL, discovered/downloaded pages, CSS/JS/images, duplicates, errors, percent estimate, start/completion times và logs cần thiết. |
| FR12 | Hủy job qua cancellation token; dừng network/queue an toàn, ghi terminal state và dọn/giữ partial snapshot theo policy. |
| FR13 | Dashboard hiển thị thống kê truy vấn DB thật: websites, pages, files, size và recent activity. |
| FR14 | Website management hỗ trợ list/search/detail/preview/delete và thống kê dung lượng. ZIP là optional sau MVP. |
| FR15 | Offline preview phục vụ file qua server, giới hạn trong website ID/path; không cho client truyền filesystem path tùy ý. |
| FR16 | Settings hiển thị và validate các giới hạn/timeout/storage policy; path không thể vượt storage root. |
| FR17 | Client computer 2 có thể truy cập server computer 1 qua IPv4 LAN; job và file được lưu trên server. |
| FR18 | SQLite + EF Core 8 migrations lưu Websites, CrawlJobs, DownloadedFiles với quan hệ/khóa ngoại, trạng thái và counters. |

## 3. Yêu cầu phi chức năng và bảo mật

- **Nền tảng:** C#/.NET 8, ASP.NET Core MVC/Razor, DI, `HttpClient`, `BackgroundService`, SQLite/EF Core 8, HtmlAgilityPack, AngleSharp.Css, xUnit.
- **SSRF:** chỉ HTTP(S); block loopback/private/link-local/multicast/reserved/metadata IP; validate DNS answers và từng redirect; auto redirect tắt; limit redirect count. Chỉ kết nối tới IP đã kiểm tra.
- **Limits đề xuất:** 200 HTML pages/snapshot, 2,000 tài nguyên, 15 MiB/response, 250 MiB/snapshot, 5 redirects, connect timeout 10s, request timeout 30s, tối đa 2 jobs đồng thời; được chỉnh trong settings nhưng hard cap backend giữ nguyên.
- **Filesystem:** path chỉ do server sinh; chuẩn hóa và xác nhận canonical path vẫn là descendant của snapshot root trước create/read/delete/preview; không cho symlink/reparse-point escape; không tải executable.
- **Network etiquette:** robots `Disallow` được tôn trọng; robots 404 không có policy, timeout/network/5xx fail-closed; tôn trọng crawl-delay; không bypass login/CAPTCHA/access controls.
- **Concurrency:** channel bounded, số worker hữu hạn, `DbContext`/service scope mới mỗi job, file naming collision-safe, cancel propagated tới `HttpClient`.
- **MVC security:** DataAnnotations/server validation, antiforgery trên mutation, GET không thay đổi trạng thái, CSP/sandbox cho preview, exception không lộ đường dẫn/server secrets.
- **LAN:** bind `0.0.0.0:5000`; mở Windows Firewall chỉ Private profile. MVP không có account; mọi thiết bị trên LAN tin cậy có thể submit/delete. HTTP không dùng ngoài LAN.
- **Truy cập database:** chỉ ứng dụng ASP.NET Core trên máy chủ kết nối SQLite. Trình duyệt máy khách không kết nối trực tiếp SQLite; thông tin kết nối không được gửi xuống browser hoặc commit vào repo.
- **Reliability:** một resource lỗi không làm dừng cả job; status terminal chính xác; job đang chạy khi process restart đánh `Interrupted`, không giả vờ resume.
- **UI:** desktop-oriented, responsive fallback, màu xanh/trắng/xám, sidebar, cards, tables, progress và trạng thái empty/loading/error; tất cả nút hiển thị phải nối backend thật.

## 4. Các màn hình

1. Dashboard: tổng website/page/resource/storage và recent jobs từ DB.
2. Download Website: URL, depth 0/1/2, limits, validate và enqueue.
3. Download Progress: status/counters/log/current URL, polling 1–2s, cancel.
4. Downloaded Websites: search/list/status/size/detail/preview/delete.
5. Website Details and Offline Preview: metadata, kết quả/lỗi, cây file và preview giới hạn.
6. Settings: host/port, storage root, timeout, page/byte/job limits; chỉ cấu hình server-side hợp lệ.

## 5. Tiêu chí nghiệm thu

- Depth 0 chỉ root; depth 1 thêm link từ root; depth 2 thêm link từ depth 1; không request page depth 3.
- Lặp URL/asset chỉ tải một lần; mỗi snapshot có mapping ổn định và không ghi đè snapshot khác.
- Local preview mở trang/tài nguyên đã hỗ trợ khi ngắt Internet; missing/dynamic resource được ghi rõ.
- Invalid URL, blocked IP/redirect, timeout, 403/404/500, cancel và giới hạn được ghi state/log tương ứng.
- Preview/delete traversal test không đọc/xóa file ngoài snapshot root.
- Worker chạy ngoài MVC request, poll phản ánh dữ liệu thật, cancel không treo job.
- EF migration tạo schema SQLite và khóa ngoại đúng; tải hai website giữ dữ liệu độc lập.
- LAN acceptance phải dùng hai máy vật lý; không coi hai tab trên cùng máy là test LAN.
- Không ghi test PASS khi chưa chạy và lưu bằng chứng.

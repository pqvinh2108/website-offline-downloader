# THIẾT KẾ CƠ SỞ DỮ LIỆU — WEBSITE OFFLINE DOWNLOADER

## 1. Hệ quản trị và cách triển khai

EF Core 8 SQLite dùng file mới Database/WebsiteOfflineDownloader.db ngoài wwwroot trên server. Giữ nguyên offline_downloader.sqlite3. Có ba bảng nghiệp vụ ngoài lịch sử migration EF. File tải nằm ở DownloadedWebsites.

## 2. Mô hình quan hệ

```mermaid
erDiagram
    Websites ||--|| CrawlJobs : "được tạo bởi"
    Websites ||--o{ DownloadedFiles : "chứa"

    Websites {
        TEXT Id PK
        TEXT Domain
        TEXT OriginalUrl
        TEXT LocalPath UK
        TEXT Status
        INTEGER Depth
        TEXT CreatedAtUtc
        TEXT CompletedAtUtc
    }
    CrawlJobs {
        TEXT Id PK
        TEXT WebsiteId FK, UK
        TEXT Status
        TEXT CurrentUrl
        INTEGER DownloadedPages
        INTEGER DuplicateCount
        INTEGER ErrorCount
        REAL ProgressPercent
    }
    DownloadedFiles {
        INTEGER Id PK
        TEXT WebsiteId FK
        TEXT OriginalUrl
        TEXT LocalPath
        TEXT FileType
        INTEGER FileSizeBytes
    }
```

Mỗi lần submit tạo một `Website` (đại diện snapshot riêng) và một `CrawlJob`; quan hệ 1:1 dùng unique FK `CrawlJobs.WebsiteId`. Tải lại cùng domain tạo snapshot/job mới, không ghi đè. Nếu sau này cần nhiều lần thử cho cùng snapshot, phải đổi cardinality và migration có chủ đích.

## 3. Bảng `Websites`

| Cột | Kiểu SQLite | Ràng buộc/ý nghĩa |
| --- | --- | --- |
| `Id` | `TEXT` | PK, sinh ở server |
| `Domain` | `TEXT` | Hostname chuẩn hóa; index, không unique |
| `OriginalUrl` | `TEXT` | URL gốc đã validate |
| `LocalPath` | `TEXT` | Relative path dưới storage root; unique, không nhận từ client |
| `Status` | `TEXT` | Queued, Running, Completed, Partial, Failed, Cancelled, Interrupted |
| `Depth` | `INTEGER` | Chỉ nhận 0, 1 hoặc 2 |
| `TotalPages` | `INTEGER` | Counter không âm |
| `TotalCss` | `INTEGER` | Counter không âm |
| `TotalJavaScript` | `INTEGER` | Counter không âm |
| `TotalImages` | `INTEGER` | Counter không âm |
| `TotalFiles` | `INTEGER` | Counter không âm |
| `TotalSizeBytes` | `INTEGER` | Tổng dung lượng, không âm |
| `CreatedAtUtc` | `TEXT` | UTC, bắt buộc |
| `CompletedAtUtc` | `TEXT` | UTC, nullable khi chưa terminal |

## 4. Bảng `CrawlJobs`

| Cột | Kiểu SQLite | Ràng buộc/ý nghĩa |
| --- | --- | --- |
| `Id` | `TEXT` | PK |
| `WebsiteId` | `TEXT` | FK `Websites.Id`, unique trong MVP, cascade delete |
| `Status` | `TEXT` | Cùng enum trạng thái job |
| `Depth` | `INTEGER` | Depth yêu cầu 0–2 |
| `CurrentUrl` | `TEXT` | URL đang xử lý, nullable; redact query nhạy cảm ở log/UI |
| `DiscoveredPages` | `INTEGER` | Số HTML page phát hiện, không âm |
| `DownloadedPages` | `INTEGER` | Số page tải thành công, không âm |
| `DuplicateCount` | `INTEGER` | URL/resource duplicate bỏ qua, không âm |
| `ErrorCount` | `INTEGER` | Lỗi fetch/parse/write, không âm |
| `ProgressPercent` | `REAL` | Ước lượng 0–100 |
| `CancelRequested` | `INTEGER` | Cờ yêu cầu hủy |
| `StartedAtUtc` | `TEXT` | Nullable trước khi worker nhận job |
| `CompletedAtUtc` | `TEXT` | Nullable trước terminal state |
| `ErrorSummary` | `TEXT` | Tóm tắt lỗi terminal; chi tiết ở log |

## 5. Bảng `DownloadedFiles`

| Cột | Kiểu SQLite | Ràng buộc/ý nghĩa |
| --- | --- | --- |
| `Id` | `INTEGER` | PK |
| `WebsiteId` | `TEXT` | FK `Websites.Id`, cascade delete |
| `OriginalUrl` | `TEXT` | URL canonical đã tải/thử tải |
| `LocalPath` | `TEXT` | Relative path trong snapshot |
| `FileType` | `TEXT` | html/css/javascript/image/font/other |
| `FileSizeBytes` | `INTEGER` | Không âm; 0 nếu failed/skipped |
| `Status` | `TEXT` | Downloaded, Failed, Skipped |
| `Sha256` | `TEXT` | Hash tùy chọn để đối chiếu bytes |

Unique indexes `(WebsiteId, OriginalUrl)` và `(WebsiteId, LocalPath)`; index `WebsiteId, FileType`. Dedupe chính vẫn dựa canonical URL trong service; unique constraint là lớp bảo vệ dữ liệu cuối.

## 6. Ràng buộc

NOT NULL trừ trường nullable, Sha256 và đường dẫn file chưa tải. CHECK yêu cầu LocalPath khi Downloaded, depth 0–2, cờ hủy 0/1, phần trăm 0–100, bộ đếm và byte không âm, trạng thái và loại file thuộc danh sách quy định. GUID sinh trên server, UTC dạng ISO 8601. CHECK length giới hạn URL 2048 và đường dẫn 1024 ký tự.

Tạo website và job cùng transaction. Cập nhật trạng thái và tổng số trong transaction ngắn, không giữ khóa trong khi tải mạng. Lỗi tóm tắt ở ErrorSummary, chi tiết qua ILogger.

## 7. Index, constraint và dữ liệu

- `Websites`: index `(CreatedAtUtc DESC)`, `(Status)`, `(Domain)`; unique `(LocalPath)`.
- `CrawlJobs`: unique `(WebsiteId)`, index `(Status)`, `(StartedAtUtc)`.
- `DownloadedFiles`: unique `(WebsiteId, OriginalUrl)`, unique `(WebsiteId, LocalPath)`, index `(WebsiteId, FileType)`.
- FK cascade xóa bản ghi con. Xóa file trên disk cần qua `IWebsiteStorage`, kiểm tra path containment và có chiến lược phục hồi nếu thao tác DB/file system lệch nhau.
- Dùng parameterized EF queries; không nối chuỗi SQL từ user input.

## 8. EF Core migrations và triển khai

- `WebsiteOfflineDbContext` ở Web persistence layer; migration được tạo trong `Data/Migrations/`.
- Phase 2 kiểm tra kết nối. Phase 6 tạo migration, chạy dotnet ef database update trên DB thử nghiệm với Foreign Keys=True, kiểm tra foreign_key_check, unique, CHECK và cascade.
- Kiểm tra xóa một snapshot không ảnh hưởng bản tải khác cùng URL. Sao lưu DB và thư mục khi worker dừng.

using System.ComponentModel.DataAnnotations;
namespace WebsiteOfflineDownloader.Core.Models;
public class Limits
{
    [Range(1, 200)] public int Pages { get; set; } = 200;
    [Range(1, 2000)] public int Assets { get; set; } = 2000;
    [Range(1, 250)] public int MiB { get; set; } = 250;
    [Range(1, 30)] public int Seconds { get; set; } = 30;
}
public class Website
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OriginalUrl { get; set; } = "";
    public string Domain { get; set; } = "";
    public string LocalPath { get; set; } = "";
    public int Depth { get; set; }
    public int TotalPages { get; set; }
    public int TotalCss { get; set; }
    public int TotalJavaScript { get; set; }
    public int TotalImages { get; set; }
    public int TotalFiles { get; set; }
    public long TotalSizeBytes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public string Status { get; set; } = "Queued";
    public CrawlJob Job { get; set; } = new();
    public List<DownloadedFile> Files { get; set; } = new();
    public bool Active => Status is "Queued" or "Running";
}
public class CrawlJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WebsiteId { get; set; }
    public string Status { get; set; } = "Queued";
    public string? CurrentUrl { get; set; }
    public string? ErrorSummary { get; set; }
    public int Depth { get; set; }
    public int DiscoveredPages { get; set; }
    public int DownloadedPages { get; set; }
    public int DuplicateCount { get; set; }
    public int ErrorCount { get; set; }
    public double ProgressPercent { get; set; }
    public bool CancelRequested { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

}
public class DownloadedFile
{
    public long Id { get; set; }
    public Guid WebsiteId { get; set; }
    public string OriginalUrl { get; set; } = "";
    public string LocalPath { get; set; } = "";
    public string FileType { get; set; } = "";
    public string Status { get; set; } = "Downloaded";
    public long FileSizeBytes { get; set; }
    public string? Sha256 { get; set; }

}

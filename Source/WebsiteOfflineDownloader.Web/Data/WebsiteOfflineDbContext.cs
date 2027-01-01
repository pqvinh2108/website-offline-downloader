using Microsoft.EntityFrameworkCore;
using WebsiteOfflineDownloader.Core.Models;
using WebsiteOfflineDownloader.Web.Controllers;
namespace WebsiteOfflineDownloader.Web.Data;

public sealed class WebsiteOfflineDbContext(DbContextOptions<WebsiteOfflineDbContext> options) : DbContext(options), IManifest
{
    public DbSet<Website> Websites => Set<Website>();
    public DbSet<CrawlJob> CrawlJobs => Set<CrawlJob>();
    public DbSet<DownloadedFile> DownloadedFiles => Set<DownloadedFile>();
    public async Task<bool> CheckConnectionAsync(CancellationToken ct) =>
        await Database.SqlQueryRaw<int>("SELECT 1 AS Value").SingleAsync(ct) == 1;
    public Task<bool> Has(Guid id, string name, CancellationToken ct) =>
        DownloadedFiles.AnyAsync(f => f.WebsiteId == id && f.LocalPath == name && f.Status == "Downloaded", ct);
    protected override void OnModelCreating(ModelBuilder model)
    {
        const string status = "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 10";
        var sites = model.Entity<Website>();
        sites.HasIndex(s => s.LocalPath).IsUnique();
        sites.HasIndex(s => s.Domain);
        sites.HasIndex(s => s.CreatedAtUtc);
        sites.HasIndex(s => s.Status);
        sites.HasOne(s => s.Job).WithOne().HasForeignKey<CrawlJob>(j => j.WebsiteId).OnDelete(DeleteBehavior.Cascade);
        sites.HasMany(s => s.Files).WithOne().HasForeignKey(f => f.WebsiteId).OnDelete(DeleteBehavior.Cascade);
        sites.ToTable(t => t.HasCheckConstraint("CK_Websites", status + " AND length(OriginalUrl) BETWEEN 1 AND 2048 AND length(LocalPath) BETWEEN 1 AND 1024 AND min(TotalPages,TotalFiles,TotalCss,TotalJavaScript,TotalImages,TotalSizeBytes)>=0"));
        var jobs = model.Entity<CrawlJob>();
        jobs.HasIndex(j => j.Status);
        jobs.HasIndex(j => j.StartedAtUtc);
        jobs.ToTable(t => t.HasCheckConstraint("CK_Jobs", status + " AND CancelRequested IN (0,1) AND ProgressPercent BETWEEN 0 AND 100 AND min(DiscoveredPages,DownloadedPages,DuplicateCount,ErrorCount)>=0"));
        var files = model.Entity<DownloadedFile>();
        files.HasIndex(f => new { f.WebsiteId, f.LocalPath }).IsUnique();
        files.HasIndex(f => new { f.WebsiteId, f.OriginalUrl }).IsUnique();
        files.HasIndex(f => new { f.WebsiteId, f.FileType });
        files.ToTable(t => t.HasCheckConstraint("CK_Files", "FileSizeBytes>=0 AND length(OriginalUrl) BETWEEN 1 AND 2048 AND length(LocalPath) BETWEEN 1 AND 1024 AND Status IN ('Downloaded','Skipped','Failed') AND FileType IN ('html','css','image','javascript','font','other')"));
    }
}

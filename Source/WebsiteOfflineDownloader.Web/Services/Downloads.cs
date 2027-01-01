using System.Collections.Concurrent;
using System.Threading.Channels;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebsiteOfflineDownloader.Core.Models;
using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Storage;
using WebsiteOfflineDownloader.Web.Data;

namespace WebsiteOfflineDownloader.Web.Services;

public sealed class Preferences(string path)
{
    readonly object gate = new();
    public Limits Read()
    {
        lock (gate)
        {
            try
            {
                var limits = File.Exists(path) ? JsonSerializer.Deserialize<Limits>(File.ReadAllText(path)) : null;
                if (limits is { Pages: >= 1 and <= 200, Assets: >= 1 and <= 2000, MiB: >= 1 and <= 250, Seconds: >= 1 and <= 30 }) return limits;
            }
            catch (JsonException) { }
            return new();
        }
    }
    public void Save(Limits limits)
    {
        lock (gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(limits));
            File.Move(path + ".tmp", path, true);
        }
    }
}

public sealed class Downloads(IServiceScopeFactory scopes, Disk disk, Preferences preferences,
    HttpClient client, ILogger<Downloads> log) : BackgroundService
{
    readonly Channel<(Guid id, Limits limits)> queue = Channel.CreateBounded<(Guid, Limits)>(32);
    readonly ConcurrentDictionary<Guid, CancellationTokenSource> tokens = new();

    public async Task<Guid?> Submit(WebsiteOfflineDbContext db, Uri url, int depth)
    {
        var settings = preferences.Read();
        var site = new Website { Domain = url.IdnHost, OriginalUrl = url.AbsoluteUri, Depth = depth };
        site.Job.Depth = depth;
        site.LocalPath = site.Id.ToString("N");
        db.Websites.Add(site);
        await db.SaveChangesAsync();
        var token = new CancellationTokenSource();
        tokens[site.Id] = token;
        if (queue.Writer.TryWrite((site.Id, settings))) return site.Id;
        tokens.TryRemove(site.Id, out _);
        token.Dispose();
        db.Websites.Remove(site);
        await db.SaveChangesAsync();
        return null;
    }

    public void Cancel(Guid id)
    {
        if (tokens.TryGetValue(id, out var cts))
        {
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
        }
    }

    static void End(Website site, string status)
    {
        site.Status = site.Job.Status = status;
        site.CompletedAtUtc = site.Job.CompletedAtUtc = DateTime.UtcNow;
        site.Job.CurrentUrl = null;
        site.Job.CancelRequested = status == "Cancelled";
        if (status is "Completed" or "Partial") site.Job.ProgressPercent = 100;
    }

    public override async Task StartAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WebsiteOfflineDbContext>();
        await db.Database.MigrateAsync(ct);
        foreach (var site in await db.Websites.Include(s => s.Job).Where(s => s.Status == "Running" || s.Status == "Queued").ToListAsync(ct))
            End(site, "Interrupted");
        await db.SaveChangesAsync(ct);
        await base.StartAsync(ct);
    }

    protected override Task ExecuteAsync(CancellationToken stopping) => Task.WhenAll(Consume(stopping), Consume(stopping));
    async Task Consume(CancellationToken stopping)
    {
        await foreach (var (id, limits) in queue.Reader.ReadAllAsync(stopping))
        {
            using var user = tokens[id];
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(user.Token, stopping);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<WebsiteOfflineDbContext>();
                var site = await db.Websites.Include(s => s.Job).SingleAsync(s => s.Id == id);
                site.Status = site.Job.Status = "Running";
                site.Job.StartedAtUtc = DateTime.UtcNow;
                var state = new CrawlState(site, limits, () => db.SaveChangesAsync());
                try
                {
                    linked.Token.ThrowIfCancellationRequested();
                    var folder = disk.Folder(id);
                    if (Directory.Exists(folder)) throw new IOException("Storage collision");
                    Directory.CreateDirectory(folder);
                    await new Engine(new Source(client, limits), new Archive(disk, state), state).Run(linked.Token);
                    linked.Token.ThrowIfCancellationRequested();
                    End(site, site.TotalPages == 0 ? "Failed" : site.Job.ErrorCount > 0 ? "Partial" : "Completed");
                }
                catch (OperationCanceledException) when (linked.IsCancellationRequested)
                {
                    End(site, user.IsCancellationRequested ? "Cancelled" : "Interrupted");
                }
                catch (Exception e)
                {
                    log.LogWarning("Job {Id} failed ({Type})", id, e.GetType().Name);
                    state.Error(e);
                    End(site, "Failed");
                }
                await db.SaveChangesAsync();
            }
            catch (Exception e)
            {
                log.LogError("Cannot persist job {Id} ({Type})", id, e.GetType().Name);
                await using var recovery = scopes.CreateAsyncScope();
                try
                {
                    var db = recovery.ServiceProvider.GetRequiredService<WebsiteOfflineDbContext>();
                    var site = await db.Websites.Include(s => s.Job).SingleAsync(s => s.Id == id);
                    End(site, "Failed");
                    site.Job.ErrorSummary = "Không thể ghi dữ liệu.";
                    await db.SaveChangesAsync();
                }
                catch (Exception) { log.LogError("Job {Id} needs recovery", id); }
            }
            finally { tokens.TryRemove(id, out _); }
        }
    }
}

public sealed class Library(WebsiteOfflineDbContext db, Disk disk)
{
    public Task<List<Website>> List(string? q = null)
    {
        var query = db.Websites.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(s => s.OriginalUrl.ToLower().Contains(q.Trim().ToLower()));
        return query.OrderByDescending(s => s.CreatedAtUtc).ToListAsync();
    }
    public Task<Website?> Find(Guid? id, bool files = false)
    {
        var query = db.Websites.AsNoTracking().Include(s => s.Job).AsQueryable();
        if (files) query = query.Include(s => s.Files);
        if (id != null) return query.FirstOrDefaultAsync(s => s.Id == id);
        return query.OrderByDescending(s => s.Status == "Running" || s.Status == "Queued").ThenByDescending(s => s.CreatedAtUtc).FirstOrDefaultAsync();
    }
    public async Task<bool> Delete(Guid id)
    {
        var site = await db.Websites.FindAsync(id);
        if (site == null || site.Active || site.LocalPath != id.ToString("N")) return false;
        var folder = disk.Folder(id);
        var trash = folder + ".deleting";
        var moved = Directory.Exists(folder);
        if (moved) Directory.Move(folder, trash);
        try
        {
            db.Websites.Remove(site);
            await db.SaveChangesAsync();
        }
        catch
        {
            if (moved) Directory.Move(trash, folder);
            throw;
        }
        if (moved) Directory.Delete(trash, true);
        return true;
    }
}

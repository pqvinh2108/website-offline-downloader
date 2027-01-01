using HtmlAgilityPack;
using WebsiteOfflineDownloader.Core.Models;
using System.Text;

namespace WebsiteOfflineDownloader.Core.Crawler;

public interface IArchive
{
    Task Page(Uri key, Uri basis, HtmlDocument html, CancellationToken ct);
    Task Finish(ISource source, CancellationToken ct);
}

public sealed class CrawlState(Website site, Limits limits, Func<Task> report)
{
    public Website Site => site;
    public Limits Limits => limits;
    public CrawlJob Job => site.Job;
    public Task Report() => report();
    public void Error(Exception ex)
    {
        Job.ErrorCount++;
        Job.ErrorSummary = ex switch
        {
            InvalidDataException => ex.Message,
            OperationCanceledException => "Hết thời gian chờ.",
            HttpRequestException h when h.StatusCode != null => $"HTTP {(int)h.StatusCode}",
            HttpRequestException => "Không thể kết nối hoặc địa chỉ bị chặn.",
            _ => "Không thể xử lý một tệp."
        };
    }
    public static string Decode(Payload p)
    {
        try { return Encoding.GetEncoding(p.Charset?.Trim('"') ?? "utf-8").GetString(p.Bytes); }
        catch (ArgumentException) { return Encoding.UTF8.GetString(p.Bytes); }
    }
    public static Uri? Resolve(Uri basis, string raw)
    {
        try { return Policy.Url(HtmlEntity.DeEntitize(raw), basis); }
        catch (Exception e) when (e is InvalidDataException or UriFormatException or ArgumentException) { return null; }
    }
}

public sealed class Engine(ISource source, IArchive archive, CrawlState state)
{
    public async Task Run(CancellationToken ct)
    {
        var root = Policy.Url(state.Site.OriginalUrl);
        var queue = new Queue<(Uri url, int depth)>();
        var known = new HashSet<string>(StringComparer.Ordinal);
        var done = new HashSet<string>(StringComparer.Ordinal);
        var job = state.Job;
        var pageLimit = false;
        void Add(Uri uri, int depth)
        {
            if (known.Contains(uri.AbsoluteUri)) { job.DuplicateCount++; return; }
            if (job.DiscoveredPages >= state.Limits.Pages)
            {
                if (!pageLimit)
                {
                    state.Error(new InvalidDataException("Đạt giới hạn số trang."));
                    pageLimit = true;
                }
                return;
            }
            known.Add(uri.AbsoluteUri);
            queue.Enqueue((uri, depth));
            job.DiscoveredPages++;
        }
        Add(root, 0);
        while (queue.TryDequeue(out var entry))
        {
            ct.ThrowIfCancellationRequested();
            var (url, depth) = entry;
            if (!done.Add(url.AbsoluteUri)) { job.DuplicateCount++; continue; }
            job.CurrentUrl = url.GetLeftPart(UriPartial.Path);
            await state.Report();
            try
            {
                var p = await source.Get(url, root.IdnHost, ct);
                if (p.Mime is not ("text/html" or "application/xhtml+xml") || p.Bytes.Length == 0)
                    throw new InvalidDataException("Trang không phải HTML.");
                done.Add(p.Url.AbsoluteUri);
                var doc = new HtmlDocument { OptionMaxNestedChildNodes = 256 };
                doc.LoadHtml(CrawlState.Decode(p));
                var basis = CrawlState.Resolve(p.Url, doc.DocumentNode.SelectSingleNode("//base[@href]")?.GetAttributeValue("href", "") ?? "") ?? p.Url;
                if (depth < state.Site.Depth)
                    foreach (var a in doc.DocumentNode.Descendants("a"))
                    {
                        var raw = a.GetAttributeValue("href", "").Trim();
                        if (raw.StartsWith('#')) continue;
                        var link = CrawlState.Resolve(basis, raw);
                        if (link != null && link.IdnHost == root.IdnHost && Path.GetExtension(link.AbsolutePath).ToLowerInvariant() is not
                            (".pdf" or ".zip" or ".jpg" or ".png" or ".gif" or ".exe" or ".js" or ".css" or ".mp4"))
                            Add(link, depth + 1);
                    }
                await archive.Page(url, basis, doc, ct);
                job.DownloadedPages++;
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                state.Error(e);
                if (depth == 0) return;
            }
            job.ProgressPercent = 60d * (job.DiscoveredPages - queue.Count) / job.DiscoveredPages;
            await state.Report();
        }
        await archive.Finish(source, ct);
    }
}

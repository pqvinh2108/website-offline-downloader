using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Css.Parser;
using HtmlAgilityPack;

namespace WebsiteOfflineDownloader.Core.Storage;

public class Disk(string root)
{
    public string Folder(Guid id)
    {
        var folder = Path.Combine(root, id.ToString("N"));
        RejectLink(root);
        RejectLink(folder);
        return folder;
    }
    static void RejectLink(string path)
    {
        if ((Directory.Exists(path) || File.Exists(path)) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Invalid storage path");
    }
    public string FilePath(Guid id, string name)
    {
        if (!Regex.IsMatch(name, @"\A[a-z0-9]+\.[a-z0-9]+\z")) throw new InvalidDataException("Tên tệp không hợp lệ.");
        var path = Path.Combine(Folder(id), name);
        RejectLink(path);
        return path;
    }
}

public sealed class Archive(Disk disk, CrawlState state) : IArchive
{
    readonly Dictionary<string, string> local = new(StringComparer.Ordinal);
    readonly HashSet<string> assets = new(StringComparer.Ordinal);
    readonly Queue<(Uri url, string type)> pending = new();
    readonly List<(Uri url, Uri basis, string name)> pages = new();
    readonly List<(Uri url, Uri basis, string name)> styles = new();
    Website Site => state.Site;
    string PathFor(string name) => disk.FilePath(Site.Id, name);
    static readonly Regex CssUrls = new("""(?i)(?:url\(\s*|@import\s+)(?<q>['"]?)(?<url>[^'")\s]+)\k<q>""", RegexOptions.None, TimeSpan.FromSeconds(1));

    string Map(Uri basis, string raw, string type, bool collect)
    {
        if (raw.StartsWith('#')) return raw;
        if (raw.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) && type == "image") return raw;
        var u = CrawlState.Resolve(basis, raw);
        if (u == null) return "#";
        if (collect && type != "html")
        {
            if (assets.Count < state.Limits.Assets && assets.Add(u.AbsoluteUri)) pending.Enqueue((u, type));
            else if (assets.Contains(u.AbsoluteUri)) state.Job.DuplicateCount++;
            else if (state.Job.ErrorSummary != "Đạt giới hạn tài nguyên.") state.Error(new InvalidDataException("Đạt giới hạn tài nguyên."));
        }
        var fragment = raw.IndexOf('#');
        return local.TryGetValue(u.AbsoluteUri, out var name) ? name + (fragment < 0 ? "" : raw[fragment..]) : "#";
    }

    string Css(Uri basis, string css, bool collect)
    {
        return CssUrls.Replace(css, m =>
        {
            var g = m.Groups["url"];
            var type = m.Value.StartsWith('@') || g.Value.Split('?')[0].EndsWith(".css", StringComparison.OrdinalIgnoreCase) ? "css" : "image";
            var pos = g.Index - m.Index;
            var link = Map(basis, g.Value, type, collect);
            if (!collect && link == "#") link = "data:,";
            return m.Value[..pos] + link + m.Value[(pos + g.Length)..];
        });
    }

    void Transform(HtmlDocument doc, Uri basis, bool collect)
    {
        foreach (var node in doc.DocumentNode.Descendants().Where(n => n.NodeType == HtmlNodeType.Element).ToArray())
        {
            var tag = node.Name;
            if (tag is "base" or "frame" or "frameset" or "iframe" or "object" or "embed" || tag == "meta" && node.Attributes["http-equiv"] != null)
            { if (!collect) node.Remove(); continue; }
            if (tag == "style")
            {
                var css = Css(basis, node.InnerHtml, collect);
                if (!collect) node.InnerHtml = css;
            }
            foreach (var a in node.Attributes.ToArray())
            {
                var raw = (a.Value ?? "").Trim();
                string? value = null;
                if (a.Name == "style") value = Css(basis, raw, collect);
                else if (a.Name == "srcset") value = string.Join(", ", raw.Split(',').Select(x =>
                {
                    var parts = x.Trim().Split(' ', 2);
                    return Map(basis, parts[0], "image", collect) + (parts.Length == 2 ? " " + parts[1] : "");
                }));
                else if (a.Name is "src" or "poster" or "background")
                    value = Map(basis, raw, tag == "script" ? "javascript" : "image", collect);
                else if (a.Name == "href" && tag == "link")
                {
                    var rel = node.GetAttributeValue("rel", "").ToLowerInvariant();
                    value = rel.Contains("stylesheet") ? Map(basis, raw, "css", collect) : rel.Contains("icon") ? Map(basis, raw, "image", collect) : "#";
                }
                else if (a.Name == "href") value = Map(basis, raw, "html", collect);
                if (collect) continue;
                if (value == "#" && a.Name != "href") node.Attributes.Remove(a);
                else if (value != null) a.Value = value;
                else if (a.Name.StartsWith("on") || a.Name is "integrity" or "crossorigin" or "target" or "ping" or "action" or "formaction" or "srcdoc" or "download") node.Attributes.Remove(a);
            }
        }
        if (!collect)
        {
            var head = doc.DocumentNode.SelectSingleNode("//head");
            if (head?.SelectSingleNode("meta[@charset]") is { } charset) charset.SetAttributeValue("charset", "utf-8");
            else head?.PrependChild(HtmlNode.CreateNode("<meta charset=\"utf-8\">"));
        }
    }
    public async Task Page(Uri key, Uri basis, HtmlDocument html, CancellationToken ct)
    {
        var name = pages.Count == 0 ? "index.html" : $"p{pages.Count}.html";
        Transform(html, basis, true);
        await File.WriteAllTextAsync(PathFor(name), html.DocumentNode.OuterHtml, ct);
        pages.Add((key, basis, name));
        local[key.AbsoluteUri] = name;
    }

    static (string type, string ext) Classify(Payload p, string kind) => p.Mime switch
    {
        "text/css" => ("css", "css"),
        "text/javascript" or "application/javascript" or "application/x-javascript" => ("javascript", "js"),
        "image/png" => ("image", "png"),
        "image/jpeg" => ("image", "jpg"),
        "image/webp" => ("image", "webp"),
        "image/gif" => ("image", "gif"),
        "image/svg+xml" => ("image", "svg"),
        "image/avif" => ("image", "avif"),
        "image/x-icon" or "image/vnd.microsoft.icon" => ("image", "ico"),
        "font/woff2" => ("font", "woff2"),
        "font/woff" or "application/font-woff" => ("font", "woff"),
        "font/ttf" => ("font", "ttf"),
        "font/otf" => ("font", "otf"),
        "application/octet-stream" when Path.GetExtension(p.Url.AbsolutePath) is ".woff" or ".woff2" or ".ttf" or ".otf" => ("font", Path.GetExtension(p.Url.AbsolutePath)[1..]),
        _ => throw new InvalidDataException("Loại tài nguyên không hỗ trợ.")
    };

    async Task Save(Uri url, string name, string type, byte[] data, CancellationToken ct)
    {
        if (Site.TotalSizeBytes + data.Length > state.Limits.MiB * 1048576L) throw new InvalidDataException("Vượt dung lượng lưu.");
        var temp = PathFor("t" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await File.WriteAllBytesAsync(temp, data, ct);
            File.Move(temp, PathFor(name), true);
        }
        finally { File.Delete(temp); }
        Site.Files.Add(new() { OriginalUrl = url.AbsoluteUri, LocalPath = name, FileType = type, FileSizeBytes = data.Length, Sha256 = Convert.ToHexString(SHA256.HashData(data)) });
        Site.TotalFiles++;
        Site.TotalSizeBytes += data.Length;
        switch (type)
        {
            case "html": Site.TotalPages++; break;
            case "image": Site.TotalImages++; break;
            case "css": Site.TotalCss++; break;
            case "javascript": Site.TotalJavaScript++; break;
        }
    }

    public async Task Finish(ISource source, CancellationToken ct)
    {
        var index = 0;
        while (pending.TryDequeue(out var item))
        {
            ct.ThrowIfCancellationRequested();
            var (url, kind) = item;
            if (local.ContainsKey(url.AbsoluteUri)) continue;
            state.Job.CurrentUrl = url.GetLeftPart(UriPartial.Path);
            try
            {
                var p = await source.Get(url, null, ct);
                var (type, ext) = Classify(p, kind);
                var name = $"r{++index}.{ext}";
                if (type == "css")
                {
                    var css = CrawlState.Decode(p);
                    var sheet = new CssParser().ParseStyleSheet(css);
                    foreach (var rule in sheet.Rules)
                        Css(p.Url, rule.CssText, true);
                    // Preserve syntax not understood by the parser, including custom properties.
                    var duplicates = state.Job.DuplicateCount;
                    Css(p.Url, css, true);
                    state.Job.DuplicateCount = duplicates;
                    await File.WriteAllTextAsync(PathFor(name), css, ct);
                    styles.Add((url, p.Url, name));
                }
                else await Save(url, name, type, p.Bytes, ct);
                local[url.AbsoluteUri] = name;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested) { state.Error(ex); }
            state.Job.ProgressPercent = 60 + 30d * (assets.Count - pending.Count) / assets.Count;
            await state.Report();
        }
        foreach (var (url, basis, name) in styles)
        {
            var css = await File.ReadAllTextAsync(PathFor(name), ct);
            await Save(url, name, "css", Encoding.UTF8.GetBytes(Css(basis, css, false)), ct);
        }
        foreach (var (url, basis, name) in pages)
        {
            var doc = new HtmlDocument { OptionMaxNestedChildNodes = 256 };
            doc.LoadHtml(await File.ReadAllTextAsync(PathFor(name), ct));
            Transform(doc, basis, false);
            await Save(url, name, "html", Encoding.UTF8.GetBytes(doc.DocumentNode.OuterHtml), ct);
        }
    }
}

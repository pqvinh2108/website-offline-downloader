using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Models;
using HtmlAgilityPack;
using System.Text;
namespace WebsiteOfflineDownloader.Tests.Unit;
public class CrawlTests : ISource, IArchive
{
    readonly List<string> order = new();
    public Task<Payload> Get(Uri url, string? host, CancellationToken ct)
    {
        order.Add(url.AbsolutePath);
        var links = url.AbsolutePath switch { "/" => new[] { "a", "b", "a#x" }, "/a" => ["c"], "/c" => ["3"], _ when int.TryParse(url.AbsolutePath.TrimStart('/'), out var n) && n <= 10 => [(n + 1).ToString()], _ => ["/"] };
        return Task.FromResult(new Payload(url, "text/html", Encoding.UTF8.GetBytes(string.Join("", links.Select(l => $"<a href='{l}'>go</a>")))));
    }
    Task IArchive.Page(Uri key, Uri basis, HtmlDocument html, CancellationToken ct) => Task.CompletedTask;
    Task IArchive.Finish(ISource source, CancellationToken ct) => Task.CompletedTask;
    [Theory, InlineData(0, 1), InlineData(1, 3), InlineData(2, 4), InlineData(5, 7), InlineData(10, 12)]
    public async Task Breadth(int depth, int count)
    {
        var site = new Website { OriginalUrl = "https://example.org", Depth = depth };
        await new Engine(this, this, new(site, new(), () => Task.CompletedTask)).Run(default);
        Assert.Equal(new[] { "/", "/a", "/b", "/c" }.Concat(Enumerable.Range(3, 8).Select(n => $"/{n}")).Take(count), order);
    }
    [Theory, InlineData("http://localhost"), InlineData("http://127.1"), InlineData("http://[::ffff:192.168.1.1]"), InlineData("file:///c:/"), InlineData("http://169.254.169.254"), InlineData("http://10.0.0.2")]
    public void Block(string url) => Assert.Throws<InvalidDataException>(() => Policy.Url(url));
    [Fact]
    public void RobotRules()
    {
        var rules = new Robots("User-agent: *\nDisallow: /a*\nAllow: /abc$");
        Assert.False(rules.Allows("/abcd"));
        Assert.True(rules.Allows("/abc"));
    }
}

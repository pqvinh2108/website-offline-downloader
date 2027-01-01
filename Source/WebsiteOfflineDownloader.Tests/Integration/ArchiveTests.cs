using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Storage;
using WebsiteOfflineDownloader.Core.Models;
using System.Text;
namespace WebsiteOfflineDownloader.Tests.Integration;

public class ArchiveTests
{
    class Fixture : ISource
    {
        public Task<Payload> Get(Uri url, string? host, CancellationToken ct)
        {
            var (mime, body) = url.AbsolutePath switch
            {
                "/" => ("text/html", "<link rel='stylesheet' href='/a/site.css'><a href='child#title'>go</a><img src='logo.png'>"),
                "/child" => ("text/html", "<a href='/'>home</a>"),
                "/a/site.css" => ("text/css", "body {background:url(../logo.png)}"),
                "/logo.png" => ("image/png", "fixture"),
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new Payload(url, mime, Encoding.UTF8.GetBytes(body)));
        }
    }
    [Fact]
    public async Task OfflineRoundtrip()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var site = new Website { OriginalUrl = "https://example.org", Depth = 2 };
            var disk = new Disk(root.FullName);
            Directory.CreateDirectory(disk.Folder(site.Id));
            var state = new CrawlState(site, new(), () => Task.CompletedTask);
            await new Engine(new Fixture(), new Archive(disk, state), state).Run(default);
            Assert.Equal(4, site.TotalFiles);
            Assert.Equal(0, site.Job.ErrorCount);
            string Read(string name) => File.ReadAllText(disk.FilePath(site.Id, name));
            Assert.Contains("p1.html#title", Read("index.html"));
            Assert.Contains("index.html", Read("p1.html"));
            Assert.Contains("r2.png", Read("r1.css"));
            Assert.Throws<InvalidDataException>(() => disk.FilePath(site.Id, "../outside.html"));
        }
        finally { root.Delete(true); }
    }
}

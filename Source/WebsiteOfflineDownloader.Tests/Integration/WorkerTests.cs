using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WebsiteOfflineDownloader.Core.Storage;
using WebsiteOfflineDownloader.Web.Data;
using WebsiteOfflineDownloader.Web.Services;
namespace WebsiteOfflineDownloader.Tests.Integration;
public class WorkerTests
{
    sealed class Fixture : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path == "/robots.txt") return new(HttpStatusCode.NotFound);
            if (path == "/wait") await Task.Delay(Timeout.Infinite, ct);
            if (path == "/redirect") return new(HttpStatusCode.Found) { Headers = { Location = new Uri("http://localhost/") } };
            if (path == "/error") return new(HttpStatusCode.Forbidden);
            return new(HttpStatusCode.OK) { Content = new StringContent("<a href='/page'>next</a>", System.Text.Encoding.UTF8, "text/html") };
        }
    }
    [Fact]
    public async Task MigrationWorkerAndCascade()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = new ServiceCollection().AddWebsiteDatabase("Data Source=test.db;Pooling=False", dir.FullName).BuildServiceProvider();
            var disk = new Disk(dir.FullName);
            using var client = new HttpClient(new Fixture());
            using var worker = new Downloads(provider.GetRequiredService<IServiceScopeFactory>(), disk,
                new Preferences(Path.Combine(dir.FullName, "limits.json")), client, NullLogger<Downloads>.Instance);
            await worker.StartAsync(default);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<WebsiteOfflineDbContext>();
            var library = new Library(db, disk);
            async Task<Guid> Run(string path, string expected)
            {
                var id = (await worker.Submit(db, new Uri("https://example.org/" + path), 1))!.Value;
                db.ChangeTracker.Clear();
                for (int i = 0; i < 150; i++)
                {
                    var s = (await library.Find(id))!;
                    if (path == "wait" && s.Status == "Running") worker.Cancel(id);
                    if (!s.Active) { Assert.Equal(expected, s.Status); return id; }
                    await Task.Delay(50);
                }
                throw new TimeoutException();
            }
            var a = await Run("", "Completed");
            var b = await Run("", "Completed");
            Assert.Equal(2, (await library.Find(a, true))!.Files.Count);
            Assert.True(await library.Delete(a));
            Assert.False(await db.CrawlJobs.AnyAsync(j => j.WebsiteId == a));
            Assert.False(await db.Has(a, "index.html", default));
            Assert.True(await db.Has(b, "index.html", default));
            Assert.True(File.Exists(disk.FilePath(b, "index.html")));
            await Run("wait", "Cancelled");
            await Run("redirect", "Failed");
            await Run("error", "Failed");
            await worker.StopAsync(default);
        }
        finally { dir.Delete(true); }
    }
}

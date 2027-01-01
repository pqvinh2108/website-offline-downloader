using System.Net;
using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Models;
namespace WebsiteOfflineDownloader.Tests.Unit;
public class NetworkTests
{
    class Remote(string robots, int code) : HttpMessageHandler
    {
        public int Requests;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            if (req.RequestUri!.AbsolutePath == "/robots.txt")
                return new(robots == "failure" ? HttpStatusCode.InternalServerError : HttpStatusCode.OK) { Content = new StringContent(robots) };
            Requests++;
            if (code == 0) await Task.Delay(Timeout.Infinite, ct);
            if (code == 302) return new(HttpStatusCode.Found) { Headers = { Location = new Uri("/loop", UriKind.Relative) } };
            return new((HttpStatusCode)code) { Content = new ByteArrayContent(new byte[1048577]) };
        }
    }
    [Theory, InlineData("User-agent: *\nDisallow: /secret"), InlineData("failure")]
    public async Task FailClosed(string robots)
    {
        var h = new Remote(robots, 200);
        using var client = new HttpClient(h);
        var source = new Source(client, new Limits());
        await Assert.ThrowsAnyAsync<Exception>(() => source.Get(new Uri("https://example.org/secret"), null, default));
        Assert.Equal(0, h.Requests);
    }
    [Theory, InlineData(403), InlineData(404), InlineData(500), InlineData(200), InlineData(302), InlineData(0)]
    public async Task ResponseLimits(int code)
    {
        var h = new Remote("", code);
        using var client = new HttpClient(h);
        var source = new Source(client, new Limits { Seconds = 1, MiB = 1 });
        var ex = await Record.ExceptionAsync(() => source.Get(new Uri("https://example.org/"), null, default));
        Assert.Equal(code == 302 ? 6 : 1, h.Requests);
        if (code == 0) Assert.IsAssignableFrom<OperationCanceledException>(ex);
        else if (code is 200 or 302) Assert.IsType<InvalidDataException>(ex);
        else Assert.Equal((HttpStatusCode)code, Assert.IsType<HttpRequestException>(ex).StatusCode);
    }
}

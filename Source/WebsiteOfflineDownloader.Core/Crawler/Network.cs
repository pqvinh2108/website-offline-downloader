using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace WebsiteOfflineDownloader.Core.Crawler;

public static class Policy
{
    public static Uri Url(string raw, Uri? basis = null)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 2048 || raw.Contains('\\') ||
            !Uri.TryCreate(basis, raw.Trim(), out var u) || !u.IsAbsoluteUri ||
            u.Scheme is not ("http" or "https") || !u.IsDefaultPort || u.UserInfo != "" ||
            u.AbsoluteUri.Length > 2048 || u.HostNameType is not (UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6))
            throw new InvalidDataException("URL HTTP/HTTPS không hợp lệ hoặc cổng không được phép.");
        var host = u.IdnHost.TrimEnd('.');
        if (host.Length == 0 || host.Length > 253) throw new InvalidDataException("Tên miền không hợp lệ.");
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var ip) && !Public(ip)))
            throw new InvalidDataException("Không cho phép địa chỉ nội bộ.");
        return new Uri(u.GetLeftPart(UriPartial.Query));
    }

    public static bool Public(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        if (b.Length == 16)
            return (b[0] & 224) == 32 && !(b[0] == 32 && (b[1] == 2 ||
                (b[1] == 1 && (b[2] < 2 || b[2] == 13 && b[3] == 184)))) && !(b[0] == 63 && b[1] == 255);
        return b[0] is not (0 or 10 or 127 or >= 224)
            && !(b[0] == 100 && b[1] is >= 64 and <= 127)
            && !(b[0] == 169 && b[1] == 254)
            && !(b[0] == 172 && b[1] is >= 16 and <= 31)
            && !(b[0] == 192 && b[1] is 0 or 168 or 88)
            && !(b[0] == 198 && b[1] is 18 or 19 or 51)
            && !(b[0] == 203 && b[1] == 0 && b[2] == 113)
            && !ip.Equals(IPAddress.Parse("168.63.129.16"));
    }

    public static HttpClient Client()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            MaxResponseHeadersLength = 64,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = async (ctx, ct) =>
            {
                var ips = await Dns.GetHostAddressesAsync(ctx.DnsEndPoint.Host, ct);
                if (ips.Length == 0 || ips.Any(ip => !Public(ip))) throw new HttpRequestException("Blocked DNS");
                foreach (var ip in ips.OrderBy(i => i.AddressFamily))
                {
                    var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    try
                    {
                        await socket.ConnectAsync(ip, ctx.DnsEndPoint.Port, ct);
                        return new NetworkStream(socket, true);
                    }
                    catch { socket.Dispose(); ct.ThrowIfCancellationRequested(); }
                }
                throw new HttpRequestException("Connection failed");
            }
        };
        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("WebVault/1.0");
        return client;
    }
}

public record Payload(Uri Url, string Mime, byte[] Bytes, string? Charset = null);
public interface ISource
{
    Task<Payload> Get(Uri url, string? pageHost, CancellationToken ct);
}

public sealed class Source(HttpClient client, Models.Limits limits) : ISource
{
    readonly Dictionary<string, Robots> rules = new();
    readonly Dictionary<string, DateTime> next = new();
    long left = limits.MiB * 1048576L;
    public Task<Payload> Get(Uri url, string? pageHost, CancellationToken ct) => Read(url, pageHost, false, ct);

    async Task<Payload> Read(Uri url, string? host, bool robots, CancellationToken ct)
    {
        for (int hop = 0; hop <= 5; hop++)
        {
            ct.ThrowIfCancellationRequested();
            url = Policy.Url(url.AbsoluteUri);
            if (host != null && url.IdnHost != host) throw new InvalidDataException("Chuyển hướng khác tên miền.");
            var origin = url.GetLeftPart(UriPartial.Authority);
            if (!robots)
            {
                if (!rules.TryGetValue(origin, out var policy))
                {
                    rules[origin] = new Robots("User-agent: *\nDisallow: /");
                    var data = await Read(new Uri(origin + "/robots.txt"), null, true, ct);
                    policy = new Robots(System.Text.Encoding.UTF8.GetString(data.Bytes));
                    rules[origin] = policy;
                }
                if (!policy.Allows(url.PathAndQuery)) throw new InvalidDataException("robots.txt từ chối truy cập.");
                var wait = next.GetValueOrDefault(origin) - DateTime.UtcNow;
                if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);
                next[origin] = DateTime.UtcNow.AddSeconds(policy.Delay);
            }
            if (left <= 0) throw new InvalidDataException("Đã hết dung lượng tải.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(limits.Seconds));
            var token = timeout.Token;
            using var res = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            if ((int)res.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                url = Policy.Url(res.Headers.Location?.OriginalString ?? "", url);
                continue;
            }
            if (robots && res.StatusCode == HttpStatusCode.NotFound) return new(url, "text/plain", []);
            res.EnsureSuccessStatusCode();
            var h = res.Content.Headers;
            long cap = Math.Min(left, robots ? 512 * 1024 : 15 * 1048576);
            if (h.ContentLength > cap || h.ContentEncoding.Count != 0) throw new InvalidDataException("Tệp quá lớn hoặc mã hóa không hỗ trợ.");
            await using var stream = await res.Content.ReadAsStreamAsync(token);
            using var output = new MemoryStream();
            var buffer = new byte[32768];
            int n;
            while ((n = await stream.ReadAsync(buffer, token)) > 0)
            {
                left -= n;
                if (output.Length + n > cap) throw new InvalidDataException("Vượt giới hạn byte.");
                output.Write(buffer, 0, n);
            }
            return new(url, h.ContentType?.MediaType?.ToLowerInvariant() ?? "", output.ToArray(), h.ContentType?.CharSet);
        }
        throw new InvalidDataException("Quá 5 lần chuyển hướng.");
    }
}

public sealed class Robots
{
    readonly List<(string pattern, bool allow, int rank)> rules = new();
    public double Delay { get; private set; } = 0.5;
    public Robots(string text)
    {
        var groups = new List<(List<string> agents, List<(string key, string value)> entries)>();
        foreach (var line in text.TrimStart('\uFEFF').Split('\n'))
        {
            var pair = line.Split('#')[0].Split(':', 2);
            if (pair.Length != 2) continue;
            var key = pair[0].Trim().ToLowerInvariant();
            var value = pair[1].Trim();
            if (key == "user-agent")
            {
                if (groups.Count == 0 || groups[^1].entries.Count > 0) groups.Add((new(), new()));
                groups[^1].agents.Add(value.ToLowerInvariant());
            }
            else if (groups.Count > 0) groups[^1].entries.Add((key, value));
        }
        var agent = groups.Any(g => g.agents.Contains("webvault")) ? "webvault" : "*";
        foreach (var (k, v) in groups.Where(g => g.agents.Contains(agent)).SelectMany(g => g.entries))
        {
            if (k == "crawl-delay" && double.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, out var d) && d > Delay)
                Delay = d;
            if (k is "allow" or "disallow" && v.Length > 0)
                rules.Add(("^" + Regex.Escape(Uri.UnescapeDataString(v.TrimEnd('$'))).Replace("\\*", ".*") + (v.EndsWith('$') ? "$" : ""), k == "allow", v.Replace("*", "").Length));
        }
    }
    public bool Allows(string path) => Delay <= 60 && rules.OrderByDescending(r => r.rank).ThenByDescending(r => r.allow)
        .FirstOrDefault(r => Regex.IsMatch(Uri.UnescapeDataString(path), r.Item1, RegexOptions.None, TimeSpan.FromMilliseconds(50)), ("", true, 0)).Item2;
}

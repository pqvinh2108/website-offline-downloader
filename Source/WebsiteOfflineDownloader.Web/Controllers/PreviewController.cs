using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using WebsiteOfflineDownloader.Core.Storage;
namespace WebsiteOfflineDownloader.Web.Controllers;

public interface IManifest
{
    Task<bool> Has(Guid id, string name, CancellationToken ct);
}
public sealed class PreviewController(IManifest manifest, Disk disk) : Controller
{
    static readonly FileExtensionContentTypeProvider Types = new();
    [HttpGet("/preview/{id:guid}/{name}")]
    public async Task<IActionResult> Show(Guid id, string name, CancellationToken ct)
    {
        if (!await manifest.Has(id, name, ct)) return NotFound();
        var path = disk.FilePath(id, name);
        if (!System.IO.File.Exists(path)) return NotFound();
        Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; form-action 'none'; base-uri 'none'; frame-ancestors 'self'";
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!Types.TryGetContentType(name, out var mime)) mime = "application/octet-stream";
        if (name.EndsWith(".html")) mime = "text/html; charset=utf-8";
        if (name.EndsWith(".css")) mime = "text/css; charset=utf-8";
        if (mime.Contains("font") || mime.Contains("woff")) Response.Headers.AccessControlAllowOrigin = "*";
        return PhysicalFile(path, mime);
    }
}

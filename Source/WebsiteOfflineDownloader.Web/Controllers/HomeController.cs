using Microsoft.AspNetCore.Mvc;
using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Models;
using WebsiteOfflineDownloader.Web.Data;
using WebsiteOfflineDownloader.Web.Models;
using WebsiteOfflineDownloader.Web.Services;
namespace WebsiteOfflineDownloader.Web.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class HomeController(WebsiteOfflineDbContext db, Library library, Downloads downloads, Preferences settings) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.Ready = await db.CheckConnectionAsync(ct);
        return View(await library.List());
    }
    [HttpGet] public IActionResult Download() => View();
    [HttpPost]
    public async Task<IActionResult> Download(string? url, int depth)
    {
        ViewBag.Url = url;
        if (!ModelState.IsValid || depth is < 0 or > 10) ModelState.AddModelError("", "Độ sâu phải từ 0 đến 10.");
        else try
            {
                var uri = Policy.Url(url ?? "");
                var id = await downloads.Submit(db, uri, depth);
                if (id != null) return RedirectToAction(nameof(Progress), new { id });
                ModelState.AddModelError("", "Hàng đợi đầy. Vui lòng thử lại sau.");
            }
            catch (Exception ex) when (ex is InvalidDataException or UriFormatException or ArgumentException)
            {
                ModelState.AddModelError("", "Vui lòng nhập URL HTTP hoặc HTTPS công khai với cổng mặc định.");
            }
        return View();
    }
    public async Task<IActionResult> Library(string? q) => View(await library.List(q));
    public async Task<IActionResult> Details(Guid id) => await library.Find(id, true) is { } s ? View(s) : NotFound();
    public async Task<IActionResult> Progress(Guid? id) => View(await library.Find(id));
    [HttpGet]
    public async Task<IActionResult> Status(Guid id)
    {
        var s = await library.Find(id);
        if (s == null) return NotFound();
        var j = s.Job;
        return Json(new
        {
            s.Status,
            s.Active,
            percent = j.ProgressPercent,
            pages = j.DownloadedPages,
            found = j.DiscoveredPages,
            files = s.TotalFiles,
            bytes = s.TotalSizeBytes,
            css = s.TotalCss,
            images = s.TotalImages,
            js = s.TotalJavaScript,
            latest = j.ErrorSummary,
            duplicates = j.DuplicateCount,
            errors = j.ErrorCount,
            current = j.CurrentUrl,
            details = Url.Action(nameof(Details), new { id })
        });
    }
    [HttpPost]
    public IActionResult Cancel(Guid id)
    {
        downloads.Cancel(id);
        return RedirectToAction(nameof(Progress), new { id });
    }
    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        TempData["Message"] = await library.Delete(id) ? "Đã xóa bản lưu." : "Không thể xóa. Kiểm tra trạng thái tải.";
        return RedirectToAction(nameof(Library));
    }
    [HttpGet] public IActionResult Settings() => View(settings.Read());
    [HttpPost]
    public IActionResult Settings(Limits limits)
    {
        if (!ModelState.IsValid) return View(limits);
        settings.Save(limits);
        TempData["Message"] = "Đã lưu giới hạn cho các lần tải mới.";
        return RedirectToAction(nameof(Settings));
    }
    public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}

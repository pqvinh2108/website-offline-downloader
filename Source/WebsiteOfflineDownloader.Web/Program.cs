using WebsiteOfflineDownloader.Core.Crawler;
using WebsiteOfflineDownloader.Core.Storage;
using WebsiteOfflineDownloader.Web.Controllers;
using WebsiteOfflineDownloader.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using WebsiteOfflineDownloader.Web.Data;
using WebsiteOfflineDownloader.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(builder.Configuration["Hosting:Urls"] ?? "http://0.0.0.0:5000");
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton(_ => Policy.Client());
builder.Services.AddDataProtection().SetApplicationName("WebsiteOfflineDownloader");
builder.Services.Configure<KeyManagementOptions>(options =>
    options.XmlRepository = new ProcessMemoryXmlRepository());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured.");
}

var workspaceRoot = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", ".."));
builder.Services.AddWebsiteDatabase(connectionString, workspaceRoot);

var storageSetting = builder.Configuration["Storage:RootPath"] ?? "DownloadedWebsites";
var storageRoot = Path.IsPathRooted(storageSetting)
    ? Path.GetFullPath(storageSetting)
    : Path.GetFullPath(Path.Combine(workspaceRoot, storageSetting));
Directory.CreateDirectory(storageRoot);
builder.Services.AddSingleton(new StorageOptions { RootPath = storageRoot });

builder.Services.AddSingleton(new Disk(storageRoot));
builder.Services.AddSingleton(new Preferences(builder.Configuration["Storage:LimitsPath"] ?? Path.Combine(workspaceRoot, ".local", "limits.json")));
builder.Services.AddScoped<IManifest>(sp => sp.GetRequiredService<WebsiteOfflineDbContext>());
builder.Services.AddScoped<Library>();
builder.Services.AddSingleton<Downloads>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Downloads>());
var app = builder.Build();

app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

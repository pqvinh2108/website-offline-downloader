namespace WebsiteOfflineDownloader.Web.Models;

public sealed class DashboardViewModel
{
    public required string ProductName { get; init; }
    public required string Framework { get; init; }
    public required string StorageRoot { get; init; }
    public required bool StorageReady { get; init; }
    public required bool DatabaseReady { get; init; }
}

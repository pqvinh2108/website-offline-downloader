using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace WebsiteOfflineDownloader.Web.Data;

public static class WebsiteDatabase
{
    public static IServiceCollection AddWebsiteDatabase(this IServiceCollection services,
        string connectionString, string workspaceRoot)
    {
        var settings = new SqliteConnectionStringBuilder(connectionString) { ForeignKeys = true };
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.DataSource);
        settings.DataSource = Path.GetFullPath(settings.DataSource, workspaceRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(settings.DataSource)!);
        return services.AddDbContext<WebsiteOfflineDbContext>(options =>
            options.UseSqlite(settings.ConnectionString));
    }
}

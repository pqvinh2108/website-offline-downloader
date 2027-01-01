using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebsiteOfflineDownloader.Web.Data;

namespace WebsiteOfflineDownloader.Tests.Integration;

public sealed class SqliteTests
{
    [Fact]
    public async Task UsesWorkspaceFileWithForeignKeysEnabled()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = new ServiceCollection()
                .AddWebsiteDatabase("Data Source=Database/test.db;Pooling=False", root.FullName)
                .BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<WebsiteOfflineDbContext>();
            Assert.True(await db.CheckConnectionAsync(CancellationToken.None));
            Assert.True(File.Exists(Path.Combine(root.FullName, "Database", "test.db")));
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA foreign_keys";
            Assert.Equal(1L, await command.ExecuteScalarAsync());
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

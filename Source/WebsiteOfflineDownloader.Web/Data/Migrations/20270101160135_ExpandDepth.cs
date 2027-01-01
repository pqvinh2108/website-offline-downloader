using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebsiteOfflineDownloader.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandDepth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Websites",
                table: "Websites");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Jobs",
                table: "CrawlJobs");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Websites",
                table: "Websites",
                sql: "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 10 AND length(OriginalUrl) BETWEEN 1 AND 2048 AND length(LocalPath) BETWEEN 1 AND 1024 AND min(TotalPages,TotalFiles,TotalCss,TotalJavaScript,TotalImages,TotalSizeBytes)>=0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Jobs",
                table: "CrawlJobs",
                sql: "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 10 AND CancelRequested IN (0,1) AND ProgressPercent BETWEEN 0 AND 100 AND min(DiscoveredPages,DownloadedPages,DuplicateCount,ErrorCount)>=0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Websites",
                table: "Websites");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Jobs",
                table: "CrawlJobs");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Websites",
                table: "Websites",
                sql: "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 2 AND length(OriginalUrl) BETWEEN 1 AND 2048 AND length(LocalPath) BETWEEN 1 AND 1024 AND min(TotalPages,TotalFiles,TotalCss,TotalJavaScript,TotalImages,TotalSizeBytes)>=0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Jobs",
                table: "CrawlJobs",
                sql: "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 2 AND CancelRequested IN (0,1) AND ProgressPercent BETWEEN 0 AND 100 AND min(DiscoveredPages,DownloadedPages,DuplicateCount,ErrorCount)>=0");
        }
    }
}

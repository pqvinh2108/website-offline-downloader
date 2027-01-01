using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebsiteOfflineDownloader.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSQLite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Websites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OriginalUrl = table.Column<string>(type: "TEXT", nullable: false),
                    Domain = table.Column<string>(type: "TEXT", nullable: false),
                    LocalPath = table.Column<string>(type: "TEXT", nullable: false),
                    Depth = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalPages = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalCss = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalJavaScript = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalImages = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalFiles = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalSizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Websites", x => x.Id);
                    table.CheckConstraint("CK_Websites", "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 2 AND length(OriginalUrl) BETWEEN 1 AND 2048 AND length(LocalPath) BETWEEN 1 AND 1024 AND min(TotalPages,TotalFiles,TotalCss,TotalJavaScript,TotalImages,TotalSizeBytes)>=0");
                });

            migrationBuilder.CreateTable(
                name: "CrawlJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    WebsiteId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    CurrentUrl = table.Column<string>(type: "TEXT", nullable: true),
                    ErrorSummary = table.Column<string>(type: "TEXT", nullable: true),
                    Depth = table.Column<int>(type: "INTEGER", nullable: false),
                    DiscoveredPages = table.Column<int>(type: "INTEGER", nullable: false),
                    DownloadedPages = table.Column<int>(type: "INTEGER", nullable: false),
                    DuplicateCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ProgressPercent = table.Column<double>(type: "REAL", nullable: false),
                    CancelRequested = table.Column<bool>(type: "INTEGER", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrawlJobs", x => x.Id);
                    table.CheckConstraint("CK_Jobs", "Status IN ('Queued','Running','Completed','Partial','Failed','Cancelled','Interrupted') AND Depth BETWEEN 0 AND 2 AND CancelRequested IN (0,1) AND ProgressPercent BETWEEN 0 AND 100 AND min(DiscoveredPages,DownloadedPages,DuplicateCount,ErrorCount)>=0");
                    table.ForeignKey(
                        name: "FK_CrawlJobs_Websites_WebsiteId",
                        column: x => x.WebsiteId,
                        principalTable: "Websites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DownloadedFiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    WebsiteId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OriginalUrl = table.Column<string>(type: "TEXT", nullable: false),
                    LocalPath = table.Column<string>(type: "TEXT", nullable: false),
                    FileType = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    FileSizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    Sha256 = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownloadedFiles", x => x.Id);
                    table.CheckConstraint("CK_Files", "FileSizeBytes>=0 AND length(OriginalUrl) BETWEEN 1 AND 2048 AND length(LocalPath) BETWEEN 1 AND 1024 AND Status IN ('Downloaded','Skipped','Failed') AND FileType IN ('html','css','image','javascript','font','other')");
                    table.ForeignKey(
                        name: "FK_DownloadedFiles_Websites_WebsiteId",
                        column: x => x.WebsiteId,
                        principalTable: "Websites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrawlJobs_StartedAtUtc",
                table: "CrawlJobs",
                column: "StartedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CrawlJobs_Status",
                table: "CrawlJobs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CrawlJobs_WebsiteId",
                table: "CrawlJobs",
                column: "WebsiteId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DownloadedFiles_WebsiteId_FileType",
                table: "DownloadedFiles",
                columns: new[] { "WebsiteId", "FileType" });

            migrationBuilder.CreateIndex(
                name: "IX_DownloadedFiles_WebsiteId_LocalPath",
                table: "DownloadedFiles",
                columns: new[] { "WebsiteId", "LocalPath" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DownloadedFiles_WebsiteId_OriginalUrl",
                table: "DownloadedFiles",
                columns: new[] { "WebsiteId", "OriginalUrl" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Websites_CreatedAtUtc",
                table: "Websites",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Websites_Domain",
                table: "Websites",
                column: "Domain");

            migrationBuilder.CreateIndex(
                name: "IX_Websites_LocalPath",
                table: "Websites",
                column: "LocalPath",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Websites_Status",
                table: "Websites",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrawlJobs");

            migrationBuilder.DropTable(
                name: "DownloadedFiles");

            migrationBuilder.DropTable(
                name: "Websites");
        }
    }
}

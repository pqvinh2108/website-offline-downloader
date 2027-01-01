# Rà soát ngày 31/12/2026

Windows, SDK 8.0.428, solution hiện có dùng provider SqlServer. Dùng cache tại .nuget/packages và DOTNET_CLI_HOME tại .dotnet-cli.

- `dotnet build Source/WebsiteOfflineDownloader.sln --no-restore` thành công, 0 lỗi và 0 cảnh báo.
- `dotnet test Source/WebsiteOfflineDownloader.sln --no-build --no-restore` đạt 2/2, không bỏ qua test. CoreAssemblyDoesNotReferenceMvc kiểm tra tham chiếu MVC và HtmlAgilityPackCanParseAnInternalAnchor kiểm tra đọc anchor. VSTest báo dùng thư mục tạm do thiếu VSTEST_ARTIFACTS_DIRECTORY.
- Chưa kiểm tra restore sạch, chạy MVC, SQLite, migration, crawl, preview hoặc LAN trong lần rà soát này.

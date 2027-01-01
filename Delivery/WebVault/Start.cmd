@echo off
setlocal
cd /d "%~dp0Source\WebsiteOfflineDownloader.Web"
set "Hosting__Urls=http://127.0.0.1:5000"
if /I "%~1"=="LAN" set "Hosting__Urls=http://0.0.0.0:5000"
set "ASPNETCORE_ENVIRONMENT=Production"
set "ConnectionStrings__DefaultConnection=Data Source=Database/WebsiteOfflineDownloader.db;Foreign Keys=True;Default Timeout=5"
echo Open http://127.0.0.1:5000 on this computer
dotnet WebsiteOfflineDownloader.Web.dll
if errorlevel 1 pause

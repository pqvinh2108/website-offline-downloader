$ErrorActionPreference = 'Stop'
$web = Join-Path $PSScriptRoot '../Source/WebsiteOfflineDownloader.Web'
$env:Hosting__Urls = 'http://127.0.0.1:15082'
$process = Start-Process dotnet -ArgumentList 'bin/Debug/net8.0/WebsiteOfflineDownloader.Web.dll' -WorkingDirectory $web -WindowStyle Hidden -PassThru
try {
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Milliseconds 500
        if ($process.HasExited) { throw 'Kestrel exited before responding' }
        try {
            $page = Invoke-WebRequest -UseBasicParsing -Uri $env:Hosting__Urls -TimeoutSec 3
            break
        } catch [System.Net.WebException] {
            if ($_.Exception.Response) { throw }
        }
    }
    if ($page.StatusCode -ne 200 -or $page.Content -notmatch 'data-db-ready="yes"') {
        throw 'Dashboard or SQLite check failed'
    }
    'HTTP 200 - Dashboard and SQLite ready'
} finally {
    if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
}

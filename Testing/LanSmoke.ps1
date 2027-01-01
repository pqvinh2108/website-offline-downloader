param([Parameter(Mandatory=$true)][ipaddress]$Address)
$ErrorActionPreference='Stop'
if($Address.AddressFamily -ne 'InterNetwork' -or [ipaddress]::IsLoopback($Address)){throw 'Use LAN IPv4'}
$env:Hosting__Urls="http://0.0.0.0:15084"
$web=Join-Path $PSScriptRoot '../Source/WebsiteOfflineDownloader.Web'
$proc=Start-Process dotnet -ArgumentList 'bin/Debug/net8.0/WebsiteOfflineDownloader.Web.dll' -WorkingDirectory $web -WindowStyle Hidden -PassThru
try{
    Start-Sleep -Seconds 3
    if($proc.HasExited){throw 'Startup failed'}
    $client=New-Object Net.WebClient
    $client.Proxy=$null
    $body=$client.DownloadString("http://$($Address):15084/")
    if($body -notmatch 'data-db-ready="yes"'){throw 'SQLite unavailable'}
    "Dashboard via $Address OK (same machine)"
}finally{
    if(!$proc.HasExited){$proc.Kill();$proc.WaitForExit()}
}

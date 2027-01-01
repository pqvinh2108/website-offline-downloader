param([string]$Target="https://example.org/",[string]$Address="127.0.0.1")
$ErrorActionPreference="Stop"
$web=Join-Path $PSScriptRoot '../Source/WebsiteOfflineDownloader.Web'
$root=Join-Path $PSScriptRoot (".live-"+[guid]::NewGuid().ToString("N"))
$env:Hosting__Urls="http://$($Address):15083"
$env:ConnectionStrings__DefaultConnection="Data Source=$root/live.db"
$env:Storage__RootPath="$root/sites"
$env:ASPNETCORE_ENVIRONMENT="Production"
$session=New-Object Microsoft.PowerShell.Commands.WebRequestSession
function Invoke-DemoRequest($path,$data=$null){
    $p=@{Uri="$env:Hosting__Urls$path";UseBasicParsing=$true;WebSession=$session;TimeoutSec=10}
    if($data){$data.__RequestVerificationToken=$token; $p.Method='POST';$p.Body=$data}
    Invoke-WebRequest @p
}
$proc=Start-Process dotnet -ArgumentList 'bin/Debug/net8.0/WebsiteOfflineDownloader.Web.dll' -WorkingDirectory $web -WindowStyle Hidden -PassThru
try{
    Start-Sleep -Seconds 3
    if($proc.HasExited){throw "Startup failed"}
    foreach($path in @('/','/Home/Settings','/Home/Library','/Home/Progress','/Home/Download')){
        $page=Invoke-DemoRequest $path
        "$path $($page.StatusCode)"
    }
    $token=($page.InputFields | Where-Object name -eq '__RequestVerificationToken').value
    if(!$token){throw 'No CSRF token'}
    $res=Invoke-DemoRequest '/Home/Download' @{url=$Target;depth='0'}
    $id=$res.BaseResponse.ResponseUri.Segments[-1]
    if(!($id -as [guid])){throw 'Cannot create job'}
    for($i=0;$i -lt 90;$i++){
        $status=(Invoke-DemoRequest "/Home/Status/$id").Content | ConvertFrom-Json
        if(!$status.active){break}
        Start-Sleep -Seconds 1
    }
    $status | ConvertTo-Json
    $detail=Invoke-DemoRequest "/Home/Details/$id"
    if(!$status.pages){[Net.WebUtility]::HtmlDecode(($detail.Content -replace '<[^>]*>',' '));throw 'Download failed'}
    $preview=Invoke-DemoRequest "/preview/$id/index.html"
    if($preview.Headers['Content-Security-Policy'] -notmatch 'sandbox'){throw 'Missing sandbox'}
    "Offline preview $($preview.StatusCode)"
    $null=Invoke-DemoRequest "/Home/Delete/$id" @{confirm='yes'}
    if(Test-Path (Join-Path $env:Storage__RootPath ($id.Replace('-','')))){throw 'Delete failed'}
    'Deleted demo snapshot'
}finally{
    if(!$proc.HasExited){$proc.Kill();$proc.WaitForExit()}
}

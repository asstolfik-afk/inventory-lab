[CmdletBinding()]
param([switch]$NoBrowser, [switch]$Check)

$ErrorActionPreference = 'Stop'
$api = $null
$front = $null
$apiRoot = 'http://127.0.0.1:5179'
$frontRoot = 'http://127.0.0.1:5180'

function Wait-ForWebApp($process, [string]$url) {
    $until = [DateTime]::UtcNow.AddSeconds(35)
    while ([DateTime]::UtcNow -lt $until) {
        $process.Refresh()
        if ($process.HasExited) { throw "Inventory service process exited with code $($process.ExitCode)." }
        try {
            $reply = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 2
            if ($reply.StatusCode -eq 200) { return }
        } catch { Start-Sleep -Milliseconds 250 }
    }
    throw "Inventory service did not respond at $url."
}

try {
    $dotnet = (Get-Command dotnet -CommandType Application).Source
    & $dotnet build (Join-Path $PSScriptRoot 'Inventory.slnx') --nologo -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. Install the .NET 10 SDK and check access to NuGet.' }

    $api = Start-Process -FilePath $dotnet -WorkingDirectory (Join-Path $PSScriptRoot 'Api03') `
        -ArgumentList @('bin/Debug/net10.0/Api03.dll', '--urls', $apiRoot) -PassThru -NoNewWindow
    Wait-ForWebApp $api "$apiRoot/api/ingredients"

    $front = Start-Process -FilePath $dotnet -WorkingDirectory (Join-Path $PSScriptRoot 'Front04') `
        -ArgumentList @('bin/Debug/net10.0/Front04.dll', '--urls', $frontRoot) -PassThru -NoNewWindow
    Wait-ForWebApp $front "$frontRoot/_framework/blazor.web.js"
    if ($Check) { Write-Host "API and UI are ready."; return }
    Write-Host "Inventory service is running at $frontRoot. Press Ctrl+C to stop."
    if (-not $NoBrowser) { Start-Process $frontRoot }

    while (-not $api.HasExited -and -not $front.HasExited) { Start-Sleep -Seconds 1 }
    if ($api.HasExited -and $api.ExitCode -ne 0) { throw "Inventory service API exited with code $($api.ExitCode)." }
    if ($front.HasExited -and $front.ExitCode -ne 0) { throw "Inventory service Front exited with code $($front.ExitCode)." }
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
} finally {
    foreach ($process in @($front, $api)) {
        if ($null -ne $process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
        }
    }
}

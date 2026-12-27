[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Player,
    [ValidateRange(5,30)][int]$Seconds = 12,
    [ValidateSet('Low','Medium','High','Ultra','PC')][string]$Quality = 'Ultra',
    [ValidateSet('All','Smoke','Load')][string]$Mode = 'All'
)
$ErrorActionPreference = 'Stop'
$exe = (Get-Item -LiteralPath $Player).FullName
$folder = Split-Path -Parent $exe
$report = Join-Path $folder ('Checks-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $report | Out-Null
Write-Output "Results $report"

function Invoke-AstraScenario([string]$Name,[string]$Flags,[string]$Marker) {
    $log = Join-Path $report "$Name.log"
    $arguments = "$Flags -astraOffscreen -astraQuality $Quality -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile `"$log`""
    $start = [DateTime]::UtcNow
    $p = Start-Process -FilePath $exe -WorkingDirectory $folder -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(240000)) { throw "$Name timed out (PID $($p.Id)). Check $log" }
    Get-ChildItem -LiteralPath $folder -Filter '*.png' -File |
        Where-Object { $_.LastWriteTimeUtc -ge $start } |
        Copy-Item -Destination $report
    $line = Select-String -LiteralPath $log -Pattern $Marker -SimpleMatch
    if ($p.ExitCode -ne 0 -or !$line) { throw "$Name failed ($($p.ExitCode)). Check $log" }
    if ($Quality -ne 'PC' -and !(Select-String -LiteralPath $log -Pattern "^(ASTRA_LOAD |ASTRA_QUALITY_OK ).*quality=$Quality\b")) {
        throw "Expected $Quality in $log"
    }
    if (Select-String -LiteralPath $log -Pattern 'Exception:|Shader error|FallbackErrorShader|Assertion failed') {
        throw "Unexpected error in $log"
    }
    $line.Line
}
if ($Mode -ne 'Smoke') {
    foreach ($arena in 'Forest','Pass','Caldera') {
        # RenderProbe explicitly draws every frame to a full-size texture. Batch
        # mode removes the hidden desktop window's 60 Hz presentation throttle.
        Invoke-AstraScenario $arena "-batchmode -astraLoad -astraArena $arena -astraSeconds $Seconds" 'ASTRA_LOAD '
    }
}
if ($Mode -ne 'Load') {
    Invoke-AstraScenario 'Smoke' '-astraSmoke' 'ASTRA_SMOKE_OK'
}

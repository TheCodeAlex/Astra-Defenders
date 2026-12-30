[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Player,
    [ValidateRange(5,300)][int]$Seconds = 12,
    [ValidateSet('Low','Medium','High','Ultra','PC')][string]$Quality = 'Ultra',
    [ValidateSet('All','Smoke','Chapter','Endless','Bags','Market','Yard','Garden','Gardener','Elements','Balance','Smith','Elissa','Drake','Academy','Load','Village','Forest','Pass','Caldera')][string]$Mode = 'All',
    [string]$BuildLog,
    [switch]$WithHud
)
$ErrorActionPreference = 'Stop'
$exe = (Get-Item -LiteralPath $Player).FullName
$folder = Split-Path -Parent $exe
if (!$BuildLog) {
    $candidate = Join-Path $PSScriptRoot ("../Logs/" + (Split-Path -Leaf $folder) + "-build.txt")
    if (Test-Path -LiteralPath $candidate) { $BuildLog = $candidate }
}
if ($BuildLog) {
    $failure = Select-String -LiteralPath $BuildLog -Pattern 'Shader error in |error CS[0-9]+|Build Finished, Result: Failed' |
        Select-Object -First 1
    if ($failure) { throw "Build rejected at $BuildLog line $($failure.LineNumber). $($failure.Line)" }
}
$report = Join-Path $folder ('Checks-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $report | Out-Null
Write-Output "Results $report"

function Invoke-AstraScenario([string]$Name,[string]$Flags,[string]$Marker) {
    $log = Join-Path $report "$Name.log"
    $arguments = "$Flags -astraOffscreen -astraQuality $Quality -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile `"$log`""
    $start = [DateTime]::UtcNow
    $p = Start-Process -FilePath $exe -WorkingDirectory $folder -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $timeout = [Math]::Max(240,$Seconds+120)
    $memory = [System.Collections.Generic.List[object]]::new()
    while (!$p.WaitForExit(5000)) {
        $elapsed = [DateTime]::UtcNow - $start
        if ($elapsed.TotalSeconds -ge $timeout) { throw "$Name timed out (PID $($p.Id)). Check $log" }
        if ($Seconds -gt 30 -and $Name -ne 'Smoke') {
            $p.Refresh()
            if ($p.HasExited) { break }
            $memory.Add([pscustomobject]@{
                ElapsedSeconds = [Math]::Round($elapsed.TotalSeconds,1)
                PrivateMiB = [Math]::Round($p.PrivateMemorySize64 / 1MB,1)
                WorkingSetMiB = [Math]::Round($p.WorkingSet64 / 1MB,1)
            })
        }
    }
    if ($memory.Count) {
        $memory | Export-Csv -Encoding UTF8 -LiteralPath (Join-Path $report "$Name-memory.csv")
    }
    Get-ChildItem -LiteralPath $folder -Filter '*.png' -File |
        Where-Object { $_.LastWriteTimeUtc -ge $start } |
        Copy-Item -Destination $report
    $line = Select-String -LiteralPath $log -Pattern $Marker -SimpleMatch
    if ($p.ExitCode -ne 0 -or !$line) { throw "$Name failed ($($p.ExitCode)). Check $log" }
    if ($WithHud -and $Name -notin 'Smoke','Chapter' -and !(Select-String -LiteralPath $log -Pattern '^ASTRA_HUD_LOAD included=True ')) {
        throw "HUD repaints missing in $log"
    }
    if ($Quality -ne 'PC' -and !(Select-String -LiteralPath $log -Pattern "^(ASTRA_LOAD |ASTRA_QUALITY_OK ).*quality=$Quality\b")) {
        throw "Expected $Quality in $log"
    }
    if (Select-String -LiteralPath $log -Pattern 'Exception:|Shader error|FallbackErrorShader|Assertion failed') {
        throw "Unexpected error in $log"
    }
    $line.Line
}
$display = if ($WithHud) { '-astraHud' } else { '-batchmode' }
if ($Mode -in 'All','Village') {
    Invoke-AstraScenario 'Village' "$display -astraLoad -astraArena Village -astraSeconds $Seconds" 'ASTRA_LOAD '
}
if ($Mode -in 'All','Load','Forest','Pass','Caldera') {
    foreach ($arena in 'Forest','Pass','Caldera') {
        if ($Mode -notin 'All','Load',$arena) { continue }
        # RenderProbe explicitly draws every frame to a full-size texture. Batch
        # mode removes the hidden desktop window's 60 Hz presentation throttle.
        Invoke-AstraScenario $arena "$display -astraLoad -astraArena $arena -astraSeconds $Seconds" 'ASTRA_LOAD '
    }
}
if ($Mode -eq 'Chapter') {
    Invoke-AstraScenario 'Chapter' '-astraSmoke -astraChapter' 'ASTRA_GUARDIANS_OK'
}
if ($Mode -in 'All','Endless') {
    Invoke-AstraScenario 'Endless' '-astraSmoke -astraEndless' 'ASTRA_ENDLESS_OK'
}
if ($Mode -in 'All','Elissa') {
    Invoke-AstraScenario 'Elissa' '-astraSmoke -astraElissa' 'ASTRA_ELISSA_OK'
}
if ($Mode -in 'All','Drake') {
    Invoke-AstraScenario 'Drake' '-astraSmoke -astraDrake' 'ASTRA_DRAKE_OK'
}
if ($Mode -in 'All','Academy') {
    Invoke-AstraScenario 'Academy' '-astraSmoke -astraAcademy' 'ASTRA_ACADEMY_OK'
}
if ($Mode -in 'All','Smith') {
    Invoke-AstraScenario 'Smith' '-astraSmoke -astraSmith' 'ASTRA_SMITH_OK'
}
if ($Mode -in 'All','Balance') {
    Invoke-AstraScenario 'Balance' '-astraSmoke -astraBalance' 'ASTRA_BALANCE_OK'
}
if ($Mode -in 'All','Elements') {
    Invoke-AstraScenario 'Elements' '-astraSmoke -astraElements' 'ASTRA_ELEMENTS_OK'
}
if ($Mode -in 'All','Gardener') {
    Invoke-AstraScenario 'Gardener' '-astraSmoke -astraGardener' 'ASTRA_GARDENER_OK'
}
if ($Mode -in 'All','Garden') {
    Invoke-AstraScenario 'Garden' '-astraSmoke -astraGarden' 'ASTRA_GARDEN_OK'
}
if ($Mode -in 'All','Yard') {
    Invoke-AstraScenario 'Yard' '-astraSmoke -astraYard' 'ASTRA_YARD_OK'
}
if ($Mode -in 'All','Market') {
    Invoke-AstraScenario 'Market' '-astraSmoke -astraMarket' 'ASTRA_MARKET_OK'
}
if ($Mode -in 'All','Bags') {
    Invoke-AstraScenario 'Bags' '-astraSmoke -astraBags' 'ASTRA_BAGS_OK'
}
if ($Mode -in 'All','Smoke') {
    Invoke-AstraScenario 'Smoke' '-astraSmoke' 'ASTRA_SMOKE_OK'
    if (Select-String -LiteralPath (Join-Path $report 'Smoke.log') -Pattern '^ASTRA_PROJECTILE ') {
        & (Join-Path $PSScriptRoot 'TestProjectileFrame.ps1') -Path (Join-Path $report 'Elements.png')
    }
}

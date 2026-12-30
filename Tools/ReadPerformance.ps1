[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Report
)
$ErrorActionPreference='Stop'
# Unity uses the player locale, while CSV decimal separators depend on PowerShell.
function Convert-AstraNumber([string]$Value) {
    return [double]::Parse($Value.Replace(',','.'),[Globalization.CultureInfo]::InvariantCulture)
}
function Read-AstraFields([string]$Line) {
    $values=@{}
    foreach ($pair in [regex]::Matches($Line,'\b(\w+)=([^\s]+)')) {
        $values[$pair.Groups[1].Value]=$pair.Groups[2].Value
    }
    return $values
}
$found=$false
foreach ($arena in 'Forest','Pass','Caldera','Village') {
    $log=Join-Path $Report "$arena.log"
    if (!(Test-Path -LiteralPath $log)) { continue }
    $found=$true
    $row=@(Select-String -LiteralPath $log -Pattern '^ASTRA_LOAD ')
    if ($row.Count -ne 1) { throw "Expected one completed measurement in $log" }
    $values=Read-AstraFields $row[0].Line
    $paint=Select-String -LiteralPath $log -Pattern '^ASTRA_HUD_LOAD ' | Select-Object -Last 1
    $hud=if ($paint) { Read-AstraFields $paint.Line } else { @{} }
    if ($hud.included -eq 'True' -and ([int]$hud.repaints -lt [int]$values.frames -or
        [int]$hud.measured -ne [int]$values.frames)) { throw "Incomplete HUD rendering in $log" }
    if ($values.arena -ne $arena -or [int]$values.frames -lt 1) { throw "Invalid arena or frame count in $log" }
    if ($arena -ne 'Village' -and ($values.towers -ne '12' -or $values.target -ne '80')) {
        throw "Unexpected load in $log"
    }
    $windows=@(Select-String -LiteralPath $log -Pattern '^ASTRA_WINDOW ' | ForEach-Object {
        $part=Read-AstraFields $_.Line
        # Ignore a short trailing interval when comparing start to finish.
        if ((Convert-AstraNumber $part.seconds) -ge 14.5) { Convert-AstraNumber $part.fps }
    })
    $usage=Join-Path $Report "$arena-memory.csv"
    $memory=@()
    if (Test-Path -LiteralPath $usage) {
        # Exclude application startup. Private bytes are not a GPU memory measurement.
        $memory=@(Import-Csv -LiteralPath $usage | Where-Object {
            (Convert-AstraNumber $_.ElapsedSeconds) -ge 20
        } | ForEach-Object { Convert-AstraNumber $_.PrivateMiB })
    }
    [pscustomobject]@{
        Arena=$arena
        Quality=$values.quality
        Hud=if ($paint) { $hud.included -eq 'True' }
        Repaints=if ($paint) { [int]$hud.repaints }
        Seconds=Convert-AstraNumber $values.seconds
        Frames=[int]$values.frames
        Fps=Convert-AstraNumber $values.fps
        P95ms=Convert-AstraNumber $values.p95ms
        P99ms=Convert-AstraNumber $values.p99ms
        Over16ms67=[int]$values.over16ms67
        First15sFps=if ($windows.Count) { $windows[0] }
        Last15sFps=if ($windows.Count) { $windows[-1] }
        Lowest15sFps=($windows | Measure-Object -Minimum).Minimum
        FirstPrivateMiB=if ($memory.Count) { $memory[0] }
        LastPrivateMiB=if ($memory.Count) { $memory[-1] }
        PeakPrivateMiB=($memory | Measure-Object -Maximum).Maximum
    }
}
if (!$found) { throw "No arena or village logs found in $Report" }

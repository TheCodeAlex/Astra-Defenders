[CmdletBinding()]
param(
    [Parameter(Mandatory)][string[]]$Results
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$columns='hero,level,attempt,outcome,seconds,core,waves,kills,deaths,cards,towers,upgrades,fire,ice,lightning,ultimates,squadDamage,fireDamage,iceDamage,lightningDamage,reactionDamage,thermalShock,overload,fracture,battleGoldLeft,villageGold,heroXp,heroLevel,fieldUnits,chests,gearHero,gearSlot,gearRarity,seed'
# When a class is retested, the last complete XML for that class replaces the earlier series.
$series=[ordered]@{}
foreach($file in $Results) {
    [xml]$xml=Get-Content -LiteralPath $file -Encoding utf8 -Raw
    foreach($case in $xml.SelectNodes('//test-case[starts-with(@name,"Balance30")]')){
        if($case.result -ne 'Passed'){throw "Failed scenario $($case.name)"}
        $log=$case.SelectSingleNode('output').InnerText
        $series[$case.name]=@(foreach($row in ($log -split '\r?\n')){
            if($row.StartsWith('QA01,')){ $row.Substring(5).Trim() }
        })
    }
}
$lines=@(foreach($records in $series.Values) { $records })
$titles=[ordered]@{}
foreach($region in 'Forest','Pass','Caldera'){
    foreach($line in Get-Content "$root/Assets/_Game/Resources/${region}Campaign.asset" -Encoding utf8){
        if($line -match '^  - id: (.*)$'){ $id=$Matches[1].Trim() }
        if($line -match '^    title: (.*)$'){ $titles[$id]=$Matches[1].Trim() }
    }
}
$rows=@($lines | ConvertFrom-Csv -Header ($columns.Split(',')))
if($titles.Count -ne 30 -or $rows.Count -lt 120){throw "Incomplete campaign matrix, $($rows.Count) attempts"}
foreach($line in $lines){
    if($line.Split(',').Length -ne $columns.Split(',').Length){throw "Column count mismatch"}
}
$ordered=@(foreach($id in $titles.Keys){
    $stage=@($rows | Where-Object level -eq $id)
    foreach($who in 0..3){
        $battle=@($stage | Where-Object hero -eq $who | Sort-Object attempt)
        if(!$battle.Count -or $battle[-1].outcome -ne 'Victory' -or
            @($battle | Where-Object outcome -eq 'Victory').Count -ne 1){ throw "Missing or duplicate victory $id/$who" }
        $i=0
        foreach($row in $battle){
            $i++
            if($row.attempt -ne "$i" -or [int]$row.towers -ne ([int]$row.fire+[int]$row.ice+[int]$row.lightning) -or
                [double]$row.core -gt 1000 -or [double]$row.seconds -le 0){throw "Invalid row $id/$who"}
            $row
        }
    }
})
if($ordered.Count -ne $rows.Count){throw 'Unknown level or hero'}
$csv=$ordered | ConvertTo-Csv -NoTypeInformation
$html=Get-Content "$PSScriptRoot/CampaignReport.html" -Raw -Encoding utf8
$payload=ConvertTo-Json -InputObject @{titles=$titles;rows=$ordered} -Depth 4 -Compress
if($payload.Contains('<')){throw 'Invalid embedded text'}
$encoding=[Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText("$root/Docs/Balance120.csv",($csv -join [char]10)+[char]10,$encoding)
[IO.File]::WriteAllText("$root/Docs/Balance120.html",$html.Replace('/*DATA*/null',$payload),$encoding)
"Verified 120 victories in $($ordered.Count) recorded attempts."

param([ValidateSet("Prepare","Control","Install","Audit","Play","Edit","Check")]$Step="Check",
    [string]$Label="A", [string]$Lane="$env:TEMP/SoulvailDA04/main")
$ErrorActionPreference="Stop"
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$lane=[IO.Path]::GetFullPath($Lane)
$out="$root/Builds/DA04"
$unity="C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe"
$save="$env:USERPROFILE/AppData/LocalLow/Soulvail/Soulvail"
if ($Label -notmatch '^\w+$' -or $lane.StartsWith($root,[StringComparison]::OrdinalIgnoreCase) -or
    (Test-Path "$lane/Temp/UnityLockfile")) {throw "Unsafe review target"}
function Snapshot($base) {
    Push-Location $base
    try {
        Get-ChildItem Assets,Packages,ProjectSettings -File -Recurse | Get-FileHash | ForEach-Object {
            $_.Hash+" "+$_.Path.Substring($base.Length+1)
        }
    } finally { Pop-Location }
}
function Originals {
    Snapshot $root
    Get-ChildItem "$root/art/Dervish/Concept/*.png","$root/art/Dervish/Review/DA03-*","$root/Builds/DA03/*.blend","$root/Builds/DA03/metrics.json","$save/*.json" | Get-FileHash | ForEach-Object {$_.Hash+" "+$_.Path}
}
$pref="Assets/_Project/Prefabs/Characters/Dervish.prefab"
$env:DA04_OUT=$out
$env:DA04_LABEL=$Label
if ($Step -eq 'Prepare') {
    if (Test-Path $lane) { throw "Choose a fresh empty lane" }
    New-Item $out -ItemType Directory -Force | Out-Null
    $start = Originals
    if ((Test-Path "$out/live.txt") -and (Compare-Object (Get-Content "$out/live.txt") $start)) {
        throw "Archive the previous review before changing the source baseline"
    }
    $start | Set-Content "$out/live.txt"
    foreach ($dir in 'Assets','Packages','ProjectSettings','Tools','art/Dervish','Docs') {
        robocopy "$root/$dir" "$lane/$dir" /E /XJ /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
        if ($LASTEXITCODE -gt 7) { throw $dir }
    }
    Snapshot $lane | Set-Content "$out/initial.txt"
    if (Compare-Object (Snapshot $root) (Get-Content "$out/initial.txt")) { throw "Copy mismatch" }
    Set-Content "$lane/DA04.marker" $root
    $historical = git -C $root show "038b8465:$pref"
    if ($LASTEXITCODE) {throw "Historical prefab unavailable"}
    $historical | Set-Content -Encoding utf8NoBOM "$lane/$pref"
    return
}
if ((Get-Content "$lane/DA04.marker" -Raw).Trim() -ne $root) { throw "Unmarked project" }
if ($Step -eq "Check") {
    $changed=Compare-Object (Get-Content "$out/live.txt") (Originals)
    if ($changed) { $changed; throw "Live hash drift" }
    Compare-Object (Get-Content "$out/initial.txt") (Snapshot $lane) | Out-File "$out/staged-diff.txt" -Width 400
    return
}
if ($Step -eq "Control") {
    foreach ($rel in $pref,"Assets/_Project/Art/Characters/Dervish/Dervish.fbx","Assets/_Project/Art/Characters/Dervish/WarFan.fbx","Assets/_Project/Art/Characters/Textures/T_Dervish_Albedo.png","Assets/_Project/Tests/Game/Art/DervishBodyTests.cs") {
        Copy-Item "$root/$rel" "$lane/$rel"
    }
    return
}
if ($Step -eq "Install") {
    if ($Label -cnotin 'A','B') {throw "Choose A or B"}
    Copy-Item "$out/$Label/Dervish.fbx","$out/$Label/WarFan.fbx" "$lane/Assets/_Project/Art/Characters/Dervish"
    Copy-Item "$out/$Label/T_Dervish_Albedo.png" "$lane/Assets/_Project/Art/Characters/Textures"
    Copy-Item "$root/Assets/_Project/Materials/Characters/M_Dervish.mat" "$out/$Label"
    Copy-Item "$root/$pref" "$out/$Label/Dervish.prefab"
    python -B "$PSScriptRoot/prepare.py" $lane $Label
    if ($LASTEXITCODE) {throw "Overlay failed"}
    return
}
foreach ($source in Get-ChildItem "$PSScriptRoot/DA04*.cs") {
    $dest=if ($source.Name -like '*Play*') {"Tests/PlayMode"} else {"Editor"}
    Copy-Item $source.FullName "$lane/Assets/_Project/$dest/"
}
if ($Step -eq 'Play') {
    if ($Label -cnotin 'Before','After') {throw "Choose Before or After"}
    New-Item "$out/$Label" -ItemType Directory -Force | Out-Null
    Set-Content "$out/$Label/frames.csv" -Value '' -NoNewline
}
$flags=switch ($Step) {
    'Play' {'-runTests','-testPlatform','PlayMode','-testFilter','DA04PlayTests','-testResults',"$out/$Label.xml"}
    'Edit' {'-runTests','-testPlatform','EditMode','-testResults',"$out/$Label.xml"}
    default {'-executeMethod','DA04Audit.Run','-quit'}
}
[DateTime]::UtcNow.ToString("o") | Set-Content "$out/$Label.utc"
$argsForUnity = @('-batchmode','-forgetProjectPath','-projectPath',$lane,'-logFile',"$out/$Label.log")+$flags
$quoted = foreach ($arg in $argsForUnity) { if ($arg -match '\s') { '"'+$arg+'"' } else { $arg } }
$proc=Start-Process $unity -WindowStyle Hidden -ArgumentList $quoted -PassThru
$proc.WaitForExit()
if ($proc.ExitCode) {throw "Unity $($proc.ExitCode) - inspect $Label.log"}

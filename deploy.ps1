param(
    [string]$Configuration = "Release",
    [string]$GameDir = "",
    [switch]$KeepDisabled,
    [switch]$CleanSiblings,
    [switch]$SkipSettingsSync
)

$ErrorActionPreference = "Stop"
$ProjectDir = $PSScriptRoot

$RunningGame = Get-Process -Name "SlayTheSpire2" -ErrorAction SilentlyContinue
if ($RunningGame) {
    Write-Warning "SlayTheSpire2 is currently running (PID: $(($RunningGame | Select-Object -ExpandProperty Id) -join ', ')). Close the game before launching so updated DLL/PCK take effect cleanly."
}

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    if (Test-Path "E:\Application\steam\steamapps\common\Slay the Spire 2") {
        $GameDir = "E:\Application\steam\steamapps\common\Slay the Spire 2"
    } else {
        $GameDir = "E:\steam\steamapps\common\Slay the Spire 2"
    }
}

$Csproj = Join-Path $ProjectDir "BindingOfTheSpire.csproj"
if (-not (Test-Path $Csproj)) {
    throw "Project file not found: $Csproj"
}
$Manifest = Join-Path $ProjectDir "BindingOfTheSpire.json"
if (-not (Test-Path $Manifest)) {
    throw "Manifest file not found: $Manifest"
}

$ModsRoot = Join-Path $GameDir "mods"
$TargetDir = Join-Path $ModsRoot "BindingOfTheSpire"

Write-Host "==> Building BindingOfTheSpire ($Configuration)..." -ForegroundColor Cyan
dotnet build $Csproj -c $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

$BuiltDll = Join-Path $ProjectDir "bin\$Configuration\net9.0\BindingOfTheSpire.dll"
if (-not (Test-Path $BuiltDll)) {
    throw "Built DLL not found: $BuiltDll"
}

New-Item -ItemType Directory -Force -Path $TargetDir | Out-Null
Copy-Item -LiteralPath $BuiltDll -Destination (Join-Path $TargetDir "BindingOfTheSpire.dll") -Force
Copy-Item -LiteralPath $Manifest -Destination (Join-Path $TargetDir "BindingOfTheSpire.json") -Force

$TargetPck = Join-Path $TargetDir "BindingOfTheSpire.pck"
$BuildPckPs1 = Join-Path $ProjectDir "tools\build_pck.ps1"

Write-Host "==> Packing standalone BindingOfTheSpire.pck..." -ForegroundColor Cyan
& $BuildPckPs1 -Output $TargetPck
if ($LASTEXITCODE -ne 0) {
    throw "build_pck.ps1 failed with exit code $LASTEXITCODE"
}

$SyncScript = Join-Path $ProjectDir "tools\sync_mod_settings.ps1"
if (-not $SkipSettingsSync -and (Test-Path $SyncScript)) {
    Write-Host "==> Syncing STS2 mod_settings mutual exclusion (ActiveModId=BindingOfTheSpire)..." -ForegroundColor Cyan
    $syncParams = @{
        ActiveModId = "BindingOfTheSpire"
        GameDir     = $GameDir
    }
    if ($KeepDisabled) { $syncParams["KeepDisabled"] = $true }
    if ($CleanSiblings) { $syncParams["CleanSiblings"] = $true }
    & $SyncScript @syncParams
}

Write-Host "==> Deployed standalone BindingOfTheSpire to $TargetDir" -ForegroundColor Green
Get-ChildItem -LiteralPath $TargetDir | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize

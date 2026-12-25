param(
    [Parameter(Mandatory = $true)]
    [string]$ActiveModId,
    [string]$GameDir = "",
    [switch]$KeepDisabled,
    [switch]$CleanSiblings
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    if (Test-Path "E:\Application\steam\steamapps\common\Slay the Spire 2") {
        $GameDir = "E:\Application\steam\steamapps\common\Slay the Spire 2"
    } else {
        $GameDir = "E:\steam\steamapps\common\Slay the Spire 2"
    }
}

$ModsRoot = Join-Path $GameDir "mods"
$IsaacRegex = '^BindingOfTheSpire($|_)'

if ($CleanSiblings -and (Test-Path -LiteralPath $ModsRoot)) {
    foreach ($dir in (Get-ChildItem -LiteralPath $ModsRoot -Directory -ErrorAction SilentlyContinue)) {
        $shouldRemove = $false
        $manifests = Get-ChildItem -LiteralPath $dir.FullName -Filter "*.json" -File -Depth 1 -ErrorAction SilentlyContinue
        foreach ($mf in $manifests) {
            try {
                $obj = Get-Content -LiteralPath $mf.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
                $id = [string]$obj.id
                if (-not [string]::IsNullOrWhiteSpace($id) -and $id -match $IsaacRegex) {
                    if ($id -ine $ActiveModId) {
                        $shouldRemove = $true
                        break
                    }
                }
            } catch {
            }
        }
        if ($shouldRemove) {
            Write-Host "==> Removing sibling mod directory: $($dir.FullName)" -ForegroundColor Yellow
            Remove-Item -LiteralPath $dir.FullName -Recurse -Force
        }
    }
}

# Discover all installed BindingOfTheSpire-family mod IDs in $ModsRoot (depth 2)
$DiscoveredIds = New-Object 'System.Collections.Generic.List[string]'
$SeenIds = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

if (Test-Path -LiteralPath $ModsRoot) {
    $jsonFiles = Get-ChildItem -LiteralPath $ModsRoot -Filter "*.json" -File -Depth 2 -ErrorAction SilentlyContinue
    foreach ($jf in $jsonFiles) {
        try {
            $obj = Get-Content -LiteralPath $jf.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
            $id = ([string]$obj.id).Trim()
            if (-not [string]::IsNullOrWhiteSpace($id) -and $id -match $IsaacRegex) {
                if ($SeenIds.Add($id)) {
                    [void]$DiscoveredIds.Add($id)
                }
            }
        } catch {
        }
    }
}

if ($SeenIds.Add($ActiveModId)) {
    [void]$DiscoveredIds.Add($ActiveModId)
}

$HasWorkshopIsaac = $false

$SettingsFiles = New-Object 'System.Collections.Generic.List[string]'
$Sts2AppData = Join-Path $env:APPDATA "SlayTheSpire2"
if (Test-Path -LiteralPath (Join-Path $Sts2AppData "steam")) {
    foreach ($f in (Get-ChildItem -LiteralPath (Join-Path $Sts2AppData "steam") -Directory -ErrorAction SilentlyContinue)) {
        $sf = Join-Path $f.FullName "settings.save"
        if (Test-Path -LiteralPath $sf) {
            [void]$SettingsFiles.Add($sf)
        }
    }
}
$DefaultSettings = Join-Path $Sts2AppData "default\settings.save"
if (Test-Path -LiteralPath $DefaultSettings) {
    [void]$SettingsFiles.Add($DefaultSettings)
}

$MlmPlanFiles = New-Object 'System.Collections.Generic.List[string]'
$MlmAccountsDir = Join-Path $Sts2AppData "ModLaunchManager\accounts"
if (Test-Path -LiteralPath $MlmAccountsDir) {
    foreach ($pf in (Get-ChildItem -LiteralPath $MlmAccountsDir -Recurse -Filter "mod_launch_last_plan.json" -File -ErrorAction SilentlyContinue)) {
        [void]$MlmPlanFiles.Add($pf.FullName)
    }
}

if ($SettingsFiles.Count -eq 0 -and $MlmPlanFiles.Count -eq 0) {
    Write-Host "==> No STS2 settings.save or ModLaunchManager plan files found under $Sts2AppData; skipping settings sync." -ForegroundColor DarkGray
    exit 0
}

$HasWorkingPython = $false
if (Get-Command python -ErrorAction SilentlyContinue) {
    try {
        & python -c "import sys" 2>$null
        if ($LASTEXITCODE -eq 0) { $HasWorkingPython = $true }
    } catch {
        $HasWorkingPython = $false
    }
}

if ($HasWorkingPython) {
    $pyScript = @'
import json
import os
import re
import sys
import time

ISAAC_RE = re.compile(r"^BindingOfTheSpire($|_)", re.IGNORECASE)

active_id = sys.argv[1]
keep_disabled = sys.argv[2] == "1"
has_workshop = sys.argv[3] == "1"
with open(sys.argv[4], "r", encoding="utf-8-sig") as pf:
    payload = json.load(pf)
discovered_ids = payload["discovered_ids"]
settings_files = payload["settings_files"]
mlm_plan_files = payload.get("mlm_plan_files", [])

discovered_lower = {i.lower(): i for i in discovered_ids}

def is_present_on_disk(entry_id: str, source: str) -> bool:
    if source == "mods_directory":
        return entry_id.lower() in discovered_lower
    return False

for path in settings_files:
    profile_name = os.path.basename(os.path.dirname(path))
    with open(path, "r", encoding="utf-8-sig") as f:
        data = json.load(f)

    mod_settings = data.get("mod_settings")
    if not isinstance(mod_settings, dict) or mod_settings.get("mods_enabled") is not True:
        print(f"[sync_mod_settings] Profile '{profile_name}': skipped (mods_enabled is not true).")
        continue

    mod_list = mod_settings.get("mod_list")
    if not isinstance(mod_list, list):
        mod_list = []
        mod_settings["mod_list"] = mod_list

    if not keep_disabled:
        for entry in mod_list:
            if not isinstance(entry, dict):
                continue
            eid = str(entry.get("id") or "")
            if ISAAC_RE.match(eid):
                src = str(entry.get("source") or "")
                entry["is_enabled"] = (eid.lower() == active_id.lower() and src == "mods_directory")
    else:
        enabled_candidates = []
        for idx, entry in enumerate(mod_list):
            if not isinstance(entry, dict):
                continue
            eid = str(entry.get("id") or "")
            if ISAAC_RE.match(eid):
                src = str(entry.get("source") or "")
                if eid.lower() == active_id.lower() and src == "mods_directory":
                    entry["is_enabled"] = False
                elif entry.get("is_enabled") is True:
                    enabled_candidates.append((idx, entry, is_present_on_disk(eid, src)))

        if len(enabled_candidates) > 1:
            keeper_idx = next((idx for idx, _e, on_disk in enabled_candidates if on_disk), enabled_candidates[0][0])
            for idx, entry, _on_disk in enabled_candidates:
                if idx != keeper_idx:
                    entry["is_enabled"] = False

    existing_mods_dir = {
        str(entry.get("id") or "").lower()
        for entry in mod_list
        if isinstance(entry, dict) and str(entry.get("source") or "") == "mods_directory"
    }
    for did in discovered_ids:
        if did.lower() not in existing_mods_dir:
            mod_list.append({
                "id": did,
                "is_enabled": (did.lower() == active_id.lower() and not keep_disabled),
                "source": "mods_directory",
            })
            existing_mods_dir.add(did.lower())

    enabled_isaac = [
        f"{e.get('id')}({e.get('source')})"
        for e in mod_list
        if isinstance(e, dict) and ISAAC_RE.match(str(e.get("id") or "")) and e.get("is_enabled") is True
    ]
    disabled_isaac = [
        f"{e.get('id')}({e.get('source')})"
        for e in mod_list
        if isinstance(e, dict) and ISAAC_RE.match(str(e.get("id") or "")) and e.get("is_enabled") is not True
    ]
    if len(enabled_isaac) > 1:
        raise AssertionError(f"Invariant violation in {path}: multiple BindingOfTheSpire editions enabled: {enabled_isaac}")

    tmp_path = f"{path}.{os.getpid()}.tmp"
    content = json.dumps(data, ensure_ascii=False, indent=2)
    with open(tmp_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(content)

    last_err = None
    for _ in range(10):
        try:
            os.replace(tmp_path, path)
            last_err = None
            break
        except PermissionError as err:
            last_err = err
            time.sleep(0.1)
    if last_err is not None:
        if os.path.exists(tmp_path):
            os.remove(tmp_path)
        raise last_err

    active_label = enabled_isaac[0] if enabled_isaac else "none"
    disabled_label = ", ".join(disabled_isaac) if disabled_isaac else "none"
    print(f"[sync_mod_settings] Profile '{profile_name}': active={active_label}; disabled=[{disabled_label}]")

for mlm_path in mlm_plan_files:
    account_name = os.path.basename(os.path.dirname(mlm_path))
    with open(mlm_path, "r", encoding="utf-8-sig") as f:
        plan = json.load(f)
    entries = plan.get("entries")
    if not isinstance(entries, list):
        continue

    changed = False
    for entry in entries:
        if not isinstance(entry, dict):
            continue
        eid = str(entry.get("id") or "")
        if not ISAAC_RE.match(eid):
            continue
        src = str(entry.get("source") or "")
        if not keep_disabled:
            desired = (eid.lower() == active_id.lower() and src.lower() == "modsdirectory")
        else:
            desired = False if (eid.lower() == active_id.lower() and src.lower() == "modsdirectory") else bool(entry.get("enabled"))
        if bool(entry.get("enabled")) != desired:
            entry["enabled"] = desired
            changed = True

    if changed:
        tmp_path = f"{mlm_path}.{os.getpid()}.tmp"
        content = json.dumps(plan, ensure_ascii=False, indent=2)
        with open(tmp_path, "w", encoding="utf-8", newline="\n") as f:
            f.write(content)
        last_err = None
        for _ in range(10):
            try:
                os.replace(tmp_path, mlm_path)
                last_err = None
                break
            except PermissionError as err:
                last_err = err
                time.sleep(0.1)
        if last_err is not None:
            if os.path.exists(tmp_path):
                os.remove(tmp_path)
            raise last_err

    mlm_enabled = [
        f"{e.get('id')}({e.get('source')})"
        for e in entries
        if isinstance(e, dict) and ISAAC_RE.match(str(e.get("id") or "")) and e.get("enabled") is True
    ]
    mlm_disabled = [
        f"{e.get('id')}({e.get('source')})"
        for e in entries
        if isinstance(e, dict) and ISAAC_RE.match(str(e.get("id") or "")) and e.get("enabled") is not True
    ]
    print(f"[sync_mod_settings] ModLaunchManager '{account_name}': active={mlm_enabled[0] if mlm_enabled else 'none'}; disabled=[{', '.join(mlm_disabled) if mlm_disabled else 'none'}]")
'@

    $PayloadObj = [PSCustomObject]@{
        discovered_ids = @($DiscoveredIds.ToArray())
        settings_files = @($SettingsFiles.ToArray())
        mlm_plan_files = @($MlmPlanFiles.ToArray())
    }
    $PayloadJson = ConvertTo-Json -InputObject $PayloadObj -Depth 5 -Compress
    $KeepFlag = if ($KeepDisabled) { "1" } else { "0" }
    $WorkshopFlag = if ($HasWorkshopIsaac) { "1" } else { "0" }

    $tmpPy = [System.IO.Path]::GetTempFileName() + ".py"
    $tmpPayload = [System.IO.Path]::GetTempFileName() + ".json"
    $Utf8NoBomTmp = New-Object System.Text.UTF8Encoding($false)
    try {
        [System.IO.File]::WriteAllText($tmpPy, $pyScript, $Utf8NoBomTmp)
        [System.IO.File]::WriteAllText($tmpPayload, $PayloadJson, $Utf8NoBomTmp)
        & python $tmpPy $ActiveModId $KeepFlag $WorkshopFlag $tmpPayload
        if ($LASTEXITCODE -ne 0) {
            throw "sync_mod_settings.ps1 python helper failed with exit code $LASTEXITCODE"
        }
    } finally {
        if (Test-Path -LiteralPath $tmpPy) {
            Remove-Item -LiteralPath $tmpPy -Force -ErrorAction SilentlyContinue
        }
        if (Test-Path -LiteralPath $tmpPayload) {
            Remove-Item -LiteralPath $tmpPayload -Force -ErrorAction SilentlyContinue
        }
    }
    exit 0
}

# PowerShell 5.1 fallback when Python is unavailable
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$DiscoveredLower = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
foreach ($d in $DiscoveredIds) { [void]$DiscoveredLower.Add($d) }

foreach ($sf in $SettingsFiles) {
    $profileName = Split-Path -Leaf (Split-Path -Parent $sf)
    $raw = Get-Content -LiteralPath $sf -Raw -Encoding UTF8
    $data = $raw | ConvertFrom-Json

    if ($null -eq $data.mod_settings -or $data.mod_settings.mods_enabled -ne $true) {
        Write-Host "[sync_mod_settings] Profile '$profileName': skipped (mods_enabled is not true)." -ForegroundColor DarkGray
        continue
    }

    $modList = New-Object 'System.Collections.Generic.List[object]'
    if ($null -ne $data.mod_settings.mod_list) {
        foreach ($item in $data.mod_settings.mod_list) {
            [void]$modList.Add($item)
        }
    }

    if (-not $KeepDisabled) {
        foreach ($entry in $modList) {
            $eid = [string]$entry.id
            if ($eid -match $IsaacRegex) {
                $src = [string]$entry.source
                $entry.is_enabled = (($eid -ieq $ActiveModId) -and ($src -eq "mods_directory"))
            }
        }
    } else {
        $enabledIndices = New-Object 'System.Collections.Generic.List[int]'
        $keeperIdx = -1
        for ($i = 0; $i -lt $modList.Count; $i++) {
            $entry = $modList[$i]
            $eid = [string]$entry.id
            if ($eid -match $IsaacRegex) {
                $src = [string]$entry.source
                if (($eid -ieq $ActiveModId) -and ($src -eq "mods_directory")) {
                    $entry.is_enabled = $false
                } elseif ($entry.is_enabled -eq $true) {
                    [void]$enabledIndices.Add($i)
                    $onDisk = ($src -eq "mods_directory" -and $DiscoveredLower.Contains($eid))
                    if ($keeperIdx -lt 0 -and $onDisk) {
                        $keeperIdx = $i
                    }
                }
            }
        }
        if ($enabledIndices.Count -gt 1) {
            if ($keeperIdx -lt 0) { $keeperIdx = $enabledIndices[0] }
            foreach ($idx in $enabledIndices) {
                if ($idx -ne $keeperIdx) {
                    $modList[$idx].is_enabled = $false
                }
            }
        }
    }

    $existingModsDir = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    $existingWorkshop = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $modList) {
        if ([string]$entry.source -eq "mods_directory") { [void]$existingModsDir.Add([string]$entry.id) }
        if ([string]$entry.source -eq "steam_workshop") { [void]$existingWorkshop.Add([string]$entry.id) }
    }

    foreach ($did in $DiscoveredIds) {
        if (-not $existingModsDir.Contains($did)) {
            [void]$modList.Add([PSCustomObject]@{
                id         = $did
                is_enabled = (($did -ieq $ActiveModId) -and (-not $KeepDisabled))
                source     = "mods_directory"
            })
            [void]$existingModsDir.Add($did)
        }
    }

    $enabledIsaac = @()
    $disabledIsaac = @()
    foreach ($entry in $modList) {
        $eid = [string]$entry.id
        if ($eid -match $IsaacRegex) {
            $label = "$eid($($entry.source))"
            if ($entry.is_enabled -eq $true) {
                $enabledIsaac += $label
            } else {
                $disabledIsaac += $label
            }
        }
    }
    if ($enabledIsaac.Count -gt 1) {
        throw "Invariant violation in ${sf}: multiple BindingOfTheSpire editions enabled: $($enabledIsaac -join ', ')"
    }

    $data.mod_settings.mod_list = @($modList.ToArray())
    $outJson = $data | ConvertTo-Json -Depth 20
    $tmpPath = "$sf.$PID.tmp"
    [System.IO.File]::WriteAllText($tmpPath, $outJson, $Utf8NoBom)
    Move-Item -LiteralPath $tmpPath -Destination $sf -Force

    $activeLabel = if ($enabledIsaac.Count -gt 0) { $enabledIsaac[0] } else { "none" }
    $disabledLabel = if ($disabledIsaac.Count -gt 0) { $disabledIsaac -join ", " } else { "none" }
    Write-Host "[sync_mod_settings] Profile '$profileName': active=$activeLabel; disabled=[$disabledLabel]"
}
$global:LASTEXITCODE = 0

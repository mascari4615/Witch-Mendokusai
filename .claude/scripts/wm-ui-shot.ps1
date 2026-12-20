<#
.SYNOPSIS
  One command: put a Play-mode UI screen in a known state and capture it. No hand-written eval per check.

.DESCRIPTION
  1. Makes sure the editor is in Play with the World loaded (runs wm-play-fresh.ps1 when it is not).
  2. For each -Arg: fills the scenario template (.claude/scripts/ui-shots/<Scenario>.cs, tokens __ARG__,
     __MODE__, __VARIANT__), runs it in the editor (a result starting with WAIT is retried every 2 s),
     waits -SettleMs (or the template's "settle=<ms>") for the frame to render, captures the Game view.
  3. Prints one line per shot: PNG path and the scenario's own result line, plus "T <step> <sec>" timing lines.
  -Close runs ui-shots/codex-close.cs at the end. Play is left running (wm-play-fresh.ps1 -Stop ends it).
  -Machine mois2 drives a remote editor through remote-run.mjs (hold the editor lock first, env
  KARMO_EDITOR_OWNER; the editor is started when it is off). Remote capture is ScreenCapture at 1920x1080 fetched back.

  New screen = new template file in ui-shots/. A template must return a string starting with "SHOWN" on success.
  ASCII only (PowerShell 5.1 reads BOM-less files as cp949).

.EXAMPLE
  wm-ui-shot.ps1 -ProjectPath <tree> -Scenario codex-monster -Arg 0,18,28 -Mode 3d -OutDir C:\temp\shots
  wm-ui-shot.ps1 -Machine mois2 -Scenario village -Arg plaza -Variant ground -OutDir C:\temp\shots
#>
param(
  [string]$ProjectPath = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
  [string]$Scenario = 'codex-monster',
  [string[]]$Arg = @('0'),
  [ValidateSet('3d', '2d')][string]$Mode = '3d',
  [string]$OutDir = (Join-Path $env:TEMP 'wm-ui-shot'),
  [int]$Width = 1920,
  [int]$Height = 1080,
  [int]$SettleMs = 1500,
  [switch]$Close,
  # Remote editor (for example mois2). Needs the editor lock held by env KARMO_EDITOR_OWNER.
  [string]$Machine = '',
  # Scenario option, template token __VARIANT__ (village: ground)
  [string]$Variant = 'none'
)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force $OutDir | Out-Null
$templateDir = Join-Path $PSScriptRoot 'ui-shots'
$total = Get-Date

$remoteRun = $null
$remoteDir = $null
if ($Machine) {
  $dir = $PSScriptRoot
  while ($dir -and -not (Test-Path (Join-Path $dir 'memo\dotfiles\skills\unity\scripts\remote-run.mjs'))) { $dir = Split-Path $dir -Parent }
  if (-not $dir) { Write-Host 'remote-run.mjs not found above this script'; exit 2 }
  $remoteDir = Join-Path $dir 'memo\dotfiles\skills\unity\scripts'
  $remoteRun = Join-Path $remoteDir 'remote-run.mjs'
  if (-not $env:KARMO_EDITOR_OWNER) { $env:KARMO_EDITOR_OWNER = 'wmshot' + $PID }
}

function Invoke-Eval([string]$file) {
  if ($Machine) { return (& node $remoteRun --machine $Machine --eval $file 2>&1 | Out-String) }
  $text = unity command script eval --file $file --project-path $ProjectPath 2>&1 | Out-String
  return ($text -split "`r?`n" | Where-Object { $_ -notmatch 'claude-code-hint|NativeCommandError|CategoryInfo|FullyQualifiedErrorId|^At line|^\+ ' }) -join "`n"
}

function Invoke-Template([string]$name, [string]$argument) {
  $source = Get-Content (Join-Path $templateDir "$name.cs") -Raw
  $source = $source.Replace('__ARG__', $argument).Replace('__MODE__', $Mode).Replace('__VARIANT__', $Variant)
  $file = Join-Path $OutDir "run-$name.cs"
  [IO.File]::WriteAllText($file, $source, [Text.UTF8Encoding]::new($false))
  return Invoke-Eval $file
}

# 1. Play with the World loaded
$stateFile = Join-Path $OutDir 'state.cs'
[IO.File]::WriteAllText($stateFile, 'using UnityEditor; using WitchMendokusai; return EditorApplication.isPlaying ? (DungeonManager.Instance != null ? "WORLD" : "PLAY") : "EDIT";', [Text.UTF8Encoding]::new($false))
$stateText = Invoke-Eval $stateFile
Write-Host ("T state-probe {0}s ({1})" -f [int]((Get-Date) - $total).TotalSeconds, ($stateText.Trim() -split "`n" | Select-Object -Last 1))
if ($stateText -notmatch 'WORLD') {
  Write-Host 'not in World, running wm-play-fresh.ps1'
  & (Join-Path $PSScriptRoot 'wm-play-fresh.ps1') -ProjectPath $ProjectPath -Machine $Machine
  if ($LASTEXITCODE -ne 0) { Write-Host 'play did not reach World'; exit 2 }
}
Write-Host ("T world-ready-at {0}s" -f [int]((Get-Date) - $total).TotalSeconds)
if ($Machine) {
  $resFile = Join-Path $OutDir 'res.cs'
  [IO.File]::WriteAllText($resFile, "UnityEditor.PlayModeWindow.SetCustomRenderingResolution($Width, $Height, `"FHD`"); return `"res`";", [Text.UTF8Encoding]::new($false))
  Invoke-Eval $resFile | Out-Null
}

# 2. one shot per argument
$failed = 0
foreach ($item in $Arg) {
  $stepStart = Get-Date
  $result = ''
  for ($try = 0; $try -lt 25; $try++) {
    $result = (Invoke-Template $Scenario $item).Trim()
    if ($result -match 'SHOWN') { break }
    if ($result -notmatch 'WAIT') { break }
    Start-Sleep 2
  }
  if ($result -notmatch 'SHOWN') {
    Write-Host "FAIL $Scenario $item : $(($result -split "`n" | Select-Object -First 1))"
    $failed++
    continue
  }
  Write-Host ("T move {0}s" -f [int]((Get-Date) - $stepStart).TotalSeconds)
  $line = ($result -split "`n" | Where-Object { $_ -match 'SHOWN' } | Select-Object -First 1)
  $settle = $SettleMs
  if ($line -match 'settle=(\d+)') { $settle = [int]$Matches[1] }
  Start-Sleep -Milliseconds $settle
  $shotStart = Get-Date
  $suffix = if ($Variant -ne 'none') { $Variant } else { $Mode }
  $png = Join-Path $OutDir ("{0}-{1}-{2}.png" -f $Scenario, $item, $suffix)
  if ($Machine) {
    $remoteName = ('{0}_{1}_{2}.png' -f $Scenario, $item, $suffix) -replace '[^A-Za-z0-9_.]', '_'
    $capFile = Join-Path $OutDir 'cap.cs'
    $capText = 'using System.IO; using UnityEngine; Directory.CreateDirectory(@"C:\Users\masca\AppData\Local\wm-agent\gshots"); ScreenCapture.CaptureScreenshot(@"C:\Users\masca\AppData\Local\wm-agent\gshots\' + $remoteName + '"); return "cap";'
    [IO.File]::WriteAllText($capFile, $capText, [Text.UTF8Encoding]::new($false))
    Remove-Item $png -ErrorAction SilentlyContinue
    Invoke-Eval $capFile | Out-Null
    for ($try = 0; $try -lt 8 -and -not (Test-Path $png); $try++) {
      Start-Sleep 2
      node (Join-Path $remoteDir 'remote-fetch.mjs') --machine $Machine "C:/Users/masca/AppData/Local/wm-agent/gshots/$remoteName" $png 2>&1 | Out-Null
      if ((Test-Path $png) -and (Get-Item $png).Length -lt 1000) { Remove-Item $png }
    }
  }
  else {
    unity command capture game_view --source screen --width $Width --height $Height --output-path $png --project-path $ProjectPath 2>&1 | Out-Null
  }
  Write-Host ("T capture {0}s" -f [int]((Get-Date) - $shotStart).TotalSeconds)
  if (Test-Path $png) { Write-Host "$png | $line" }
  else { Write-Host "FAIL capture $png"; $failed++ }
}
Write-Host ("T total {0}s" -f [int]((Get-Date) - $total).TotalSeconds)

# 3. leave the screen closed when asked
if ($Close) { Invoke-Template 'codex-close' '0' | Out-Null }
exit ([int]($failed -gt 0))

<#
.SYNOPSIS
  One command: put a Play-mode UI screen in a known state and capture it. No hand-written eval per check.

.DESCRIPTION
  1. Makes sure the editor is in Play with the World loaded (runs wm-play-fresh.ps1 when it is not).
  2. For each -Arg: fills the scenario template (.claude/scripts/ui-shots/<Scenario>.cs, tokens __ARG__ and
     __MODE__), runs it in the editor, waits -SettleMs for the frame to render, captures the Game view.
  3. Prints one line per shot: PNG path and the scenario's own result line.
  -Close runs ui-shots/codex-close.cs at the end. Play is left running (wm-play-fresh.ps1 -Stop ends it).

  New screen = new template file in ui-shots/. A template must return a string starting with "SHOWN" on success.
  ASCII only (PowerShell 5.1 reads BOM-less files as cp949).

.EXAMPLE
  wm-ui-shot.ps1 -ProjectPath <tree> -Scenario codex-monster -Arg 0,18,28 -Mode 3d -OutDir C:\temp\shots
  wm-ui-shot.ps1 -ProjectPath <tree> -Scenario codex-monster -Arg 0 -Mode 2d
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
  [switch]$Close
)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force $OutDir | Out-Null
$templateDir = Join-Path $PSScriptRoot 'ui-shots'

function Invoke-Eval([string]$file) {
  $text = unity command script eval --file $file --project-path $ProjectPath 2>&1 | Out-String
  return ($text -split "`r?`n" | Where-Object { $_ -notmatch 'claude-code-hint|NativeCommandError|CategoryInfo|FullyQualifiedErrorId|^At line|^\+ ' }) -join "`n"
}

function Invoke-Template([string]$name, [string]$argument) {
  $source = Get-Content (Join-Path $templateDir "$name.cs") -Raw
  $source = $source.Replace('__ARG__', $argument).Replace('__MODE__', $Mode)
  $file = Join-Path $OutDir "run-$name.cs"
  [IO.File]::WriteAllText($file, $source, [Text.UTF8Encoding]::new($false))
  return Invoke-Eval $file
}

# 1. Play with the World loaded
$stateFile = Join-Path $OutDir 'state.cs'
[IO.File]::WriteAllText($stateFile, 'using UnityEditor; using WitchMendokusai; return EditorApplication.isPlaying ? (DungeonManager.Instance != null ? "WORLD" : "PLAY") : "EDIT";', [Text.UTF8Encoding]::new($false))
if ((Invoke-Eval $stateFile) -notmatch 'WORLD') {
  Write-Host 'not in World, running wm-play-fresh.ps1'
  & (Join-Path $PSScriptRoot 'wm-play-fresh.ps1') -ProjectPath $ProjectPath
  if ($LASTEXITCODE -ne 0) { Write-Host 'play did not reach World'; exit 2 }
}

# 2. one shot per argument
$failed = 0
foreach ($item in $Arg) {
  $result = (Invoke-Template $Scenario $item).Trim()
  if ($result -notmatch 'SHOWN') {
    Write-Host "FAIL $Scenario $item : $(($result -split "`n" | Select-Object -First 1))"
    $failed++
    continue
  }
  Start-Sleep -Milliseconds $SettleMs
  $png = Join-Path $OutDir ("{0}-{1}-{2}.png" -f $Scenario, $item, $Mode)
  unity command capture game_view --source screen --width $Width --height $Height --output-path $png --project-path $ProjectPath 2>&1 | Out-Null
  $line = ($result -split "`n" | Where-Object { $_ -match 'SHOWN' } | Select-Object -First 1)
  if (Test-Path $png) { Write-Host "$png | $line" }
  else { Write-Host "FAIL capture $png"; $failed++ }
}

# 3. leave the screen closed when asked
if ($Close) { Invoke-Template 'codex-close' '0' | Out-Null }
exit ([int]($failed -gt 0))

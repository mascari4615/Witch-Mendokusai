param(
    [Parameter(Mandatory = $true)][string]$BuildDirectory,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$UnityVersion,
    [string]$SourceCommit = $env:GITHUB_SHA,
    [string]$SourceRef = $env:GITHUB_REF
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/wm-build-card.ps1"
$report = Get-Content -LiteralPath (Join-Path $BuildDirectory 'build-report.json') -Raw | ConvertFrom-Json
if (-not $report.succeeded -or $report.result -ne 'Succeeded' -or $report.errors -ne 0) { throw 'Unity build report does not prove success' }
if (-not $report.development -or ([int]$report.buildOptions -band 1) -eq 0) { throw 'Not a genuine Unity Development player' }
if ($null -eq $report.scriptDebugging -or $null -eq $report.profilerAutoconnect -or $report.scriptDebugging -or $report.profilerAutoconnect) { throw 'Script debugger and profiler must be disabled' }
if ($report.target -ne 'windows' -or $report.version -ne "$Version+$($SourceCommit.Substring(0, 9))") { throw 'Build target/version differs from publication' }
if (-not (Test-Path -LiteralPath (Join-Path $BuildDirectory 'WitchMendokusai.exe'))) { throw 'Game executable missing' }
if (-not (Test-Path -LiteralPath (Join-Path $BuildDirectory 'WitchMendokusai_Data'))) { throw 'Game data missing' }
$token = Join-Path (Get-Location) 'Assets/_WitchMendokusai/Core/Resources/DeviceLogToken.txt'
if ($env:WM_DEVICE_LOG_TOKEN -or (Test-Path -LiteralPath $token)) { throw 'Device-log credential must be absent' }
$tag = "v$Version"
$name = "WitchMendokusai-$tag-windows.zip"
$staging = Join-Path (Split-Path $BuildDirectory -Parent) "$name.$env:GITHUB_RUN_ID.building"
if (Test-Path -LiteralPath $staging) { throw 'Staging archive exists' }
New-ShippableZip -SourceDir $BuildDirectory -ZipPath $staging -ExcludeSymbols
$publicDir = Join-Path $BuildDirectory 'public'
New-Item -ItemType Directory -Path $publicDir | Out-Null
$zip = Join-Path $publicDir $name
Move-Item -LiteralPath $staging -Destination $zip
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = @($archive.Entries | ForEach-Object { $_.FullName })
    if ('WitchMendokusai.exe' -notin $entries) { throw 'ZIP has no game executable' }
    $forbidden = @($entries | Where-Object { $_ -match '(?i)(DeviceLogToken|\.pdb$|\.mdb$|\.env($|/)|build-report\.json$|unity-build\.log$|DoNotShip|BackUpThisFolder)' })
    if ($forbidden.Count -gt 0) { throw 'ZIP contains private diagnostics or symbols' }
} finally { $archive.Dispose() }
$digest = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$manifest = [ordered]@{
    schemaVersion = 1; version = $Version; tag = $tag; channel = 'development'
    development = $true; platform = 'windows-x64'; status = 'ready'
    bundleVersion = $report.version; unityVersion = $UnityVersion
    builtAtUtc = $report.finishedAtUtc
    source = @{ repository = "https://github.com/$env:GITHUB_REPOSITORY"; commit = $SourceCommit; ref = $SourceRef; baseRef = 'main' }
    ci = @{ event = $env:GITHUB_EVENT_NAME; runId = $env:GITHUB_RUN_ID; runUrl = "$env:GITHUB_SERVER_URL/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID"; orchestrationCommit = $env:GITHUB_SHA }
    asset = @{ name = $name; url = "https://github.com/$env:GITHUB_REPOSITORY/releases/download/$tag/$name"; bytes = (Get-Item -LiteralPath $zip).Length; sha256 = $digest }
    diagnostics = @{ scriptDebugging = $false; profilerAutoconnect = $false; deviceLogTokenIncluded = $false; debugSymbolsIncluded = $false }
    verification = @{ buildResult = $report.result; buildOptions = $report.buildOptions; errors = $report.errors; warnings = $report.warnings; zipEntryCount = $entries.Count }
}
$utf8 = [Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText((Join-Path $publicDir "WitchMendokusai-$tag-windows.manifest.json"), ($manifest | ConvertTo-Json -Depth 8), $utf8)
$notesRoot = Join-Path (Split-Path $PSScriptRoot -Parent) 'release-notes'
$playerNotesPath = Join-Path $notesRoot "$Version.md"
if (-not (Test-Path -LiteralPath $playerNotesPath)) { $playerNotesPath = Join-Path $notesRoot 'development.md' }
$playerNotes = [IO.File]::ReadAllText($playerNotesPath).Trim().Replace('{{version}}', $tag)
$notes = @"
<!-- wm:public-notes:start -->
$playerNotes
<!-- wm:public-notes:end -->

## Build metadata
Source: $SourceCommit
Unity: $UnityVersion
SHA-256: $digest
Development: true; script debugging: false; profiler autoconnect: false; device-log credentials: absent; debug symbols: excluded.
"@
[IO.File]::WriteAllText((Join-Path $publicDir 'release-notes.md'), $notes, $utf8)
Write-Host "Verified Development player: $tag / $($manifest.asset.bytes) bytes / SHA256 $digest"

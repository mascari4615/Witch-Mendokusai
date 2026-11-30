$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ("wm-public-artifact-test-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
$env:GITHUB_SHA = '0123456789abcdef0123456789abcdef01234567'
$env:GITHUB_RUN_ID = '123'
$env:GITHUB_RUN_NUMBER = '1'
$env:GITHUB_REPOSITORY = 'mascari4615/Witch-Mendokusai'
$env:GITHUB_SERVER_URL = 'https://github.com'
$env:GITHUB_REF = 'refs/tags/v0.0.10-dev.1'
$env:GITHUB_EVENT_NAME = 'workflow_dispatch'
$env:WM_DEVICE_LOG_TOKEN = ''
$script:fixtureNumber = 0
function New-Fixture {
    param([hashtable]$Changes = @{})
    $script:fixtureNumber++
    $dir = Join-Path $root "fixture-$script:fixtureNumber"
    New-Item -ItemType Directory -Path (Join-Path $dir 'WitchMendokusai_Data') -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $dir 'WitchMendokusai.exe') -Value 'fixture - never executed'
    Set-Content -LiteralPath (Join-Path $dir 'WitchMendokusai.pdb') -Value 'private symbol fixture'
    Set-Content -LiteralPath (Join-Path $dir 'unity-build.log') -Value 'private path fixture'
    $r = @{ succeeded = $true; result = 'Succeeded'; errors = 0; warnings = 0; development = $true; buildOptions = 1; scriptDebugging = $false; profilerAutoconnect = $false; target = 'windows'; version = '0.0.10-dev.1+012345678'; finishedAtUtc = '2026-11-30T00:00:00Z' }
    foreach ($key in $Changes.Keys) { $r[$key] = $Changes[$key] }
    $r | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $dir 'build-report.json') -Encoding utf8
    return $dir
}
function Must-Reject {
    param([hashtable]$Changes)
    $dir = New-Fixture $Changes
    $rejected = $false
    try { & "$PSScriptRoot/wm-public-artifact.ps1" -BuildDirectory $dir -Version '0.0.10-dev.1' -UnityVersion '7000.0.0a12' }
    catch { $rejected = $true }
    if (-not $rejected) { throw 'Invalid public build was accepted' }
}
foreach ($changes in @(@{development = $false}, @{buildOptions = 0}, @{scriptDebugging = $true}, @{profilerAutoconnect = $true}, @{version = '0.0.9'}, @{errors = 1})) { Must-Reject $changes }
$valid = New-Fixture
$sourceCommit = $env:GITHUB_SHA
$env:GITHUB_SHA = 'abcdef0123456789abcdef0123456789abcdef01'
& "$PSScriptRoot/wm-public-artifact.ps1" -BuildDirectory $valid -Version '0.0.10-dev.1' -UnityVersion '7000.0.0a12' -SourceCommit $sourceCommit -SourceRef 'refs/tags/v0.0.10-dev.1'
$manifest = Get-Content (Join-Path $valid 'public/WitchMendokusai-v0.0.10-dev.1-windows.manifest.json') -Raw | ConvertFrom-Json
if ($manifest.status -ne 'ready' -or -not $manifest.development -or $manifest.diagnostics.deviceLogTokenIncluded) { throw 'Incorrect manifest' }
if ($manifest.source.commit -ne $sourceCommit -or $manifest.ci.orchestrationCommit -ne $env:GITHUB_SHA) { throw 'Player and orchestration provenance conflated' }
$notes = [IO.File]::ReadAllText((Join-Path $valid 'public/release-notes.md'))
$playerNotes = [regex]::Match($notes, '(?s)<!-- wm:public-notes:start -->(.*?)<!-- wm:public-notes:end -->').Groups[1].Value
if (-not $playerNotes.Contains([string][char]0xAC1C) -or $playerNotes -match 'Source:|SHA-256:|##') { throw 'Player notes contain operational metadata or lost Korean text' }
$zip = Join-Path $valid 'public/WitchMendokusai-v0.0.10-dev.1-windows.zip'
if ($manifest.asset.sha256 -ne (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'Digest mismatch' }
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $names = @($archive.Entries | ForEach-Object { $_.FullName })
    if ('WitchMendokusai.exe' -notin $names -or @($names | Where-Object { $_ -match '\.pdb$|unity-build.log|build-report.json' }).Count) { throw 'Public ZIP filtering failed' }
} finally { $archive.Dispose() }
$env:GITHUB_SHA = $sourceCommit
$env:WM_DEVICE_LOG_TOKEN = 'fixture-only'
Must-Reject @{}
$env:WM_DEVICE_LOG_TOKEN = ''
Write-Host 'PASS: reject nondevelopment/debug/profiler/wrong-version/errors/credentials; manifest digest and symbol filtering'

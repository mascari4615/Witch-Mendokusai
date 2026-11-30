param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$BuildRoot = 'C:\wm-builds'
)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)-dev\.([1-9][0-9]*)$') { throw 'Expected SemVer development prerelease' }
if ($env:WM_DEVICE_LOG_TOKEN) { throw 'Public builds must not receive a device-log credential' }
. "$PSScriptRoot/wm-unity-resolve.ps1"
. "$PSScriptRoot/wm-build-card.ps1"
$unity = Resolve-UnityEditor -Platform windows -InstallLogDir $env:RUNNER_TEMP
$root = (Get-Location).Path
$sourceCommit = (git rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $sourceCommit -notmatch '^[0-9a-f]{40}$') { throw 'Cannot resolve exact player source' }
$outDir = Join-Path $BuildRoot "public-$Version-$env:GITHUB_RUN_ID"
$publicDir = Join-Path $outDir 'public'
if (Test-Path -LiteralPath $outDir) { throw 'Output exists; use a fresh run instead of overwriting' }
New-Item -ItemType Directory -Path $outDir | Out-Null
$resourceDir = Join-Path $root 'Assets/_WitchMendokusai/Core/Resources'
$token = Join-Path $resourceDir 'DeviceLogToken.txt'
if (Test-Path -LiteralPath $token) { throw 'Device-log token asset must be absent' }
$info = [ordered]@{
    commit = $sourceCommit; branch = "v$Version"
    buildNumber = [int]$env:GITHUB_RUN_NUMBER
    builtAtKst = [DateTime]::UtcNow.AddHours(9).ToString('yyyy-MM-dd HH:mm')
    channel = 'dev'; platform = 'windows'; unityVersion = $unity.Version
    runUrl = "$env:GITHUB_SERVER_URL/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID"
    dirty = $false
}
[IO.File]::WriteAllText((Join-Path $resourceDir 'BuildInfo.json'), ($info | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
$exe = Join-Path $outDir 'WitchMendokusai.exe'
$report = Join-Path $outDir 'build-report.json'
$log = Join-Path $outDir 'unity-build.log'
$arguments = @('-quit', '-batchmode', '-nographics', '-projectPath', "`"$root`"", '-logFile', "`"$log`"", '-executeMethod', 'WitchMendokusai.EditorTools.WMBuilder.BuildFromCLI', '-buildTarget', 'Win64', '-wmTarget', 'windows', '-wmDev', '-wmVersion', $Version, '-wmOut', "`"$exe`"", '-wmReport', "`"$report`"", '-wmBuildNumber', $env:GITHUB_RUN_NUMBER, '-wmCommit', $sourceCommit.Substring(0, 9))
try {
    $process = Start-Process -FilePath $unity.Exe -ArgumentList $arguments -PassThru -WindowStyle Hidden
    while (-not $process.HasExited) {
        Start-Sleep -Seconds 20
        if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 3 | Write-Host }
    }
    $process.Refresh()
    if ($process.ExitCode -ne 0) { throw "Unity failed: $($process.ExitCode). Inspect runner log." }
    & "$PSScriptRoot/wm-public-artifact.ps1" -BuildDirectory $outDir -Version $Version -UnityVersion $unity.Version -SourceCommit $sourceCommit -SourceRef "refs/tags/v$Version"
    if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw 'Public artifact verification failed' }
    "public_dir=$publicDir" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
} finally {
    $seed = Join-Path $resourceDir 'BuildInfo.json'
    if (Test-Path -LiteralPath $seed) { Remove-Item -LiteralPath $seed -Force }
}

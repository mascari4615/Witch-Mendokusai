param(
    [string]$Archive = $env:WM_FMOD_ARCHIVE
)

$ErrorActionPreference = 'Stop'
$packageName = 'com.fmod.fmod-for-unity.v204'
$version = '2.4.0'
$archiveHash = '4D4FF8080710AA4F781D516E7998EB36070996E9C69725E09573037E3F9D5600'
$root = Split-Path -Parent $PSScriptRoot
$package = Join-Path $root "Packages/$packageName"
$patch = Join-Path $PSScriptRoot 'fmod-unity7-serialized-guid.patch'
$metaPatch = Join-Path $PSScriptRoot 'fmod-unity7-plugin-importer-v2.patch'
$eventPatch = Join-Path $PSScriptRoot 'fmod-unity7-package-event-bounds.patch'
$developmentPatch = Join-Path $PSScriptRoot 'fmod-unity7-development-build.patch'
$obsoletePatch = Join-Path $PSScriptRoot 'fmod-unity7-obsolete-warning.patch'
$patchHash = (Get-FileHash -LiteralPath $patch -Algorithm SHA256).Hash
$metaPatchHash = (Get-FileHash -LiteralPath $metaPatch -Algorithm SHA256).Hash
$eventPatchHash = (Get-FileHash -LiteralPath $eventPatch -Algorithm SHA256).Hash
$developmentPatchHash = (Get-FileHash -LiteralPath $developmentPatch -Algorithm SHA256).Hash
$obsoletePatchHash = (Get-FileHash -LiteralPath $obsoletePatch -Algorithm SHA256).Hash
$markerText = "$archiveHash $patchHash $metaPatchHash $eventPatchHash $developmentPatchHash $obsoletePatchHash"
$marker = Join-Path $package '.wm-fmod-package'
$upgradeExisting = $false

if (Test-Path -LiteralPath $package) {
    $hasAsmdef = Test-Path -LiteralPath (Join-Path $package 'FMODUnity.asmdef') -PathType Leaf
    $existingMarker = if (Test-Path -LiteralPath $marker -PathType Leaf) { (Get-Content -LiteralPath $marker -Raw).Trim() } else { '' }
    if ($hasAsmdef -and $existingMarker -eq $markerText) {
        Write-Output "FMOD $version ready"
        exit 0
    }
    # 같은 공식 아카이브 구버전 마커 - 변경 파일만 교체해 에디터 DLL 잠금 회피
    if ($hasAsmdef -and $existingMarker.StartsWith("$archiveHash ", [StringComparison]::Ordinal)) {
        $upgradeExisting = $true
    } else {
        throw "Unexpected existing FMOD package at $package. Move it aside before preparing the locked package."
    }
}

if (!$Archive) {
    $Archive = 'C:/wm-tool-cache/fmod/2.04.00/fmodstudio20400.tgz'
}
if (!(Test-Path -LiteralPath $Archive -PathType Leaf)) {
    throw 'FMOD archive missing. Set WM_FMOD_ARCHIVE to the official fmodstudio20400.tgz.'
}
$Archive = (Resolve-Path -LiteralPath $Archive).Path
if ((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -ne $archiveHash) {
    throw 'Official FMOD archive SHA-256 mismatch.'
}

$temp = Join-Path ([IO.Path]::GetTempPath()) ('wm-fmod-' + [Guid]::NewGuid().ToString('N'))
New-Item -Path $temp -ItemType Directory | Out-Null
try {
    # Windows tar 를 직접 지정. git 훅처럼 PATH 앞에 Git 의 /usr/bin 이 오면 Git tar 가 잡히고, 그 tar 는 C:/ 경로를 원격 호스트로 읽어 실패
    if (!$env:SystemRoot) { throw 'SystemRoot missing: Windows tar.exe cannot be located.' }
    $tar = Join-Path $env:SystemRoot 'System32\tar.exe'
    if (!(Test-Path -LiteralPath $tar -PathType Leaf)) { throw "Windows tar.exe missing: $tar" }
    & $tar -xzf $Archive --strip-components 1 -C $temp
    if ($LASTEXITCODE -ne 0) { throw 'FMOD archive extraction failed.' }
    $identity = Get-Content -LiteralPath (Join-Path $temp 'package.json') -Raw | ConvertFrom-Json
    if ($identity.name -ne $packageName -or $identity.version -ne $version) {
        throw 'Unexpected FMOD package identity.'
    }
    # 줄바꿈 경고가 Stop 에 걸리지 않게 종료 코드로 판정
    $ErrorActionPreference = 'Continue'
    & git -C $temp apply --unidiff-zero -p4 $patch
    $patchExit = $LASTEXITCODE
    if ($patchExit -eq 0) {
        & git -C $temp apply --unidiff-zero -p1 $metaPatch
        $metaExit = $LASTEXITCODE
    } else {
        $metaExit = 0
    }
    if ($patchExit -eq 0 -and $metaExit -eq 0) {
        & git -C $temp apply --unidiff-zero -p1 $eventPatch
        $eventExit = $LASTEXITCODE
    } else {
        $eventExit = 0
    }
    # Unity 7 에서 사라진 DEVELOPMENT_BUILD 를 WMBuilder 가 개발 빌드에 넣는 FMOD_LOGGING 으로 교체 (UAC0009 경고 제거)
    if ($patchExit -eq 0 -and $metaExit -eq 0 -and $eventExit -eq 0) {
        & git -C $temp apply --unidiff-zero -p1 $developmentPatch
        $developmentExit = $LASTEXITCODE
    } else {
        $developmentExit = 0
    }
    # Unity 7 에서 obsolete 된 IProcessSceneWithReport 의 CS0618 경고를 pragma 로 억제 (동작 불변)
    if ($patchExit -eq 0 -and $metaExit -eq 0 -and $eventExit -eq 0 -and $developmentExit -eq 0) {
        & git -C $temp apply --unidiff-zero -p1 $obsoletePatch
        $obsoleteExit = $LASTEXITCODE
    } else {
        $obsoleteExit = 0
    }
    $ErrorActionPreference = 'Stop'
    if ($patchExit -ne 0) { throw 'WM FMOD serialization patch failed.' }
    if ($metaExit -ne 0) { throw 'WM FMOD Unity 7 plugin importer v2 patch failed.' }
    if ($eventExit -ne 0) { throw 'WM FMOD package event bounds patch failed.' }
    if ($developmentExit -ne 0) { throw 'WM FMOD development build symbol patch failed.' }
    if ($obsoleteExit -ne 0) { throw 'WM FMOD obsolete warning suppression patch failed.' }

    if ($upgradeExisting) {
        # 기존 폴더 유지 - 내용이 다른 파일만 교체해 에디터 DLL 잠금 회피
        $srcRoot = (Resolve-Path -LiteralPath $temp).Path.TrimEnd('\', '/')
        $dstRoot = (Resolve-Path -LiteralPath $package).Path.TrimEnd('\', '/')
        foreach ($file in Get-ChildItem -LiteralPath $srcRoot -Recurse -File) {
            $rel = $file.FullName.Substring($srcRoot.Length + 1)
            $dstFile = Join-Path $dstRoot $rel
            $needCopy = !(Test-Path -LiteralPath $dstFile -PathType Leaf)
            if (!$needCopy) {
                $srcHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
                $dstHash = (Get-FileHash -LiteralPath $dstFile -Algorithm SHA256).Hash
                if ($srcHash -ne $dstHash) { $needCopy = $true }
            }
            if ($needCopy) {
                $dstDir = Split-Path -Parent $dstFile
                if (!(Test-Path -LiteralPath $dstDir -PathType Container)) {
                    New-Item -Path $dstDir -ItemType Directory -Force | Out-Null
                }
                Copy-Item -LiteralPath $file.FullName -Destination $dstFile -Force
            }
        }
        Set-Content -LiteralPath $marker -Value $markerText -Encoding ascii
    } else {
        $packagesParent = Split-Path -Parent $package
        if (!(Test-Path -LiteralPath $packagesParent -PathType Container)) {
            New-Item -Path $packagesParent -ItemType Directory -Force | Out-Null
        }
        Set-Content -LiteralPath (Join-Path $temp '.wm-fmod-package') -Value $markerText -Encoding ascii
        Move-Item -LiteralPath $temp -Destination $package
    }
    Write-Output "FMOD $version ready"
} finally {
    if (Test-Path -LiteralPath $temp) {
        $resolvedTemp = (Resolve-Path -LiteralPath $temp).Path
        $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
        if (!$resolvedTemp.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'FMOD staging directory escaped its temporary root.'
        }
        Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
    }
}

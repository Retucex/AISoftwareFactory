# bootstrap.ps1 [install options]: first install on a Windows machine without the
# .NET SDK. What bootstrap.sh does on Linux and macOS: picks this machine's
# platform, downloads the factory binary the lockfile names, refuses it unless its
# sha256 matches, then runs `factory install` with it.
# Run from a toolkit checkout, e.g. one cloned at a release tag:
#
#   git clone --depth 1 --branch v<version> <toolkit repo> factory-toolkit
#   powershell -ExecutionPolicy Bypass -File factory-toolkit\tools\factory\bootstrap.ps1
#
# Works in Windows PowerShell 5.1 and PowerShell 7. Needs only what a release
# needs: node, npm and git. ASCII only: 5.1 reads a file without a BOM as ANSI.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # 5.1 downloads many times slower while it draws progress

function Die($message) { [Console]::Error.WriteLine("bootstrap: $message"); exit 1 }

if ([Environment]::OSVersion.Platform -ne 'Win32NT') { Die 'this is for Windows; on Linux and macOS run: sh tools/factory/bootstrap.sh' }
$toolkit = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$lock = Join-Path $toolkit 'factory.lock.yml'
if (-not (Test-Path -LiteralPath $lock)) { Die "lockfile not found: $lock" }

# The machine's CPU, from the registry: an emulated shell's own environment names the CPU it emulates.
$cpu = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment').PROCESSOR_ARCHITECTURE
switch ($cpu) {
    'AMD64' { $platform = 'win-x64' }
    'ARM64' { $platform = 'win-arm64' }
    default { Die "unsupported CPU: $cpu" }
}

# url and sha256 of this platform's item in the lockfile's binaries section.
$inBinaries = $false; $item = $null; $url = $null; $sha = $null
foreach ($raw in Get-Content -LiteralPath $lock) {
    $line = $raw -replace '[ \t]+#.*$', ''
    if ($line -match '^[^ \t-]') { $inBinaries = $line -match '^binaries:'; continue }
    if (-not $inBinaries -or $line -notmatch '^[ \t]*(- )?([\w-]+):[ \t]*(.*)$') { continue }
    if ($Matches[2] -eq 'platform') { $item = $Matches[3] }
    elseif ($item -eq $platform -and $Matches[2] -eq 'url') { $url = $Matches[3] }
    elseif ($item -eq $platform -and $Matches[2] -eq 'sha256') { $sha = $Matches[3] }
}
if (-not $url -or -not $sha) { Die "the lockfile lists no factory binary for $platform" }

$tmp = Join-Path ([IO.Path]::GetTempPath()) ('factory-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp | Out-Null
$before = $env:FACTORY_BIN, $env:FACTORY_TOOLKIT_DIR
$code = 1
try {
    $bin = Join-Path $tmp 'factory.exe'
    Write-Host "Downloading the factory binary for $platform`n  $url"
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    try { Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $bin }
    catch { Die "download failed: $url ($($_.Exception.Message))" }

    $got = (Get-FileHash -Algorithm SHA256 -LiteralPath $bin).Hash.ToLowerInvariant()
    if ($got -ne $sha) { Die "refusing the download: its sha256 is $got, the lockfile says $sha" }
    Write-Host "  ok    sha256 $sha"

    $env:FACTORY_BIN = $bin
    $env:FACTORY_TOOLKIT_DIR = $toolkit
    & $bin install @args
    $code = $LASTEXITCODE
}
finally {
    $env:FACTORY_BIN, $env:FACTORY_TOOLKIT_DIR = $before
    Remove-Item -Recurse -Force -LiteralPath $tmp -ErrorAction SilentlyContinue
}
exit $code

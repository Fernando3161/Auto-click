param([string]$OutputDirectory = "artifacts/portable")

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Push-Location $repo
try {
    $output = [IO.Path]::GetFullPath($OutputDirectory)
    if ((Test-Path -LiteralPath $output) -and @(Get-ChildItem -LiteralPath $output -Force).Count -ne 0) {
        throw "Publish output is not empty: $output. Choose a fresh directory."
    }
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    dotnet publish src/AutoClick.Windows/AutoClick.Windows.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false -o $output
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }

    $files = @(Get-ChildItem -LiteralPath $output -File -Recurse -Force)
    $exe = Join-Path $output 'AutoClicker.exe'
    if ($files.Count -ne 1 -or $files[0].FullName -ne $exe) {
        throw "Expected exactly one published file, AutoClicker.exe. Found: $($files.Name -join ', ')"
    }
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe).FileVersion
    if ($version -ne '1.0.1.0') { throw "Unexpected file version: $version" }

    # Run only the EXE, from a fresh path containing spaces and with a fresh extraction cache.
    # This is a headless package load check, not an interactive desktop test.
    $temp = Join-Path ([IO.Path]::GetTempPath()) ("AutoClicker package check " + [guid]::NewGuid().ToString('N'))
    $oldExtract = $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR
    try {
        New-Item -ItemType Directory -Path $temp | Out-Null
        $isolated = Join-Path $temp 'AutoClicker.exe'
        Copy-Item -LiteralPath $exe -Destination $isolated
        $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR = Join-Path $temp 'runtime-cache'
        $process = Start-Process -FilePath $isolated -ArgumentList '--package-check' -WorkingDirectory $temp -WindowStyle Hidden -PassThru
        try {
            # Retain the process handle so Windows PowerShell also reports ExitCode.
            $null = $process.Handle
            if (-not $process.WaitForExit(60000)) {
                $process.Kill()
                $process.WaitForExit()
                throw "Package check timed out."
            }
            if ($process.ExitCode -ne 0) { throw "Package check failed ($($process.ExitCode))." }
        } finally { $process.Dispose() }
        Write-Host "PACKAGE_CHECK: PASS (isolated single EXE, path with spaces, fresh runtime extraction)"
    } finally {
        $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR = $oldExtract
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
    }

    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $bytes = (Get-Item -LiteralPath $exe).Length
    $commit = (git rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0) { throw "Could not determine source commit." }
    $sdk = (dotnet --version).Trim()
    if ($LASTEXITCODE -ne 0) { throw "Could not determine SDK version." }
    "$hash  AutoClicker.exe" | Set-Content -LiteralPath (Join-Path $output 'AutoClicker.exe.sha256') -Encoding ascii
    @(
        'Product: AutoClicker 1.0.1'
        "Source commit: $commit"
        "SDK: $sdk"
        "OS: $([Environment]::OSVersion.VersionString)"
        'Target: win-x64; self-contained; compressed single file; native library extraction; no trimming'
        "Executable bytes: $bytes"
        "SHA-256: $hash"
        'Package check: PASS (headless, not Windows GUI acceptance)'
    ) | Set-Content -LiteralPath (Join-Path $output 'build-info.txt') -Encoding utf8
    Write-Host "EXE_BYTES: $bytes"
    Write-Host "EXE_SHA256: $hash"
    Write-Host "SOURCE_COMMIT: $commit"
} finally {
    Pop-Location
}

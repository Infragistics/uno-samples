<#
.SYNOPSIS
    Builds and runs the combined Samples Browser on one platform.

.DESCRIPTION
    Wraps `dotnet run` with the right target framework, so you don't need Visual Studio.
    Web (WebAssembly) opens the app in your default browser once the local server is ready;
    press Ctrl+C in this window to stop it.
    Android installs and opens the app on a USB-connected phone (USB debugging on) or an
    emulator, starting an existing emulator when nothing is connected. With -Apk it instead
    builds an installable .apk file into the repo's artifacts folder, to send to a phone.

.EXAMPLE
    .\scripts\run-browser.ps1 -Platform Web
.EXAMPLE
    .\scripts\run-browser.ps1 -Platform Desktop
.EXAMPLE
    .\scripts\run-browser.ps1 -Platform Android
.EXAMPLE
    .\scripts\run-browser.ps1 -Platform Android -Apk
#>
param(
    [ValidateSet('Desktop', 'Web', 'Android')]
    [string]$Platform = 'Desktop',

    # Release builds take longer to compile but run faster (closer to the public site).
    [switch]$Release,

    # Android only: build a Release .apk to share instead of installing on a device.
    [switch]$Apk
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project  = Join-Path $repoRoot 'browser\SamplesBrowser\SamplesBrowser.csproj'
$config   = if ($Release -or $Apk) { 'Release' } else { 'Debug' }
$tfm      = @{ Desktop = 'net10.0-desktop'; Web = 'net10.0-browserwasm'; Android = 'net10.0-android' }[$Platform]

function Find-AndroidSdk {
    $candidates = @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT,
                    (Join-Path $env:LOCALAPPDATA 'Android\Sdk'),
                    (Join-Path ${env:ProgramFiles(x86)} 'Android\android-sdk'))
    foreach ($dir in $candidates) {
        if ($dir -and (Test-Path (Join-Path $dir 'platform-tools\adb.exe'))) { return $dir }
    }
    return $null
}

function Get-AndroidDevices([string]$adb) {
    # Lines look like "emulator-5554<TAB>device"; skip "unauthorized"/"offline" entries.
    & $adb devices 2>$null | Where-Object { $_ -match '^\S+\s+device$' } | ForEach-Object { ($_ -split '\s+')[0] }
}

function Invoke-Android {
    # adb and the emulator write progress to stderr; don't let PowerShell treat it as fatal.
    $ErrorActionPreference = 'Continue'

    $workloads = & dotnet workload list 2>$null | Out-String
    if ($workloads -notmatch '(?m)^\s*android\s') {
        Write-Host "Installing the .NET Android build tools (one-time, may ask for administrator rights)..." -ForegroundColor Yellow
        & dotnet workload install android
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    $sdk = Find-AndroidSdk
    if (-not $sdk) {
        $sdk = Join-Path $env:LOCALAPPDATA 'Android\Sdk'
        $jdk = Join-Path $env:LOCALAPPDATA 'Android\openjdk'
        Write-Host "The Android SDK wasn't found. Installing it and Java into $sdk (one-time, several minutes)..." -ForegroundColor Yellow
        & dotnet build $project -f $tfm -t:InstallAndroidDependencies "-p:AndroidSdkDirectory=$sdk" "-p:JavaSdkDirectory=$jdk" -p:AcceptAndroidSDKLicenses=True
        if ($LASTEXITCODE -ne 0 -or -not (Find-AndroidSdk)) {
            Write-Host "Couldn't install the Android SDK automatically. Install Android Studio from https://developer.android.com/studio, open it once, then run this again." -ForegroundColor Red
            exit 1
        }
        $env:ANDROID_HOME = $sdk
    }
    $adb = Join-Path $sdk 'platform-tools\adb.exe'

    if ($Apk) {
        Write-Host "Building an installable Android app file (.apk). The first build can take 10 minutes or more..." -ForegroundColor Cyan
        & dotnet publish $project -f $tfm -c Release -p:AndroidPackageFormat=apk "-p:AndroidSdkDirectory=$sdk"
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Build failed. Copy the red error lines above and send them to the dev team." -ForegroundColor Red
            exit $LASTEXITCODE
        }
        $built = Get-ChildItem (Join-Path $repoRoot "browser\SamplesBrowser\bin\Release\$tfm") -Recurse -Filter '*-Signed.apk' |
                 Sort-Object LastWriteTime -Descending | Select-Object -First 1
        $outDir = Join-Path $repoRoot 'artifacts'
        New-Item -ItemType Directory -Force $outDir | Out-Null
        $dest = Join-Path $outDir 'IG-Uno-Samples.apk'
        Copy-Item $built.FullName $dest -Force
        Write-Host "Done: $dest" -ForegroundColor Green
        Write-Host "Send this file to the phone (email, Teams, Google Drive), tap it there, and allow installing from that app when Android asks." -ForegroundColor Green
        Start-Process explorer.exe "/select,`"$dest`""
        return
    }

    $devices = @(Get-AndroidDevices $adb)
    if ($devices.Count -eq 0) {
        $emulator = Join-Path $sdk 'emulator\emulator.exe'
        $avds = if (Test-Path $emulator) { @(& $emulator -list-avds 2>$null | Where-Object { $_ -and $_ -notmatch '^(INFO|WARNING|ERROR)' }) } else { @() }
        if ($avds.Count -eq 0) {
            Write-Host "No Android phone or emulator found." -ForegroundColor Red
            Write-Host "  - Phone: turn on Developer options and USB debugging, connect it by USB, and tap Allow on the phone." -ForegroundColor Red
            Write-Host "  - Emulator: create one in Android Studio's Device Manager." -ForegroundColor Red
            Write-Host "Then run this again." -ForegroundColor Red
            exit 1
        }
        # Prefer a phone-sized emulator over a tablet one.
        $avd = ($avds | Where-Object { $_ -notmatch 'tablet' } | Select-Object -First 1)
        if (-not $avd) { $avd = $avds[0] }
        Write-Host "Starting the Android emulator '$avd'..." -ForegroundColor Cyan
        Start-Process $emulator -ArgumentList '-avd', $avd -WindowStyle Minimized
        & $adb wait-for-device
        $deadline = (Get-Date).AddMinutes(4)
        while ((& $adb shell getprop sys.boot_completed 2>$null) -notmatch '1') {
            if ((Get-Date) -gt $deadline) { Write-Host "The emulator didn't finish starting. Run this again." -ForegroundColor Red; exit 1 }
            Start-Sleep -Seconds 3
        }
        $devices = @(Get-AndroidDevices $adb)
    }
    $target = $devices[0]
    if ($devices.Count -gt 1) { Write-Host "Several devices connected; using $target." -ForegroundColor Yellow }

    Write-Host "Building and installing the Samples Browser on $target ($config). The first build can take 10 minutes or more..." -ForegroundColor Cyan
    & dotnet build $project -f $tfm -c $config -t:Run "-p:AndroidSdkDirectory=$sdk" "-p:AdbTarget=-s $target"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Build failed. Copy the red error lines above and send them to the dev team." -ForegroundColor Red
        exit $LASTEXITCODE
    }
    Write-Host "The Samples Browser is open on $target." -ForegroundColor Green
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "The .NET SDK isn't installed. Install .NET 10 from https://dotnet.microsoft.com/download, then run this again." -ForegroundColor Red
    exit 1
}
$sdks = & dotnet --list-sdks
if (-not ($sdks | Where-Object { $_ -match '^(1[0-9])\.' })) {
    Write-Host "A .NET 10 (or newer) SDK is required. Install it from https://dotnet.microsoft.com/download, then run this again." -ForegroundColor Red
    exit 1
}
if ($Platform -eq 'Web') {
    $workloads = & dotnet workload list 2>$null | Out-String
    if ($workloads -notmatch 'wasm-tools') {
        Write-Host "Installing the WebAssembly build tools (one-time, may ask for administrator rights)..." -ForegroundColor Yellow
        & dotnet workload install wasm-tools
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}
if ($Platform -eq 'Android') {
    Invoke-Android
    exit 0
}

Write-Host "Building the Samples Browser for $Platform ($config). The first build can take several minutes..." -ForegroundColor Cyan
& dotnet build $project -f $tfm -c $config
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed. Copy the red error lines above and send them to the dev team." -ForegroundColor Red
    exit $LASTEXITCODE
}

if ($Platform -eq 'Desktop') {
    Write-Host "Starting the desktop app..." -ForegroundColor Cyan
    & dotnet run --project $project -f $tfm -c $config --no-build
    exit $LASTEXITCODE
}

# Web: start the local server, open the first http URL it reports, keep streaming its output.
Write-Host "Starting the local web server. Press Ctrl+C here to stop it." -ForegroundColor Cyan
# dotnet run writes informational lines to stderr; Windows PowerShell 5.1 would turn them into
# terminating errors under 'Stop' once merged with 2>&1.
$ErrorActionPreference = 'Continue'
$opened = $false
& dotnet run --project $project -f $tfm -c $config --no-build 2>&1 | ForEach-Object {
    $line = "$_"
    Write-Host $line
    if (-not $opened -and $line -match 'App url:\s*(http://\S+)') {
        $opened = $true
        Write-Host "Opening $($Matches[1]) in your browser..." -ForegroundColor Green
        Start-Process $Matches[1]
    }
}

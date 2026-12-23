$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir   = Split-Path -Parent $ScriptDir
$AssetsDir = Join-Path $RootDir "assets\windows"
$DistDir   = Join-Path $RootDir "dist"
$SrcDir    = Join-Path $ScriptDir "src"
$IssFile   = Join-Path $ScriptDir "installer\YangiLotin.iss"

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $Csc)) {
    throw "csc.exe not found at $Csc"
}

$AppExe   = Join-Path $DistDir "YangiLotin.exe"
$SetupExe = Join-Path $DistDir "YangiLotin-Setup.exe"

Write-Host "==> Compiling YangiLotin.exe..."
& $Csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /utf8output `
    /out:"$AppExe" `
    /win32icon:"$(Join-Path $AssetsDir 'app.ico')" `
    /win32manifest:"$(Join-Path $SrcDir 'app.manifest')" `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /resource:"$(Join-Path $AssetsDir 'app.ico'),YangiLotin.app.ico" `
    /resource:"$(Join-Path $AssetsDir 'tray_on.ico'),YangiLotin.tray_on.ico" `
    /resource:"$(Join-Path $AssetsDir 'tray_off.ico'),YangiLotin.tray_off.ico" `
    /resource:"$(Join-Path $AssetsDir 'logo_128.png'),YangiLotin.logo_128.png" `
    "$(Join-Path $SrcDir 'ConverterEngine.cs')" `
    "$(Join-Path $SrcDir 'AppSettings.cs')" `
    "$(Join-Path $SrcDir 'KeyboardHook.cs')" `
    "$(Join-Path $SrcDir 'OsdForm.cs')" `
    "$(Join-Path $SrcDir 'IosControls.cs')" `
    "$(Join-Path $SrcDir 'MainForm.cs')" `
    "$(Join-Path $SrcDir 'TrayApplicationContext.cs')" `
    "$(Join-Path $SrcDir 'Program.cs')" `
    "$(Join-Path $SrcDir 'AssemblyInfo.cs')"

if ($LASTEXITCODE -ne 0) { throw "YangiLotin.exe build failed" }

# Build official Inno Setup 6 installer when ISCC.exe is available (preinstalled on GitHub Actions)
$IsccCandidates = @(
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)
$Iscc = $IsccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $Iscc) {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) { $Iscc = $cmd.Source }
}

if ($Iscc) {
    Write-Host "==> Compiling YangiLotin-Setup.exe with Inno Setup 6 ($Iscc)..."
    & $Iscc "$IssFile"
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup build failed" }
} else {
    Write-Host "==> Note: Inno Setup 6 (ISCC.exe) not found locally; skipped YangiLotin-Setup.exe (built automatically in GitHub Actions)."
}

Write-Host "==> Build succeeded!"
Get-ChildItem $DistDir -Filter "YangiLotin*.exe" | Select-Object FullName, Length | Format-Table -AutoSize

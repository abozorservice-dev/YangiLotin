$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir   = Split-Path -Parent $ScriptDir
$AssetsDir = Join-Path $RootDir "assets\windows"
$DistDir   = Join-Path $RootDir "dist"
$SrcDir    = Join-Path $ScriptDir "src"
$InstDir   = Join-Path $ScriptDir "installer"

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
    "$(Join-Path $SrcDir 'UninstallForm.cs')" `
    "$(Join-Path $SrcDir 'TrayApplicationContext.cs')" `
    "$(Join-Path $SrcDir 'Program.cs')" `
    "$(Join-Path $SrcDir 'AssemblyInfo.cs')"

if ($LASTEXITCODE -ne 0) { throw "YangiLotin.exe build failed" }

Write-Host "==> Compiling YangiLotin-Setup.exe..."
& $Csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /utf8output `
    /out:"$SetupExe" `
    /win32icon:"$(Join-Path $AssetsDir 'app.ico')" `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /resource:"$(Join-Path $AssetsDir 'app.ico'),YangiLotinSetup.app.ico" `
    /resource:"$(Join-Path $AssetsDir 'logo_128.png'),YangiLotinSetup.logo_128.png" `
    /resource:"$AppExe,YangiLotinSetup.YangiLotin.exe" `
    "$(Join-Path $InstDir 'SetupProgram.cs')" `
    "$(Join-Path $InstDir 'AssemblyInfo.cs')"

if ($LASTEXITCODE -ne 0) { throw "YangiLotin-Setup.exe build failed" }

Write-Host "==> Build succeeded!"
Get-Item $AppExe, $SetupExe | Select-Object FullName, Length | Format-Table -AutoSize

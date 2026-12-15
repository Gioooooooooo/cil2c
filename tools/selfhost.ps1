# Self-hosting bootstrap: compile cil2c with itself and check the fixed point.
#
#   stage 0  cil2c on .NET            cil2c.dll + System.Reflection.Metadata.dll + corlib -> self.c
#   stage 1  MSVC                     self.c + runtime/*.c -> cil2c.exe (native, no .NET)
#   check    stage 1 compiles itself  -> self2.c, which must be byte-identical to self.c
#
# Needs the .NET 9 SDK and Visual Studio 2022 (C++ workload). Output goes to out/selfhost.
param([string]$Out = "out/selfhost")
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo
New-Item -ItemType Directory -Force $Out | Out-Null

Write-Host "== building cil2c and the corlib on .NET"
# Self-contained, so System.Reflection.Metadata.dll (part of the shared framework) is copied next to cil2c.dll.
dotnet publish compiler/Cil2C/Cil2C.csproj -c Release -r win-x64 --self-contained -o "$Out/cil2c-dotnet" -nologo -v q
if ($LASTEXITCODE) { throw "dotnet publish failed" }
dotnet build bcl/corlib/Cil2C.Corlib.csproj -c Release -o "$Out/corlib" -nologo -v q
if ($LASTEXITCODE) { throw "corlib build failed" }

$inputs = @("$Out/cil2c-dotnet/cil2c.dll", "$Out/cil2c-dotnet/System.Reflection.Metadata.dll", "$Out/corlib/Cil2C.Corlib.dll")

Write-Host "== stage 0: cil2c (.NET) compiles cil2c"
dotnet "$Out/cil2c-dotnet/cil2c.dll" -o "$Out/self.c" @inputs
if ($LASTEXITCODE) { throw "stage 0 failed" }

Write-Host "== stage 1: MSVC builds the native cil2c.exe"
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
$vcvars = Join-Path $vs "VC\Auxiliary\Build\vcvars64.bat"
$cl = "cl /nologo /O2 /w /Fo$Out\ /Fe:$Out\cil2c.exe $Out\self.c runtime\cil_runtime.c runtime\cil_gc.c runtime\cil_io.c runtime\platform\cil_platform.c /I runtime /link kernel32.lib"
cmd /c "`"$vcvars`" >nul 2>&1 && $cl" | Out-File "$Out/cl.log"
if ($LASTEXITCODE) { Get-Content "$Out/cl.log" -Tail 20; throw "MSVC build failed" }

Write-Host "== check: native cil2c.exe compiles cil2c"
& "$Out/cil2c.exe" -o "$Out/self2.c" @inputs
if ($LASTEXITCODE) { throw "native cil2c failed" }

$h0 = (Get-FileHash "$Out/self.c").Hash
$h1 = (Get-FileHash "$Out/self2.c").Hash
Write-Host "  self.c  (by .NET cil2c)   $h0"
Write-Host "  self2.c (by native cil2c) $h1"
if ($h0 -ne $h1) { throw "fixed point NOT reached: outputs differ" }
Write-Host "== fixed point reached: $Out/cil2c.exe reproduces itself byte for byte"

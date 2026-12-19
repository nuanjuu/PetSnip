$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = Join-Path $PSScriptRoot 'PetSnip.cs'
$ico = Join-Path $PSScriptRoot 'PetSnip.ico'
$out = Join-Path $PSScriptRoot 'PetSnip.exe'
$diagnostics = Join-Path $PSScriptRoot 'PetCheck.exe'
& $compiler /nologo /platform:x64 /optimize+ /target:exe /codepage:65001 "/out:$diagnostics" "/win32icon:$ico" $src
if ($LASTEXITCODE -ne 0) { throw "Test build failed." }
& $diagnostics --test
if ($LASTEXITCODE -ne 0) { throw "Tests failed." }
& $compiler /nologo /platform:x64 /optimize+ /target:winexe /codepage:65001 "/out:$out" "/win32icon:$ico" $src
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
Get-Item -LiteralPath $out

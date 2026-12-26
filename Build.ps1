$ErrorActionPreference = 'Stop'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$target = Join-Path $PSScriptRoot 'ClickLock.exe'
$staging = Join-Path $PSScriptRoot 'work\build'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Windows .NET Framework compiler was not found.' }
$running = Get-Process -Name ClickLock -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $target }
if ($running) { throw 'Close the Click Lock popup before rebuilding.' }
New-Item -ItemType Directory -Path $staging -Force | Out-Null
$candidate = Join-Path $staging 'ClickLock.exe'
& $compiler /nologo /target:winexe /optimize+ /warnaserror+ "/out:$candidate" "/win32icon:$PSScriptRoot\assets\click-lock.ico" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Xml.dll "$PSScriptRoot\ClickLock.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed; the installed executable has not been replaced.' }
& "$PSScriptRoot\Verify.ps1" -ExecutablePath $candidate
Copy-Item -LiteralPath $candidate -Destination $target -Force
Write-Output "Built and verified: $target"

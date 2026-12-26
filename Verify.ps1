param([string]$ExecutablePath = (Join-Path $PSScriptRoot 'ClickLock.exe'))
$ErrorActionPreference = 'Stop'
$fixture = Join-Path $PSScriptRoot 'work\verification'
New-Item -ItemType Directory -Path $fixture -Force | Out-Null
Copy-Item -LiteralPath $ExecutablePath -Destination (Join-Path $fixture 'ClickLock.exe') -Force
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /warnaserror+ "/out:$fixture\ClickLockTests.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "$PSScriptRoot\tests\ClickLockTests.cs"
if ($LASTEXITCODE -ne 0) { throw 'Verification compilation failed.' }
& "$fixture\ClickLockTests.exe"
if ($LASTEXITCODE -ne 0) { throw 'Verification failed; the candidate was not approved for replacement.' }

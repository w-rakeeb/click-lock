$ErrorActionPreference = 'Stop'
$canonical = Join-Path $PSScriptRoot 'ClickLock.exe'
if (Get-Process -Name ClickLock -ErrorAction SilentlyContinue) { throw 'Close Click Lock before running the live test.' }
$settingsPath = Join-Path $PSScriptRoot 'settings.xml'
$before = if (Test-Path -LiteralPath $settingsPath) { (Get-FileHash -LiteralPath $settingsPath -Algorithm SHA256).Hash } else { $null }
$fixture = Join-Path $PSScriptRoot 'work\live-verification'
New-Item -ItemType Directory -Path $fixture -Force | Out-Null
Copy-Item -LiteralPath $canonical -Destination (Join-Path $fixture 'ClickLock.exe') -Force
if ((Get-FileHash -LiteralPath $canonical).Hash -ne (Get-FileHash -LiteralPath "$fixture\ClickLock.exe").Hash) { throw 'Test binary does not match installed application.' }
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /warnaserror+ "/out:$fixture\ClickLockLiveTests.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "$PSScriptRoot\tests\ClickLockLiveTests.cs"
if ($LASTEXITCODE -ne 0) { throw 'Live test compilation failed.' }
$process = Start-Process -FilePath "$fixture\ClickLockLiveTests.exe" -WindowStyle Hidden -RedirectStandardOutput "$fixture\results.txt" -RedirectStandardError "$fixture\errors.txt" -PassThru
if (!$process.WaitForExit(20000)) { Stop-Process -Id $process.Id -Force; throw 'Live test timed out. Test process terminated to restore input.' }
Get-Content -LiteralPath "$fixture\results.txt"
if ($process.ExitCode -ne 0) { Get-Content -LiteralPath "$fixture\errors.txt"; throw "Live test failed (exit $($process.ExitCode)). Test hooks removed when the test process exited." }
$after = if (Test-Path -LiteralPath $settingsPath) { (Get-FileHash -LiteralPath $settingsPath -Algorithm SHA256).Hash } else { $null }
if ($before -ne $after) { throw 'User settings changed unexpectedly.' }
'PASS: installed executable matches tested binary; original settings preserved.'

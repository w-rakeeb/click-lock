# Reporting a security issue

[Report a vulnerability privately on GitHub](https://github.com/w-rakeeb/click-lock/security/advisories/new). Include the affected version, Windows version, impact and the smallest steps that reproduce the issue. Use sample data and remove personal information from screenshots.

For ordinary bugs or display problems, use the [issue tracker](https://github.com/w-rakeeb/click-lock/issues/new/choose).

## What Click Lock protects

Click Lock helps prevent accidental input while you clean a keyboard or mouse. Anyone with access to the pointer can restore input. Use the Windows lock screen for access control.

## Check the portable download

Download the ZIP and `SHA256SUMS.txt` from the [same release](https://github.com/w-rakeeb/click-lock/releases/latest). In the download folder, run

```powershell
Get-FileHash .\ClickLock-Windows.zip -Algorithm SHA256
```

Compare the result with the digest in the text file before extracting. The Windows executable is unsigned. Download it from the official GitHub release and check the hash before running it.

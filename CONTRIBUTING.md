# Contributing to Click Lock

Use the [issue tracker](https://github.com/w-rakeeb/click-lock/issues) for bugs and feature ideas. For a change to mouse or keyboard behavior, explain how users will regain input if the interaction fails.

## Build from source

Use 64-bit Windows with the .NET Framework 4.x C# compiler. Close Click Lock and run this from the repository root in PowerShell.

```powershell
.\Build.ps1
```

The script compiles a staged copy with warnings treated as errors. It briefly shows the popup and monitor shading while checking the candidate with global input hooks disabled. A passing build becomes `ClickLock.exe` in the project root.

| Command | Purpose |
| --- | --- |
| `.\ClickLock.exe --preview popup.png` | Render the popup to a PNG with input active. |
| `.\Verify.ps1` | Check the built app using a copy under `work\verification`. |
| `.\Verify-Live.ps1` | Run the separate Windows input test. |

**The live test temporarily takes control of input.** Save work first. It sends mouse and keyboard events to test windows, exercises both ways to unlock, and briefly shades the displays. It includes a 15-second watchdog and a 20-second parent timeout. Run it only on an interactive Windows desktop you control.

## Website and artwork

The [website](website/) is plain HTML, CSS and JavaScript. Serve that folder as a static root. No package installation, API keys or Blob storage are needed. Check both exits, slider endpoints, keyboard focus and the narrow layout before publishing.

Keep the popup at its native aspect ratio and use [the original icon](assets/click-lock.svg). For a release, refresh the preview and check the version and ZIP size in both the site and README. Keep the executable and checksum on the GitHub release.

## Submitting changes

- Keep the change focused. Describe the behavior before and after, and list the checks you ran.
- For rendering changes, include a cropped preview. Check rounded corners, slider endpoints and both unlock buttons.
- For monitor-specific bugs, include resolution, scale percentage and display arrangement.
- Keep binaries, personal settings and local test output out of the commit.

[Application source](ClickLock.cs) · [Test suite](tests) · [Private security reports](SECURITY.md)

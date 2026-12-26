![Click Lock for Windows — a portable input lock on a desktop monitor](docs/showcase/click-lock.png)

**[Download for Windows ↗](https://github.com/w-rakeeb/click-lock/releases/latest/download/ClickLock-Windows.zip)**　 · 　[Release notes](https://github.com/w-rakeeb/click-lock/releases/latest)　 · 　[View actual size](docs/showcase/popup.png)　 · 　[Build from source](#build-from-source)

Clean your keyboard while a video plays, wipe down your mouse, or let a cat walk across your desk. Click Lock blocks keystrokes, clicks, and scrolling while your apps keep running. The pointer stays free so you can always reach the controls.

## Start and stop

Extract the ZIP to a writable folder and open **ClickLock.exe**. Input pauses immediately. Click **Restore access** or **×** to close the popup and resume typing and clicking.

![A close-up of the Click Lock popup showing its draggable header, shading slider and Restore access button](docs/showcase/controls.png)

## Choose how much you see

At **0%**, keep a video or reference page in view. Slide to **50%** to dim the desktop, or to **100%** for a fully black background. The popup stays visible at every setting.

![The same desktop with the real Click Lock popup at 0%, 50% and 100% shading](docs/showcase/shading.png)

## One popup across displays

Drag the header to whichever screen is easiest to reach. One slider controls every connected display. Click Lock remembers the popup position and shading level for the next run.

![A laptop and external monitor dimmed together with the Click Lock controls on the larger screen](docs/showcase/displays.png)

*Device mockups use the app’s own preview renders, enlarged for readability.*

## Before you run it

- **Requirements** — Windows with .NET Framework 4.x. The portable executable runs directly from its folder.
- **Privacy** — Click Lock uses Windows input hooks. It saves only the popup coordinates and shading percentage in `settings.xml` beside the executable. The app has no network calls or keystroke log.
- **Recovery** — Windows keeps **Ctrl+Alt+Delete** available. If the popup becomes unreachable, end `ClickLock.exe` in Task Manager. To secure your session, restore access first and press **Win+L**.
- **Display scaling** — The panel has a fixed 304 × 200 pixel layout. Its apparent size can vary between displays with different scaling settings.

## Build from source

On 64-bit Windows with the .NET Framework C# compiler, open PowerShell in the repository folder and run

```powershell
.\Build.ps1
```

The build briefly displays the popup and shading during verification. It tests a staged executable with input blocking disabled, then copies the passing build to the repository root.

| Command | Purpose |
| --- | --- |
| `.\ClickLock.exe --preview popup.png` | Save a screenshot while keeping input active. |
| `.\Verify.ps1` | Recheck rendering, mouse routing, settings and cleanup in an isolated folder. |
| `.\Verify-Live.ps1` | **Optional live test.** Temporarily blocks input, moves the pointer, sends test clicks and keystrokes, and checks both ways to unlock. Save work first. |

[Application source](ClickLock.cs)　 · 　[Tests](tests)　 · 　[Report an issue](https://github.com/w-rakeeb/click-lock/issues/new)

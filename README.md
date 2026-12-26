<p align="center">
  <img src="assets/click-lock.svg" width="76" height="76" alt="">
</p>

<h1 align="center">Click Lock</h1>

<p align="center"><strong>Clean your keyboard and mouse while your Windows apps keep running.</strong></p>

<p align="center">
  <a href="https://github.com/w-rakeeb/click-lock/releases/latest"><img src="https://img.shields.io/github/v/release/w-rakeeb/click-lock" alt="Latest release"></a>
  <a href="https://github.com/w-rakeeb/click-lock/releases"><img src="https://img.shields.io/github/downloads/w-rakeeb/click-lock/total" alt="Release downloads"></a>
  <img src="https://img.shields.io/badge/platform-Windows-blue" alt="Platform Windows">
  <img src="https://img.shields.io/badge/setup-portable-brightgreen" alt="Portable">
  <a href="https://github.com/w-rakeeb/click-lock/releases/latest/download/ClickLock-Windows.zip"><img src="https://img.shields.io/badge/ZIP-22.4%20KiB-blue" alt="ZIP size 22.4 KiB"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/w-rakeeb/click-lock/releases/latest/download/ClickLock-Windows.zip">Download for Windows</a></strong> &nbsp; · &nbsp;
  <a href="https://click-lock.vercel.app/#demo">Try the shading demo</a> &nbsp; · &nbsp;
  <a href="https://github.com/w-rakeeb/click-lock/releases/latest">Release notes</a>
</p>
<p align="center">
  <a href="docs/README.md">User guide</a> ·
  <a href="CONTRIBUTING.md#build-from-source">Build from source</a> ·
  <a href="PRIVACY.md">Privacy</a> ·
  <a href="https://github.com/w-rakeeb/click-lock/issues/new/choose">Report a bug</a>
</p>

![Click Lock on a Windows laptop. The dark popup keeps Restore access within reach while input is paused.](docs/showcase/cover.webp)

## Start and stop

1. **[Verify the ZIP](SECURITY.md#check-the-portable-download)** and extract it to a writable folder. Requires Windows with .NET Framework 4.x.
2. **Run `ClickLock.exe`.** Input pauses immediately. The pointer stays free so you can reach the controls.
3. **Click Restore access** or **×** to close the popup and resume normal input.

Can't reach the popup? Press **Ctrl+Alt+Delete**, open **Task Manager** and end **ClickLock.exe**. [Troubleshooting](docs/README.md#troubleshooting)

### What stays usable?

| Input | While Click Lock is open |
| --- | --- |
| Mouse movement | Move the pointer between displays. |
| Primary click | Drag the top bar, adjust shading, or exit. Other clicks are blocked. |
| Right, middle and side buttons | Blocked across the desktop, including over the popup. |
| Scrolling and typing | Both wheel directions, keystrokes and ordinary shortcuts are blocked. |
| Ctrl+Alt+Delete | Remains available for recovery. |

![Click Lock between a keyboard and mouse, with the shading slider at its default 45% and both ways to exit visible.](docs/showcase/detail.webp)

## Keep a video in view or go fully dark

Set **Shading** to **0%** to watch a video while you clean. Drag it to **100%** for a black background. The popup stays visible and input stays paused at every setting.

![Animated demonstration of the shading slider moving from a clear desktop to full black and back while the popup stays visible.](docs/showcase/dimming.webp)

## Move the popup between screens

Drag the top bar to the display you want to use. The panel follows Windows scaling on supported displays. One slider dims every monitor. If a display goes away, Click Lock brings the controls back into view.

![Portrait and landscape monitors at the same shading level, with Click Lock on the larger screen.](docs/showcase/desk.webp)

<p align="center"><sub>Device mockups show the app’s own popup enlarged for clarity. <a href="docs/showcase/popup.png">View the original 304 × 200 capture</a></sub></p>

## Privacy and limits

Click Lock saves the popup position and shading level in `settings.xml` beside the executable. It makes no network requests and keeps no log of what you type. [Read the privacy details](PRIVACY.md)

Touch gestures and special hardware buttons can behave differently from mouse clicks. Anyone with the mouse can restore access. To leave your PC unattended, close Click Lock and press **Win+L** to lock Windows.

---

<p align="center">
  <a href="https://click-lock.vercel.app/">Website</a> ·
  <a href="CHANGELOG.md">What changed</a> ·
  <a href="ClickLock.cs">Source code</a> ·
  <a href="CONTRIBUTING.md">Contributing</a> ·
  <a href="SECURITY.md">Security</a> ·
  <a href="https://github.com/w-rakeeb/click-lock/releases">All releases</a>
</p>

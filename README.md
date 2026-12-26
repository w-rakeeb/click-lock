<p align="center">
  <img src="docs/showcase/mark.svg" width="76" height="76" alt="">
</p>

<h1 align="center">Click Lock</h1>

<p align="center"><strong>Clean your keyboard and mouse while your Windows apps keep running.</strong></p>

<p align="center">
  <a href="https://github.com/w-rakeeb/click-lock/releases/latest"><img src="https://img.shields.io/github/v/release/w-rakeeb/click-lock?label=release&amp;color=ffad78" alt="Latest release"></a>
  <a href="https://github.com/w-rakeeb/click-lock/releases"><img src="https://img.shields.io/github/downloads/w-rakeeb/click-lock/total?color=9ce4c5" alt="Release downloads"></a>
  <img src="https://img.shields.io/badge/platform-Windows-97caff" alt="Platform Windows">
  <img src="https://img.shields.io/badge/setup-portable-c3a7ff" alt="Portable">
  <a href="https://github.com/w-rakeeb/click-lock/releases/latest/download/ClickLock-Windows.zip"><img src="https://img.shields.io/badge/ZIP-20.5%20KiB-ffb8c8" alt="ZIP size 20.5 KiB"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/w-rakeeb/click-lock/releases/latest/download/ClickLock-Windows.zip">Download for Windows</a></strong> &nbsp; · &nbsp;
  <a href="https://github.com/w-rakeeb/click-lock/releases/latest">Release notes</a> &nbsp; · &nbsp;
  <a href="SECURITY.md#check-the-portable-download">Verify download</a>
</p>
<p align="center">
  <a href="docs/README.md">User guide</a> ·
  <a href="CONTRIBUTING.md#build-from-source">Build from source</a> ·
  <a href="PRIVACY.md">Privacy</a> ·
  <a href="https://github.com/w-rakeeb/click-lock/issues/new/choose">Report a bug</a>
</p>

![Click Lock on a Windows laptop. The dark popup keeps Restore access within reach while input is paused.](docs/showcase/cover.webp)

## Start and stop

1. **Extract the ZIP** to a folder you can write to. Click Lock runs on Windows with .NET Framework 4.x.
2. **Open ClickLock.exe.** It immediately blocks keystrokes, scrolling and clicks outside the popup. You can still move the pointer.
3. **Click Restore access** or **×** to close the popup and resume normal input.

If the popup is out of reach, press **Ctrl+Alt+Delete**, open **Task Manager** and end **ClickLock.exe**. [More troubleshooting tips](docs/README.md#troubleshooting)

![Click Lock between a keyboard and mouse, with the shading slider at its default 45% and both ways to exit visible.](docs/showcase/detail.webp)

## Keep a video in view or go fully dark

Set **Shading** to **0%** to watch a video while you clean. Drag it to **100%** for a black background. The popup stays visible and input stays paused at every setting.

![Animated demonstration of the shading slider moving from a clear desktop to full black and back while the popup stays visible.](docs/showcase/dimming.webp)

## Move the popup between screens

Drag the top bar to the display you want to use. One slider dims all connected screens together. Click Lock remembers the popup position and shading level the next time you open it.

![Portrait and landscape monitors at the same shading level, with Click Lock on the larger screen.](docs/showcase/desk.webp)

<p align="center"><sub>Device mockups show the app’s own popup enlarged for clarity. <a href="docs/showcase/popup.png">View the original 304 × 200 capture</a></sub></p>

## What stays on your PC

Click Lock saves the popup position and shading level in `settings.xml` beside the executable. It makes no network requests and keeps no log of what you type. [Read the privacy details](PRIVACY.md)

Anyone who can reach the mouse can restore access. To leave your PC unattended, close Click Lock and press **Win+L** to lock Windows.

---

<p align="center">
  <a href="ClickLock.cs">Source code</a> ·
  <a href="CONTRIBUTING.md">Contributing</a> ·
  <a href="SECURITY.md">Security</a> ·
  <a href="https://github.com/w-rakeeb/click-lock/releases">All releases</a>
</p>

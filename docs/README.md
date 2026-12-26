# Using Click Lock

[Download the Windows ZIP](https://github.com/w-rakeeb/click-lock/releases/latest/download/ClickLock-Windows.zip) · [Release notes](https://github.com/w-rakeeb/click-lock/releases/latest) · [Troubleshooting](#troubleshooting)

## First launch

1. Choose **Extract All** on the downloaded ZIP. Pick a folder where your Windows account can save files.
2. Open **ClickLock.exe** when you're ready to pause input. The lock starts as soon as the popup appears.
3. Click **Restore access** or the **×** in the top right to resume. Either action closes Click Lock.

![The 304 by 200 pixel Click Lock popup with the default 45% shading](showcase/popup.png)

While Click Lock is open, keystrokes, clicks outside the popup and scrolling are blocked. Pointer movement continues. Keyboard shortcuts such as Esc and Alt+Tab are also blocked. Windows keeps Ctrl+Alt+Delete available.

## Adjust the display

| Control | What it does |
| --- | --- |
| Top bar | Drag it to move the popup, including between displays. |
| Shading at 0% | Keeps the desktop visible while input stays paused. |
| Shading at 45% | Dims every display. This is the first-launch setting. |
| Shading at 100% | Makes the background black across displays. The controls stay visible. |
| Restore access or × | Removes the shading, releases input and exits. |

At 100% scaling the panel is 304 × 200 pixels. Windows versions with per-monitor DPI support can resize it when it moves. If a monitor disconnects, the panel moves into the available work area. Shading follows the connected displays.

[Try the two-monitor preview](https://click-lock.vercel.app/#demo) in a browser. Only the pictured screens dim.

## Input coverage

Use the primary mouse button to drag the header, adjust shading or exit. Secondary, middle, side buttons and vertical and horizontal wheel events are blocked, including over the controls. Pointer movement remains available. Ordinary keys and shortcuts are paused.

Click Lock handles Windows desktop keyboard and mouse events. Custom device buttons, direct hardware input, touch gestures and the Windows secure desktop may behave differently. Test unusual peripherals with a blank document first.

## Troubleshooting

**How do I get back if I can't reach the popup?**

Press **Ctrl+Alt+Delete**, open **Task Manager** and end **ClickLock.exe**. If its saved position causes problems, close the app and rename `settings.xml` in the app folder. On the next launch, the popup starts on the display containing your pointer.

**Why didn't my position or shading stick?**

Extract the ZIP before launching. Click Lock saves preferences beside the executable on a normal exit. Force-closing it can discard recent changes. Move it to a folder you can write to. If the previous location is outside the current working areas, the popup returns to the display containing your pointer.

**Can I leave my PC unattended with Click Lock running?**

Anyone can click Restore access. For a password-protected session, exit Click Lock and press **Win+L**.

**How do I update or remove it?**

Close Click Lock. To update, replace the executable with the latest release and keep `settings.xml`. To uninstall, remove the extracted files, settings file and any shortcuts you created.

[Report a problem](https://github.com/w-rakeeb/click-lock/issues/new/choose) · [Privacy](../PRIVACY.md) · [Back to Click Lock](../README.md)

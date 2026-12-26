# Privacy

Click Lock runs locally. The Windows application makes no network requests and includes no analytics or automatic updater.

## Input handling

While the popup is open, Click Lock installs low-level mouse and keyboard hooks on the current Windows desktop. The mouse filter checks the pointer location so the popup can receive clicks. The keyboard filter suppresses key events without reading the key value. Closing the popup removes both hooks.

## Local files

The app keeps three values in `settings.xml` beside the executable. They are the popup's horizontal position, vertical position and shading percentage. A temporary file is used while saving. Close the app and delete the settings file to reset the preferences.

The optional `--preview` command writes an image of the app interface to the path you provide. It renders the popup directly, so the image contains no desktop content.

## Website

The [website](https://click-lock.vercel.app/) is a static page hosted by Vercel. Its demo changes the illustration in your browser. It cannot pause desktop input. The page loads its assets from the same origin. It includes no analytics, tracking pixels or Blob uploads. The hosting provider receives ordinary web requests. Downloads are served by GitHub.

## Reporting issues

Public GitHub issues are visible to everyone. Crop screenshots to the popup and leave out personal files, account names and private notifications. Use [private vulnerability reporting](SECURITY.md) for security concerns.

[Review the source](ClickLock.cs) · [Back to Click Lock](README.md)

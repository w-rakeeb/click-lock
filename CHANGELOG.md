# Changes

## [1.1.0](https://github.com/w-rakeeb/click-lock/releases/tag/v1.1.0)

### Input

- Primary clicks reach the popup only when the pointer is over an interactive area of the actual window. Drag release still works outside the popup.
- Right, middle and side buttons, plus wheel events, are blocked even over the controls. Visible shades also absorb stray clicks.
- Restore access and × release the input hooks before writing preferences.

### Displays and performance

- Scale the popup on supported Windows displays and bring it back into view after display changes. Keep the edges smooth and the original light lock on charcoal.
- Reuse the drawing surface, skip unchanged slider values and avoid creating shade windows at 0% until needed.
- Save changed preferences once on exit. Rendering a PNG preview no longer displays a window.

### Verification

The release passed 57 rendering and behavior checks and 25 live input checks on a dual-monitor Windows desktop. The scaling checks exercised 100%, 125%, 150% and 200% in the renderer. Both physical monitors were set to 100%. Physical mixed-DPI hot-plug and specialized touch or pen devices remain unverified.

## [1.0.0](https://github.com/w-rakeeb/click-lock/releases/tag/v1.0.0)

Initial portable Windows release with a movable dark popup, saved placement, keyboard and mouse filtering, and adjustable shading across monitors.

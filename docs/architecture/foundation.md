# Foundation architecture

| Project | Responsibility |
| --- | --- |
| PawPal.Core | Physical desktop rectangles, preset rules, and versioned preferences |
| PawPal.Engine | Elapsed-time movement and independent per-frame animation timing |
| PawPal.Windows | Monitor work-area discovery and native HWND placement and styles |
| PawPal.Infrastructure | Validated JSON settings, atomic replacement, and backup recovery |
| PawPal.App | WPF views and view model, tray, and desktop session coordination |

## Decision · WPF and a sprite-sized layered window

WPF renders a transparent frameless pet window. Its HWND tracks the current sprite canvas in physical desktop pixels. Layered-window transparency should allow clicks on fully transparent pixels through to the underlying desktop. The window uses `WS_EX_NOACTIVATE` to avoid unsolicited activation and `WS_EX_TOOLWINDOW` to omit the pet from task switching. Full click-through adds `WS_EX_TRANSPARENT` and can be reverted via the notification area. A larger tool window only exists while editing the habitat.

The app declares Per-Monitor V2 DPI awareness and queries monitor work areas. The editor converts its WPF coordinates at the physical pixel boundary. If the assigned display disconnects, the session falls back to another display without rewriting the saved monitor and habitat. Windows can renumber display device names after a topology change. Actual alpha hit-testing, z-order, DPI handling, and reconnection behavior require interactive Windows verification.

## Save format

Schema 1 stores a single `Preferences` object. Monitor labels and coordinates are local machine values. Sprite scale is an integer from one to three. The loader bounds file size and JSON depth, requires a known schema, and validates values before applying them. Writes use a flushed temporary file and an atomic replacement on the same filesystem. An invalid existing primary is never used to overwrite a readable backup. There is no import, migration, or user-facing backup manager in the Foundation.

## Rendering

Movement ticks use a monotonic clock and cap elapsed time after dispatcher stalls. The complete 48 × 48 logical sprite canvas is placed inside the habitat at the chosen pixel scale. The simulation changes activity independently of frame playback. Rendering is scheduled less often while idling or sleeping and pauses while hidden or editing. This behavior has no measured Windows resource baseline yet.

# Foundation testing

## Automated build and verification

From the repository root, restore the pinned dev dependencies with `dotnet restore --locked-mode`. Build with `dotnet build -c Release --no-restore` and run the cross-platform tests with `dotnet test tests/PawPal.Foundation.Tests -c Release --no-build --no-restore`. Package the Windows candidate with `python scripts/package_portable.py`. The script validates ZIP integrity, checks whether the executable targets x64, checks for the included runtime and licenses, and verifies the copied archive's SHA-256. These checks can run on Linux.

## Windows UI smoke test

Run this in a signed-in, unlocked Windows 11 x64 desktop with the pinned .NET SDK, a disposable Windows user profile, and the extracted candidate package. The harness requires an unused profile with no PawPal data directory. It only terminates processes it started and leaves the generated preferences in the disposable profile for inspection.

```powershell
dotnet run --project tests/PawPal.UITests -c Release -- "C:\QA\PawPal\PawPal.exe"
```

The test adopts a dog through UI Automation, applies a preset, opens and confirms the habitat editor, samples the pet window's physical dimensions and position, checks native layered, non-activating and click-through styles, and checks restart persistence. The process restart deliberately tests the saved state after termination. The manual gate covers normal tray exit, actual pointer pass-through, editor drawing and resizing, offline use on a machine without the SDK, and visual inspection.

## Native two-display verification

After extending the Windows desktop with two different scale settings, run the packaged Windows UI harness with `--mixed-dpi`.

```powershell
dotnet run --project tests/PawPal.UITests -c Release -- "C:\QA\PawPal\PawPal.exe" --mixed-dpi
```

The check uses disposable local save data. It verifies both pets and all three sprite sizes, opens and saves the habitat editor on each display, checks effective DPI and physical window bounds, and checks reduced motion, click-through, and the saved display after restart.

## Interactive Windows 11 gate

Record the build number, commit, ZIP checksum, Windows version, hardware, displays, DPI settings, outcome, and observations. Mark any omitted case explicitly and keep the release pending if it affects the gate.

1. Extract the archive onto a clean Windows 11 x64 system without a .NET runtime installation prerequisite. Launch with network disconnected. Adopt each species in turn. Verify correct art, keyboard focus, and default positioning.
2. Draw a habitat on both primary and secondary displays. Move the rectangle, resize it from every corner, reject a region too small, cancel editing, and test keyboard edits. Check on a display placed left of or above the primary, at mixed scaling, and with a taskbar or work-area change.
3. Watch both pets idle and blink, walk in both directions, nap, and wake. Test all three scales. Verify the full sprite remains inside the selected habitat. Switch reduced motion on and off.
4. Place the pet over a disposable test window. Verify it never takes focus during movement. Click through both empty desktop space and the fully transparent portion of the sprite window. Explicitly right-click the pet, enable full click-through, test the same pixel again, then restore interaction from the tray. Check z-order with always-on-top disabled and enabled.
5. Disconnect and reconnect a secondary display, restart the app, and restore the original settings. Check the tray after closing the dashboard and verify that **Exit PawPal** stops the process. Inspect artwork and text for clipping, legibility, and focus visibility at 100%, 125%, 150%, and any other available configurations.
6. Capture evidence per [the media guide](media/v0.1.0/README.md). Preserve any failure and record a reproducible case.

## Offline and performance observations

Compare the portable archive checksum first. Disconnect external networking for the launch and the use cases above. In a separate Windows session, observe network events attributed to the PawPal process and any children during idle, editor usage, tray interactions, and shutdown. Record observation tooling, time bounds, network state, actual events, and process IDs.

For the later performance gate record hardware, Windows build, monitor configuration, app version, active pet count, duration, and sample interval. Measure process CPU and working set while idle, actively moving, asleep, and hidden. Compare observations to the roadmap targets only after obtaining actual results.


## Windows and PawPal motion settings

Use a disposable Windows 11 profile. Test with Windows Animation effects enabled and disabled. At each Windows setting, verify that the dashboard preview and desktop pet animate while Reduce pet motion in PawPal is off. Enable Reduce pet motion and verify that the preview holds a still frame and the desktop pet stays in place. Restart and confirm that the PawPal preference persists. Restore the original Windows preference if the tester changed it.

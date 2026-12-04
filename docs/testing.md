# Foundation testing

## Automated build and verification

From the repository root, restore the pinned dev dependencies with `dotnet restore --locked-mode`. Build with `dotnet build -c Release --no-restore` and run the cross-platform tests with `dotnet test tests/PawPal.Foundation.Tests -c Release --no-build --no-restore`. Package the Windows candidate with `python scripts/package_portable.py`. The script validates ZIP integrity, checks whether the executable targets x64, checks for the included runtime and licenses, and verifies the copied archive's SHA-256. These checks can run on Linux.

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

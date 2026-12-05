# Development progress

Updated 2026-12-04.

- v0.1.0 Foundation was published with a confirmed portable package and [Windows 11 release media](media/v0.1.0/README.md).
- Distinct feature milestones through v0.9.0 are on the development branch history. See the [release list](https://github.com/alirezabandegi/PawPal/releases) for publicly available packages.
- Both the overlay and dashboard sprite scheduler use PawPal’s own motion preference. The desktop validation matrix includes both Windows Animation effects settings and both PawPal motion settings.
- The release candidate results below show the completed checks and the remaining Windows 11 coverage.

## Release candidate

- All milestones from v0.1.0 through v0.9.0 are published. The original beta ZIP, installer, and standalone browser demo matched their checksums when downloaded anonymously.
- v1.0.0-rc.1 fixes the save round-trip. All 38 tests passed on Linux and Windows Server 2025, and the locked dependency audit reported no vulnerable packages.
- On the Windows Server 2025 x64 desktop, the release candidate verified bounded movement with Windows Animation effects both off and on, persisted PawPal’s reduced-motion control, saved a care action, and restored preferences after restart. The installer upgraded the published beta and preserved companion data on upgrade and uninstall. The upgraded app launched with PawPal’s outbound traffic blocked.
- Chromium ran the beta demo from a local file with networking disabled. Both pets, all care actions, keyboard activation, motion control, and mobile fit passed with zero network requests.
- The [published release candidate](https://github.com/alirezabandegi/PawPal/releases/tag/v1.0.0-rc.1) ZIP, installer, and standalone browser demo matched their checksums when downloaded anonymously.
- The [Windows 11 Enterprise ARM64 client run](https://github.com/alirezabandegi/PawPal/actions/runs/47350989451) tested the published x64 ZIP under emulation with PawPal's outbound traffic blocked. Both the dashboard preview and desktop pet animated with Windows Animation effects either on or off. Both applied PawPal’s reduced-motion control independently. The run captured [the actual release candidate dashboard](media/v1.0.0-rc.1/dashboard.png).
- The Windows 11 client recorded 4.89% of one core and 178.5 MiB peak working set during a five-second reduced-motion sample with the dashboard visible. This is a short emulated-client measurement.
- The [hosted browser demo](https://alirezabandegi.github.io/PawPal/) now has its own interactive virtual desktop. The release candidate download still contains its original, checksum-verified browser preview.
- Stable v1.0.0 remains pending native Windows 11 x64 installer and desktop review, including mixed-DPI displays and pointer interactions, plus stable capture and package verification.

## Companion life scope

The v1.0.0-rc.2 source includes the twenty pre-stable additions. The WPF solution cross-builds with zero warnings and all 45 local automated tests pass. Offline Chromium checks covered profile switching and shared habitats, toy play, named layouts, scrapbook persistence, backup and restore, and the original demo workflows. The [published release candidate](https://github.com/alirezabandegi/PawPal/releases/tag/v1.0.0-rc.2) passed all 45 tests on the Windows Server 2025 x64 runner as well. The [desktop and installer run](https://github.com/alirezabandegi/PawPal/actions/runs/47362451828) verified two companion profiles, shared bounds, profile switching, upgrade, offline launch, and uninstall data preservation. The [updated downloadable demo](https://alirezabandegi.github.io/PawPal/PawPal-demo.html) passed the browser checks offline. Stable still requires native Windows 11 x64 multi-display and mixed-DPI verification and genuine release media.


The [Windows 11 Enterprise ARM64 run](https://github.com/alirezabandegi/PawPal/actions/runs/47363196395) passed the desktop checks on the published x64 ZIP under emulation, including preview and overlay motion at both Windows settings, profile switching and shared habitat bounds. The [RC.2 screenshot](media/v1.0.0-rc.2/dashboard.png) was captured in that run. A single five-second emulated sample following the shared-companion smoke reported 44.03% of one core and 195.9 MiB peak working set. Sustained native performance remains unverified.

## Interactive habitat demo and native RC.3 validation

The live demo adds furnishing placement, recoloring, autonomous pet interactions, and the Playroom. The published page and standalone HTML matched the tested offline build by SHA-256. [Live demo](https://alirezabandegi.github.io/PawPal/) · [Pages deployment](https://github.com/alirezabandegi/PawPal/actions/runs/47409539566)

The RC.3 portable ZIP matched its SHA-256 checksum and its dashboard launched in a native Windows 11 x64 desktop session with one display. The restricted session denied writes to PawPal's LocalAppData directory and changes to Windows Animation effects, preventing the save and motion matrix from completing. Opening Playroom in the same session exited with an unhandled registry-access exception while reading the Windows startup preference. That path needs to handle registry access denial before stable. Native mixed-DPI testing remains pending. At the time of that test, RC.2 was the latest published Windows release.

## RC.4 Windows fixes

The desktop source was reconstructed from the RC.3 portable assemblies and the RC.2 checkout. RC.4 opens Playroom when registry access is denied and disables the Windows startup controls in that case. The `--data-dir` option allows an explicit writable save folder for a restricted Windows session.

All 47 foundation tests passed on Windows. On native Windows 11 x64, the dashboard and Playroom opened, a pet and its room layout saved to an alternate folder and survived restart, and click-through and PawPal's reduced-motion preference operated at the current Windows animation setting. This session detected one display and denied changing Windows Animation effects. Mixed-DPI validation was completed for the stable candidate below.

The RC.4 prerelease workflow passed the Windows desktop smoke test, installer upgrade, offline launch, and uninstall data preservation before publishing. [Release validation](https://github.com/alirezabandegi/PawPal/actions/runs/47411876042)

## Stable candidate on two displays

The self-contained Windows x64 v1.0.0 candidate passed all 47 foundation tests and the pinned dependency audit. The rebuilt portable ZIP was verified against its SHA-256 checksum.

The native Windows 11 x64 desktop reported a 3840 × 1080 primary display and a 1920 × 1080 secondary display to its left. Both reported 96 DPI. Both pets passed the editor, sprite sizes, movement bounds, reduced motion, click-through, and destination restore checks across those displays. Release media will be captured in the disposable GitHub runner.

The mixed-scaling run reproduced a habitat editor overflow at 125% on the left display. The editor now converts the target work area from physical pixels to WPF units after Windows places the window on the target display. The native regression passed for both pets on the primary display at 100% (96 DPI) and the left display at 125% (120 DPI), including editor coverage and saving, all three pet sizes, click-through, reduced motion, and destination restore after restart.

The hosted stable-release workflow passed the Windows desktop smoke test, installer upgrade, offline launch, and uninstall data preservation. The public release includes the installer, portable ZIP, offline HTML demo, and a dashboard image captured in the disposable runner. [Release checks](https://github.com/alirezabandegi/PawPal/actions/runs/47484442919) · [Stable release and SHA-256 checksums](https://github.com/alirezabandegi/PawPal/releases/tag/v1.0.0)

## Usability preview

The Windows app and browser demo now organize controls under My Pet, Habitat, Playroom, and Settings. Both guide new users through choosing a pet, placing its habitat, and trying a care action. Existing local saves can load with the updated dashboard, and the guide preference is optional in saved data. Users can undo a habitat placement during the current session.

All 47 foundation tests passed. The hosted Windows x64 release workflow passed desktop smoke checks, the installer upgrade from v1.0.0, offline launch, and uninstall data preservation. The installer, portable ZIP, and standalone HTML are published with SHA-256 checksums. [Release validation](https://github.com/alirezabandegi/PawPal/actions/runs/47495706964) · [Windows preview](https://github.com/alirezabandegi/PawPal/releases/tag/v1.1.0-preview.1)

Offline browser checks passed for guided adoption, feeding feedback, habitat undo, click-through and tray recovery, furniture placement and autonomous use, games, backup and restore, and a narrow viewport. The deployed page and downloadable HTML match the verified bundle. The Windows preview still needs a hands-on check across two differently scaled displays before a stable release. [Live demo](https://alirezabandegi.github.io/PawPal/)

## Selectable companion art styles

Classic Pixel is the default in Windows and the browser demo. Five original styles provide full cat and dog animation sets and matching habitat art. The picker stores the user's choice locally. It leaves the companion, care history, layout, and dashboard theme in place. The same bundled PNG artwork supplies both versions. The artwork can be regenerated with `python scripts/draw-styles.py` using Pillow 13.0.0.

The Windows solution built cleanly and all 47 foundation tests passed locally. The offline browser walkthrough exercised every style, all three preview poses, living habitat furniture, persistent saves, cat and dog profiles, portrait and sticker exports, reduced motion, and a narrow viewport. The hosted Windows release check passed all six desktop style choices, persistence after restart, installer upgrade, and offline launch. The live demo and the standalone HTML match the verified browser build. [Windows preview](https://github.com/alirezabandegi/PawPal/releases/tag/v1.1.0-preview.2) · [Release validation](https://github.com/alirezabandegi/PawPal/actions/runs/47497582447) · [Live demo](https://alirezabandegi.github.io/PawPal/) A hands-on mixed-DPI review is still needed before promoting to stable.

# Development progress

Updated 2026-12-04.

- v0.1.0 Foundation was published with a confirmed portable package and [Windows 11 release media](media/v0.1.0/README.md).
- Distinct feature milestones through v0.9.0 are on the development branch history. See the [release list](https://github.com/alirezabandegi/PawPal/releases) for publicly available packages.
- Both the overlay and dashboard sprite scheduler use PawPal’s own motion preference. The desktop validation matrix includes both Windows Animation effects settings and both PawPal motion settings.
- The next gate is full validation of Public Beta, including Windows desktop interaction, offline launch, installer upgrade, performance, accessibility, packaging, notices, public demo hosting, and genuine release media.

## Release candidate

- All milestones from v0.1.0 through v0.9.0 are published. The original beta ZIP, installer, and standalone browser demo matched their checksums when downloaded anonymously.
- v1.0.0-rc.1 fixes the save round-trip. All 38 tests passed on Linux and Windows Server 2025, and the locked dependency audit reported no vulnerable packages.
- On the Windows Server 2025 x64 desktop, the release candidate verified bounded movement with Windows Animation effects both off and on, persisted PawPal’s reduced-motion control, saved a care action, and restored preferences after restart. The installer upgraded the published beta and preserved companion data on upgrade and uninstall. The upgraded app launched with PawPal’s outbound traffic blocked.
- Chromium ran the beta demo from a local file with networking disabled. Both pets, all care actions, keyboard activation, motion control, and mobile fit passed with zero network requests.
- Windows 11 client portable validation runs separately under x64 emulation. Native Windows 11 x64 desktop coverage, multi-display testing, stable release media, and GitHub Pages deployment remain pending.

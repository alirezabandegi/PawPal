# Development progress

Updated 2026-12-04. **Current milestone · v0.1.0 Foundation, development candidate.**

| Area | State |
| --- | --- |
| Source | Foundation development source on `main` under the verified owner `alirezabandegi`. |
| Build | .NET 10 SDK 10.0.404. The [updated Windows validation run](https://github.com/alirezabandegi/PawPal/actions/runs/47321633442), on Windows Server 2025, built commit `646c3e5` with zero warnings and errors. |
| Tests | 23 passed, zero failed, zero skipped on Windows Server 2025 and on Linux x64. Coverage includes negative coordinates, presets, movement bounds and reproducibility, animation timing, and save recovery. |
| Dependency audit | The Windows CI restore with `--locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all` succeeded. Runtime redistribution notices are bundled. |
| Package | Verified both hashes, 483 extracted files, executable version and the 23-test report for baseline `39072d0`. CI also verified the updated `646c3e5` package. Local verification of the updated package is pending. |
| Desktop validation | Baseline `39072d0` on Windows 11 Home 26H2 build 26300 with a primary 1920 × 1032 work area. Both previews rendered. The regular-session UI Automation harness adopted a dog, applied a corner preset, opened and saved the habitat editor, and verified a 96-pixel, layered, non-activating overlay stayed inside the habitat. A pointer click persisted full click-through and enabled native pass-through. The pet, habitat, and click-through survived restarting PawPal. |
| Accessibility | The baseline dashboard did not persist changes made through the checkbox UI Automation Toggle pattern. Commit `646c3e5` handles checked and unchecked events so pointer and accessibility actions use the same path. CI passed. An interactive regression check on the new package remains pending. |
| Local storage | The shipped assemblies passed initial save, reload, atomic replacement, previous-save backup, and corrupt-save recovery on Windows. The regular-session app also restored its saved companion and habitat after restart. |
| Offline and performance | Source design reviewed. Disconnected Windows execution, process network observation, and actual measurements remain pending. |
| Visual QA and release media | Inspected the dashboard and both original pixel-art previews. Windows reported client-area animations disabled, so the 28-second overlay observation captured a stationary pet. Movement and habitat GIFs need a clean desktop with animation effects enabled to record the actual behavior. |
| GitHub | The [public releases page](https://github.com/alirezabandegi/PawPal/releases) was checked and showed zero releases. |
| Later milestones | Await Foundation publication. |

## Implemented

- Original orange tabby and golden dog art, idle and blinking frames, walking cycles, sleeping frames, app icon, and an editable sprite generator.
- WPF dashboard, compact native layered pet window, companion adoption, tray controls, and a temporary habitat editor with drawing, repositioning, resize handles, keyboard control, and presets.
- Three physical pixel sizes, running preview, optional always-on-top, full click-through, reduced motion, and local validated JSON settings with atomic replacement and recovery.
- Read-only GitHub Actions validation workflow, package tool, permanent project rules, design documentation, and community templates.

## Windows CI candidate from commit `39072d0`

- [Windows validation run and artifact](https://github.com/alirezabandegi/PawPal/actions/runs/47309129377#artifacts). Sign in to GitHub to download `windows-x64-foundation-candidate`.
- Inside the Actions artifact, use `PawPal-v0.1.0-win-x64-portable.zip` and `PawPal-v0.1.0-checksums.sha256`. The inner portable ZIP SHA-256 is `9053e2b2570688b7f322dd401dcfa84482e320dfde09baca39eefcd0613a37a8`.
- The outer GitHub Actions artifact SHA-256 is `1a3fcc5f4c09b652e9bc508cd50711cb24a1193b009dc48f888820410f5c48a7`.

## Resume here

1. Download the [updated Windows CI candidate](https://github.com/alirezabandegi/PawPal/actions/runs/47321633442#artifacts) built from `646c3e5`. Verify the outer archive SHA-256 `ca010964646bfc144917bb7c57ea4f06aa0576ed181d510a8639105ad34fcdaf` and the inner portable ZIP SHA-256 `f9517f95a3d223aa185526296fd282dbe49b39f3b92d881ef64d317a392bd1d5`.
2. Recheck accessibility toggles with the new build and continue the [interactive Windows checklist](testing.md), including drawn habitat, actual pointer pass-through, visual QA and movement.
3. Record Windows results, capture the [genuine milestone media](media/v0.1.0/README.md), and update the change log and README. Follow the [release procedure](releasing.md) for v0.1.0. Confirm its public package and checksum before opening v0.2.0.

[Architecture and save format](architecture/foundation.md) · [Roadmap](../ROADMAP.md)

# Development progress

Updated 2026-12-04. **Current milestone · v0.1.0 Foundation, development candidate.**

| Area | State |
| --- | --- |
| Source | Foundation development source on `main` under the verified owner `alirezabandegi`. |
| Build | .NET 10 SDK 10.0.404. Linux cross-build and the [Windows validation run](https://github.com/alirezabandegi/PawPal/actions/runs/47309129377) succeeded with zero warnings and zero errors. The hosted runner used Windows Server 2025. |
| Tests | 23 passed, zero failed, zero skipped on Windows Server 2025 and on Linux x64. Coverage includes negative coordinates, presets, movement bounds and reproducibility, animation timing, and save recovery. |
| Dependency audit | The Windows CI restore with `--locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all` succeeded. Runtime redistribution notices are bundled. |
| Package | Windows CI validated 483 portable ZIP entries, the x64 executable and bundled runtime, and the archive checksum. |
| Desktop validation | Pending. The Windows UI Automation harness built successfully. The portable ZIP has yet to reach the Windows 11 desktop for interactive validation. |
| Offline and performance | Source design reviewed. Disconnected Windows execution, process network observation, and actual measurements remain pending. |
| Visual QA and release media | Authored art reviewed in a contact sheet. Application screenshots and GIFs await a Windows 11 run. |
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

1. Transfer the Windows CI candidate to a clean Windows 11 desktop and verify the portable ZIP checksum before extracting it. The managed Windows shell could not reach the download host, and the in-app browser did not return a local copy.
2. Run the [UI smoke test and interactive Windows checklist](testing.md). Prioritize startup, native transparency, click-through and focus behavior, and custom habitat movement at mixed DPI. Fix any failures and build a fresh candidate.
3. Record Windows results, capture the [genuine milestone media](media/v0.1.0/README.md), and update the change log and README. Follow the [release procedure](releasing.md) for v0.1.0. Confirm its public package and checksum before opening v0.2.0.

[Architecture and save format](architecture/foundation.md) · [Roadmap](../ROADMAP.md)

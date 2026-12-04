# Development progress

Updated 2026-12-04. **Current milestone · v0.1.0 Foundation, development candidate.**

| Area | State |
| --- | --- |
| Source | Foundation development source on `main` with the GitHub repository’s initial commit preserved. |
| Build | .NET 10 SDK 10.0.404. Linux x64 cross-build of the complete solution passed with zero warnings and errors. |
| Tests | 23 passed, zero failed, zero skipped on Linux x64. Includes negative desktop coordinates, all preset corners, movement bounds and reproducibility, animation timing, and save recovery. |
| Dependency audit | Restore with `--locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all` completed without warnings. Runtime redistribution notices are bundled. |
| Package | Self-contained unsigned Windows x64 development ZIP. Verified ZIP integrity across 483 entries, executable architecture, included runtimes, redistributed licensing, and the final ZIP checksum. |
| Desktop validation | Pending. The available environment is Linux. No interactive Windows 11 session is available. The UI Automation smoke harness cross-compiled and awaits execution against the portable candidate. |
| Offline and performance | Source design reviewed. Disconnected Windows execution, process network observation, and actual measurements remain pending. |
| Visual QA and release media | Authored art reviewed in a contact sheet. No application screenshots or GIFs have been captured because the WPF app has not run on Windows. The media directory contains capture instructions. |
| GitHub | Public repository provisioned under the verified owner. The Foundation release is pending interactive Windows validation and media. |
| Later milestones | Await Foundation publication. |

## Implemented

- Original orange tabby and golden dog art, idle and blinking frames, walking cycles, sleeping frames, app icon, and an editable sprite generator.
- WPF dashboard, compact native layered pet window, companion adoption, tray controls, and a temporary habitat editor with drawing, repositioning, resize handles, keyboard control, and presets.
- Three physical pixel sizes, running preview, optional always-on-top, full click-through, reduced motion, and local validated JSON settings with atomic replacement and recovery.
- Read-only GitHub Actions validation workflow, package tool, permanent project rules, design documentation, and community templates.

## Candidate artifact from commit `005cdc1`

- `artifacts/PawPal-v0.1.0-win-x64-portable.zip`
- `artifacts/PawPal-v0.1.0-checksums.sha256`
- SHA-256 `f27bb72bd0e0c4768087f7247a62edfb530c2b098893b72f62f66418efdfd05c`

## Resume here

1. Check the Windows validation workflow for the current `main` revision. Verify the candidate archive and checksum before desktop QA.
2. Run the [UI smoke test and interactive Windows checklist](testing.md). Prioritize startup, native transparency, click-through and focus behavior, and custom habitat movement at mixed DPI. Fix any failures and build a fresh candidate.
3. Record Windows results, capture the [genuine milestone media](media/v0.1.0/README.md), and update the change log and README. Follow the [release procedure](releasing.md) for v0.1.0. Confirm its public package and checksum before opening v0.2.0.

[Architecture and save format](architecture/foundation.md) · [Roadmap](../ROADMAP.md)

# PawPal project requirements

PawPal is a free Apache-2.0 Windows 11 desktop companion. Use WPF and .NET 10 LTS unless a documented architecture decision establishes a better fit.

- Installation and all application features must work offline. No runtime network access, automatic online updates, remote resources, accounts, telemetry, tracking, ads, payments, AI models, or AI services.
- Keep pet state and preferences local. Never capture typed content, clipboard contents, screens, or private documents. Capture release media separately on a clean Windows desktop with permission.
- Use original or demonstrably redistributable assets. Preserve authorship, notices, and third-party licenses. Verify ownership before publishing under Alireza Bandegi’s account.
- Preserve user saves and repository history. Validate imported files and keep imported content declarative. Do not execute code from content packs.
- Work in ROADMAP.md order. Keep each milestone distinct. Through v0.9.0, use buildable prereleases and report any deferred checks. After v0.9.0, complete the full Windows desktop, genuine media, licensing, verified package, and publication checks before stable.
- Pin development dependencies. Keep application functionality documented and test behavior at its normal entry points.
- Before resuming, inspect the branch, commits, latest release, roadmap, progress, and tests. Update docs/PROGRESS.md with checks, blockers, artifacts, and the next step.

# Third-party notices

PawPal's application code has no third-party NuGet package references. The self-contained Windows package redistributes Microsoft's .NET runtime and Windows Desktop runtime (WPF and Windows Forms). They ship with upstream license texts and third-party attributions in the archive's `licenses` directory.

| Component | Purpose | License / attribution |
| --- | --- | --- |
| Microsoft.NETCore.App Runtime 10.0.15 and Windows x64 app host | Runtime and executable host | MIT, with upstream third-party notices |
| Microsoft.WindowsDesktop.App Runtime 10.0.15 | WPF and Windows Forms | MIT, with bundled runtime notices |
| xUnit 2.9.3 and Visual Studio runner 3.1.5 | Development tests | Apache-2.0 for xUnit, runner terms in its package |
| Microsoft.NET.Test.Sdk 17.14.1 | Test discovery and execution | MIT, with upstream package notices |
| Pillow 13.0.0 | Regenerating original sprite PNG and icon source assets | HPND-style license, development only |

Development-only tools and test packages are excluded from the application archive. Exact test transitives and their integrity hashes are recorded in `tests/PawPal.Foundation.Tests/packages.lock.json`.

Artwork under `assets/pets` and `assets/branding` was produced for PawPal. The editable source lives in `scripts/draw-assets.py` and is distributed under Apache-2.0. PawPal uses the fonts already available on Windows and does not redistribute them.

The optional installer is built with [Inno Setup 6.4.3](https://github.com/jrsoftware/issrc/tree/is-6_4_3). It uses the Inno Setup license and includes the upstream setup and uninstaller runtimes.

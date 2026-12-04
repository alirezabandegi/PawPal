<div align="center">
  <img src="assets/branding/pawpal.png" alt="PawPal pixel paw logo" width="100">

  <h1>PawPal</h1>
  <p><strong>A little life on your desktop.</strong></p>
  <p>Adopt a pixel-art cat or dog, give them a little corner of your Windows desktop, and watch them settle in.</p>
  <p><a href="docs/installation.md">Portable usage</a> · <a href="docs/user-guide.md">User guide</a> · <a href="ROADMAP.md">Roadmap</a></p>
</div>

PawPal is a desktop companion designed for Windows 11. The Foundation introduces an orange tabby and a golden dog, a custom desktop habitat, and a quiet daily rhythm of wandering, blinking, and napping.

**Foundation v0.1.0 is in development.** The Windows x64 candidate has been built and structurally verified. Windows desktop testing, screenshots, GIFs, and public downloads are pending. [Development status](docs/PROGRESS.md)

## Give your companion a place to wander

After choosing a pet and naming them, use a corner preset or draw a custom space over your desktop. The pet walks along the bottom of its habitat. The selection border disappears when you save.

- **Make room for work.** Choose a smaller sprite, hide your pet, or turn on full click-through. Restore interaction from the PawPal icon in the Windows notification area.
- **Set the pace.** Reduced motion keeps the pet still. The app also follows the Windows animation preference.
- **Come back anytime.** PawPal remembers the pet, habitat, and preferences locally.

## Download and first launch

The Foundation uses a portable ZIP for Windows 11 x64. Extract the complete archive and launch `PawPal.exe`. The app ordinarily runs with standard user permissions. [Portable instructions and SHA-256 verification](docs/installation.md)

The [roadmap](ROADMAP.md) covers care, personality, offline dialogue, memories, furniture, additional pets, installer support, localization, and the future browser demo. Release-specific visual evidence will appear in [the milestone media directory](docs/media/v0.1.0/README.md).

## Privacy and performance

Pet settings are saved in `%LOCALAPPDATA%\PawPal`. The application code has no network client, account, AI, telemetry, or update service. Offline Windows execution and performance still need to be measured. [Privacy design](docs/privacy.md) · [Windows test procedure](docs/testing.md)

## Build and contribute

Use the .NET SDK pinned in [global.json](global.json). Run these commands from the repository root.

```text
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet test tests/PawPal.Foundation.Tests -c Release --no-build --no-restore
python scripts/package_portable.py
```

[Architecture](docs/architecture/foundation.md) · [Design system](docs/design-system.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Support](SUPPORT.md) · [Security](SECURITY.md)

PawPal and its original artwork are distributed under the [Apache License 2.0](LICENSE). See the [notices](THIRD_PARTY_NOTICES.md) for bundled components and attribution.

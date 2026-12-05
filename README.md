<div align="center">
  <img src="assets/branding/pawpal.png" alt="PawPal pixel paw logo" width="100">

  <h1>PawPal</h1>
  <p><strong>A little life on your desktop.</strong></p>
  <p>Adopt a pixel-art cat or dog, give them a little corner of your Windows desktop, and watch them settle in.</p>
  <p><a href="docs/installation.md">Installation</a> · <a href="docs/user-guide.md">User guide</a> · <a href="ROADMAP.md">Roadmap</a></p>
</div>

PawPal is a desktop companion designed for Windows 11. Adopt a cat or dog, define its desktop habitat, and build a bond by feeding, playing, chatting, and resting together.

**Stable Windows build** [PawPal v1.0.0](https://github.com/alirezabandegi/PawPal/releases/tag/v1.0.0) · [Windows validation](docs/PROGRESS.md)

**Windows usability preview** [PawPal v1.1.0-preview.1](https://github.com/alirezabandegi/PawPal/releases/tag/v1.1.0-preview.1)

![PawPal 1.0.0 dashboard with a golden dog and saved habitat](https://github.com/alirezabandegi/PawPal/releases/download/v1.0.0/PawPal-v1.0.0-dashboard.png)

## See PawPal on the desktop

The desktop captures and GIFs below show v0.1.0 Foundation.

![An orange tabby on a clean Windows desktop test surface](docs/media/v0.1.0/desktop-cat.png) ![A golden dog on a clean Windows desktop test surface](docs/media/v0.1.0/desktop-dog.png)

<details>
<summary>Watch the pet move and see how a habitat is drawn</summary>

![A golden dog walks and changes direction inside its saved desktop habitat](docs/media/v0.1.0/movement.gif)

![The habitat editor draws a rectangle, resizes it, and moves it across the desktop](docs/media/v0.1.0/habitat.gif)

</details>

[About these Windows captures](docs/media/v0.1.0/README.md)

## Choose your pet’s look

Classic Pixel is the default. In **My Pet**, preview walking, eating, or sleeping in Cozy Storybook, Desk Doodle, Paper Cutout, Retro LCD, or Soft 3D. The chosen style applies to both pets and their habitat furniture. You can switch at any time and keep your care progress and layout. The dashboard theme can be set independently in **Settings**.

## Give your companion a place to wander

After choosing a pet and naming them, use a corner preset or draw a custom space over your desktop. The pet walks along the bottom of its habitat. The selection border disappears when you save.

- **Make room for work.** Choose a smaller sprite, hide your pet, or turn on full click-through. Restore interaction from the PawPal icon in the Windows notification area.
- **Set the pace.** Reduce pet motion in PawPal keeps the preview and desktop pet still. Normal animation works with Windows Animation effects either on or off.
- **Come back anytime.** PawPal remembers the pet, habitat, and preferences locally.

## Download PawPal for Windows 11

Run the per-user setup EXE or extract the complete portable ZIP and open `PawPal.exe`. Both packages include the runtime for offline use. The stable release includes Playroom, interactive furnishings, an alternate save folder, and the habitat editor fix for displays using different scaling settings. [Installation and SHA-256 verification](docs/installation.md)

## Try the interactive habitat in your browser

Adopt a cat or dog, then open **Habitat → Add or remove furniture** to place, move, recolor, and remove up to eight pieces of furniture. Your pet can nap on a bed, hide in a box, investigate toys, and seek out its food or water bowl.

Use **My Pet** for care and the bond journal, **Habitat** for placement and furniture, **Playroom** for activities, and **Settings** for preferences and backups. The question-mark button shows getting-started tips.

In **Playroom**, try the mini-games, customize toys, and export a PNG portrait or GIF sticker. The demo simulates Windows integrations inside the page. Companion data and layouts stay in your browser.

[Open the live demo](https://alirezabandegi.github.io/PawPal/) · [Download the standalone HTML for offline play](https://alirezabandegi.github.io/PawPal/PawPal-demo.html)

## Milestones

| Version | Milestone |
| --- | --- |
| v0.1.0 | Foundation |
| v0.2.0 | Living Companions |
| v0.3.0 | Little Worlds |
| v0.4.0 | Heart & Soul |
| v0.5.0 | Everyday Companion |
| v0.6.0 | Creative Playground |
| v0.7.0 | Visual Excellence |
| v0.8.0 | Performance & Stability |
| v0.9.0 | Public Beta |
| v1.0.0-rc.1 | Release Candidate |
| v1.0.0-rc.2 | Companion Life |
| v1.0.0-rc.4 | Playroom and interactive habitats |
| v1.0.0 | Stable public release |
| v1.1.0-preview.1 | Guided setup, four-tab dashboard, clearer feedback, and habitat undo |
| v1.1.0-preview.2 | Six selectable companion and habitat art styles |

See the [roadmap](ROADMAP.md) for what each milestone covers.

## Privacy and performance

Pet settings are saved in `%LOCALAPPDATA%\PawPal`. The application code has no network client, account, AI, telemetry, or update service. See the validation notes for the desktop configurations and checks covered by Foundation. [Privacy design](docs/privacy.md) · [Windows test procedure](docs/testing.md)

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

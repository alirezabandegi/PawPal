# Cozy Modernism

PawPal uses dark violet-gray surfaces, soft lavender interactions, and warm illustrated companions. The dashboard pairs a prominent live preview and adoption form with a quieter habitat and preferences column. The desktop itself stays visually open.

| Role | Token |
| --- | --- |
| Background and panel | `#14151B`, `#1B1C24` |
| Control and raised surface | `#252631`, `#323341` |
| Control border | `#454558` |
| Accent and its text | `#C3AAEE`, `#211929` |
| Primary and secondary text | `#F4F2F8`, `#B8B6C7` |
| Status and illustration accents | `#A8D9BE`, `#F1ABBE` |

The WPF resource dictionary applies Segoe UI Variable, with Segoe UI available as a fallback. Controls use visible keyboard focus outlines. Layout spacing favors multiples of eight with four-pixel adjustments. Keep labels short and place feedback near the relevant controls.

Pet art has a 48 × 48 RGBA canvas and a shared floor line. The cat has an upright striped tail, triangular ears, and contrasting tabby markings. The dog has a lower tail, a floppy near ear, and a cream muzzle. The desktop uses whole multiples of the source frame, nearest-neighbor sampling, and the full sprite canvas for habitat bounds. Pixel arrays and palettes live in the editable asset generator.

Light and system themes, broader high-contrast checks, accent customization, and the full animation library are later milestone work. Windows desktop visual QA is required for each release.

# SPDX-License-Identifier: Apache-2.0
"""Build a self-contained, offline PawPal browser demo."""
import argparse
import base64
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
DEMO = ROOT / "demo"


def csp_hash(text):
    digest = hashlib.sha256(text.encode("utf-8")).digest()
    return "'sha256-" + base64.b64encode(digest).decode("ascii") + "'"


def bundle(output):
    sprites = {}
    for path in sorted((ROOT / "assets/pets").glob("*/*.png")):
        sprites["../" + path.relative_to(ROOT).as_posix()] = (
            "data:image/png;base64," + base64.b64encode(path.read_bytes()).decode("ascii")
        )

    for path in sorted((ROOT / "assets/styles").glob("*.zip")):
        with ZipFile(path) as archive:
            for name in archive.namelist():
                key = f"../assets/styles/{path.stem}/{name}"
                sprites[key] = "data:image/png;base64," + base64.b64encode(archive.read(name)).decode("ascii")

    css = (DEMO / "preview.css").read_text(encoding="utf-8")
    script = (DEMO / "preview.js").read_text(encoding="utf-8")
    marker = "const embeddedSprites = null;"
    if marker not in script:
        raise RuntimeError("The preview script is missing its sprite table")
    script = script.replace(marker, "const embeddedSprites = " + json.dumps(sprites) + ";", 1)
    page = (DEMO / "index.html").read_text(encoding="utf-8")
    page = page.replace("script-src 'self'; style-src 'self'; img-src 'self'",
                        f"script-src {csp_hash(script)}; style-src {csp_hash(css)}; img-src data:")
    page = page.replace('<link rel="stylesheet" href="preview.css">', "<style>" + css + "</style>")
    page = page.replace('<script src="preview.js" defer></script>', "")
    page = page.replace("</body>", "<script>" + script + "</script>\n</body>")
    page = page.replace('src="../assets/pets/cat/idle-0.png"', 'src="' + sprites["../assets/pets/cat/idle-0.png"] + '"', 1)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(page, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT / "artifacts/PawPal-demo.html")
    bundle(parser.parse_args().out)

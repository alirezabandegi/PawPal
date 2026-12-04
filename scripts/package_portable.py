# SPDX-License-Identifier: Apache-2.0
"""Build a self-contained win-x64 ZIP and verify its structure and SHA-256 digest."""

import argparse
import hashlib
import json
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
RID = "win-x64"
VERSION = ET.parse(ROOT / "Directory.Build.props").findtext("./PropertyGroup/Version")
RUNTIME_PACKS = ("coreclr.dll", "hostfxr.dll", "hostpolicy.dll", "PresentationFramework.dll",
                 "PresentationCore.dll", "WindowsBase.dll", "System.Windows.Forms.dll")


def copy_notices(stage, nuget):
    config = json.loads((stage / "PawPal.runtimeconfig.json").read_text(encoding="utf-8"))
    frameworks = {entry["name"]: entry["version"] for entry in config["runtimeOptions"]["includedFrameworks"]}
    for framework in ("Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App"):
        pack = nuget / f"{framework.lower()}.runtime.{RID}" / frameworks[framework]
        destination = stage / "licenses" / framework
        destination.mkdir(parents=True)
        for file in pack.iterdir():
            if file.is_file() and file.name.lower().startswith(("license", "third-party-notices")):
                shutil.copyfile(file, destination / file.name)
        if not any(path.name.lower().startswith("license") for path in destination.iterdir()):
            raise RuntimeError(f"Missing upstream license for {framework}")
    if not (stage / "licenses/Microsoft.NETCore.App/THIRD-PARTY-NOTICES.TXT").is_file():
        raise RuntimeError("Missing .NET runtime third-party notices")
    for filename in ("LICENSE", "NOTICE", "THIRD_PARTY_NOTICES.md"):
        shutil.copyfile(ROOT / filename, stage / filename)


def verify(archive):
    with zipfile.ZipFile(archive) as package:
        members = package.namelist()
        if len(set(name.casefold() for name in members)) != len(members):
            raise RuntimeError("Duplicate archive entry")
        required = ("PawPal.exe", "PawPal.dll", "PawPal.runtimeconfig.json",
                    "LICENSE", "NOTICE", "THIRD_PARTY_NOTICES.md", *RUNTIME_PACKS)
        if set(required) - set(members):
            raise RuntimeError(f"Missing package members: {set(required) - set(members)}")
        bad_entry = package.testzip()
        if bad_entry:
            raise RuntimeError(f"Failed ZIP integrity check: {bad_entry}")
        binary = package.read("PawPal.exe")
        pe_offset, = struct.unpack_from("<I", binary, 0x3C)
        if (binary[:2] != b"MZ" or binary[pe_offset:pe_offset + 4] != b"PE\0\0"
                or struct.unpack_from("<H", binary, pe_offset + 4)[0] != 0x8664):
            raise RuntimeError("PawPal.exe is not a Windows x64 executable")
        config = json.loads(package.read("PawPal.runtimeconfig.json"))
        if "includedFrameworks" not in config["runtimeOptions"]:
            raise RuntimeError("Package requires an installed runtime")
        return len(members)


def package(output, dotnet, nuget, inno):
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="pawpal-package-") as directory:
        stage = Path(directory) / "publish"
        subprocess.run([dotnet, "publish", "src/PawPal.App", "-c", "Release", "-r", RID,
                        "--self-contained", "-o", str(stage), "-m:1", "-p:UseSharedCompilation=false",
                        "-p:DebugType=None", "-p:DebugSymbols=false", f"-p:RestorePackagesPath={nuget}"],
                       cwd=ROOT, check=True)
        copy_notices(stage, nuget)
        shutil.copyfile(ROOT / "docs/installation.md", stage / "INSTALL.md")
        name = f"PawPal-v{VERSION}-{RID}-portable.zip"
        archive = Path(directory) / name
        with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as package:
            for file in sorted(path for path in stage.rglob("*") if path.is_file()):
                package.write(file, file.relative_to(stage).as_posix())
        count = verify(archive)
        with archive.open("rb") as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        shutil.copyfile(archive, output / name)
        checksums = [f"{digest}  {name}"]
        if inno:
            subprocess.run([inno, "/Q", f"/O{directory}", f"/DPawPalSource={stage}",
                            f"/DPawPalVersion={VERSION}", "installer/PawPal.iss"], cwd=ROOT, check=True)
            installer = Path(directory) / f"PawPal-v{VERSION}-{RID}-setup.exe"
            with installer.open("rb") as stream:
                if stream.read(2) != b"MZ":
                    raise RuntimeError("Installer is missing its Windows executable header")
                stream.seek(0)
                installer_hash = hashlib.file_digest(stream, "sha256").hexdigest()
            shutil.copyfile(installer, output / installer.name)
            with (output / installer.name).open("rb") as stream:
                if hashlib.file_digest(stream, "sha256").hexdigest() != installer_hash:
                    raise RuntimeError("Copied installer differs from the verified package")
            checksums.append(f"{installer_hash}  {installer.name}")
        checksum = output / f"PawPal-v{VERSION}-checksums.sha256"
        checksum.write_text("\n".join(checksums) + "\n", encoding="ascii", newline="\n")
        with (output / name).open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != digest:
                raise RuntimeError("Copied archive differs from the verified package")
        print(f"Verified {count} ZIP entries and SHA-256 {digest}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT / "artifacts")
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--nuget-packages", type=Path, default=ROOT / "artifacts/.nuget")
    parser.add_argument("--inno", help="Path to ISCC.exe to also build a per-user installer")
    arguments = parser.parse_args()
    package(arguments.out.resolve(), arguments.dotnet, arguments.nuget_packages.resolve(), arguments.inno)

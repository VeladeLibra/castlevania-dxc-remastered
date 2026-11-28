# SPDX-License-Identifier: GPL-2.0-or-later
"""Build separate Windows setup and launcher ZIP from explicitly approved files only.

This is a packaging helper, not an installer or game preparation implementation.
"""
import argparse
import hashlib
import json
import pathlib
import shutil
import tempfile
import zipfile

SCHEMA = "https://recomplauncher.com/schema/recomplauncher.json"

def digest(path):
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024*1024), b""):
            h.update(chunk)
    return h.hexdigest()

def checked_files(stage, names):
    stage = stage.resolve(strict=True)
    files = {}
    folded = set()
    for name in names:
        rel = pathlib.PurePosixPath(name)
        if rel.is_absolute() or "\\" in name or ":" in name or ".." in rel.parts or str(rel) != name:
            raise ValueError("Invalid package entry: " + name)
        if name.casefold() in folded:
            raise ValueError("Duplicate Windows package entry: " + name)
        folded.add(name.casefold())
        p = (stage / rel).resolve(strict=True)
        if not p.is_relative_to(stage) or not p.is_file():
            raise ValueError("Not a file inside the approved stage: " + name)
        if p.suffix.lower() in {".iso", ".rom", ".bin", ".elf", ".pbp", ".cue", ".chd", ".cso", ".key", ".pgf"}:
            raise ValueError("Raw game media, executable images and keys are not allowed: " + name)
        files[name] = p
    return files

def validate_manifest(manifest, files, schema):
    import jsonschema
    jsonschema.validate(manifest, schema)
    if manifest.get("$schema") != SCHEMA:
        raise ValueError("Official RecompLauncher schema URL is required")
    inputs = manifest.get("inputs", [])
    if not manifest.get("game") and not any(i.get("role") in ("game", "disc") for i in inputs):
        raise ValueError("Easy Setup requires a game/disc input")
    start = manifest.get("start", {}).get("program", [])
    prep = manifest.get("prepare", {}).get("program", [])
    if not start or not prep or start != prep:
        raise ValueError("Use the same shipped program for play and preparation")
    if not manifest.get("prepare", {}).get("done"):
        raise ValueError("Preparation must report completion with a real output marker")
    for name in start:
        if name not in files or pathlib.PurePosixPath(name).suffix.lower() != ".exe":
            raise ValueError("Manifest program is absent from the release: " + name)

def build(stage, installer, includes, output, zip_name, schema_path):
    stage = pathlib.Path(stage)
    output = pathlib.Path(output)
    if pathlib.PurePosixPath(installer).name != installer or not installer.lower().endswith(".exe"):
        raise ValueError("The standalone installer must be a root-level .exe")
    if pathlib.PurePosixPath(zip_name).name != zip_name or not zip_name.lower().endswith("-windows-x64.zip"):
        raise ValueError("ZIP name must end with -Windows-x64.zip")
    names = ["recomplauncher.json", installer, *includes]
    files = checked_files(stage, names)
    manifest = json.loads(files["recomplauncher.json"].read_text(encoding="utf-8-sig"))
    schema = json.loads(pathlib.Path(schema_path).read_text(encoding="utf-8-sig"))
    validate_manifest(manifest, files, schema)
    if output.exists():
        raise FileExistsError("Use a new release output directory")
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output.parent) as tmp:
        dest = pathlib.Path(tmp) / "release"
        dest.mkdir()
        standalone = dest / installer
        shutil.copyfile(files[installer], standalone)
        archive = dest / zip_name
        with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, allowZip64=True) as z:
            for name, source in files.items():
                z.write(standalone if name == installer else source, name)
        with zipfile.ZipFile(archive) as z:
            if z.testzip() is not None or set(z.namelist()) != set(names):
                raise ValueError("ZIP integrity or entry check failed")
            with z.open(installer) as compressed:
                h = hashlib.sha256()
                for chunk in iter(lambda: compressed.read(1024*1024), b""):
                    h.update(chunk)
            if h.hexdigest() != digest(standalone):
                raise ValueError("The installers are not byte-identical")
        (dest / "SHA256SUMS.txt").write_text(
            f"{digest(standalone)}  {installer}\n{digest(archive)}  {zip_name}\n", encoding="ascii")
        dest.rename(output)
    return output

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", required=True)
    parser.add_argument("--installer", required=True)
    parser.add_argument("--include", action="append", default=[], help="Explicitly approved relative file; repeat")
    parser.add_argument("--output", required=True)
    parser.add_argument("--zip-name", required=True)
    parser.add_argument("--schema", required=True, help="Locally downloaded official SDK JSON schema")
    args = parser.parse_args()
    print(build(args.stage, args.installer, args.include, args.output, args.zip_name, args.schema))
if __name__ == "__main__":
    main()

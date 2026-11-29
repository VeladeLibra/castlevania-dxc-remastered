# SPDX-License-Identifier: GPL-2.0-or-later
"""Run with a locally downloaded official schema: python -B test_build_release.py schema.json"""
import json
import pathlib
import sys
import tempfile
import zipfile
from build_release import build

schema = pathlib.Path(sys.argv[1]).resolve()
with tempfile.TemporaryDirectory() as tmp:
    root = pathlib.Path(tmp)
    stage = root / "stage"
    stage.mkdir()
    (stage/"Installer.exe").write_bytes(b"MZ synthetic installer fixture")
    (stage/"game").mkdir()
    (stage/"game"/"App.exe").write_bytes(b"MZ synthetic runtime fixture")
    manifest = {"$schema":"https://recomplauncher.com/schema/recomplauncher.json",
        "format":1, "name":"Synthetic test",
        "inputs":[{"id":"game","label":"Original ISO","role":"game",
            "formats":[{"type":"file","extensions":["iso"]}]}],
        "start":{"program":["game/App.exe"],"args":["--play","{data}"]},
        "prepare":{"program":["game/App.exe"],"args":["--prepare","{input:game}","{data}"],
            "done":["{data}/prepared"]}}
    (stage/"recomplauncher.json").write_text(json.dumps(manifest))
    archive = "Demo-v1-Windows-x64.zip"
    result = build(stage, "Installer.exe", ["game/App.exe"], root/"output", archive, schema)
    with zipfile.ZipFile(result/archive) as z:
        assert z.read("Installer.exe") == (result/"Installer.exe").read_bytes()
        assert set(z.namelist()) == {"Installer.exe","game/App.exe","recomplauncher.json"}
    assert (result/"SHA256SUMS.txt").exists()
    (stage/"commercial.iso").write_bytes(b"fixture")
    try:
        build(stage, "Installer.exe", ["game/App.exe","commercial.iso"], root/"bad", archive, schema)
        raise AssertionError("Accepted ISO")
    except ValueError:
        pass
    manifest["prepare"]["program"] = ["Missing.exe"]
    (stage/"recomplauncher.json").write_text(json.dumps(manifest))
    try:
        build(stage, "Installer.exe", ["game/App.exe"], root/"bad", archive, schema)
        raise AssertionError("Accepted missing executable")
    except ValueError:
        pass
print("PASS: official schema, root manifest, identical installer, checksums, rejection of invalid program and ISO")

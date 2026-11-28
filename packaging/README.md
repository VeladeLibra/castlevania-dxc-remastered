# Windows release packaging

This source-only helper produces two matching artifacts from an independently
approved stage: a standalone installer EXE and a Windows-x64 ZIP containing
the same installer, the main program and the manifest at its root. It also
writes SHA256SUMS.txt. It does not build or prepare a game.

Dependency: Python 3.10+ with jsonschema. Obtain the official
recomplauncher.schema.json from the SDK:
https://github.com/elripalda/RecompLauncher/blob/main/docs/recomplauncher.schema.json

Example, once a real independent installer, a working player-media preparation
mode and corresponding manifest have been validated:

    python -B build_release.py --stage APPROVED-STAGE --installer Setup.exe --include App.exe --output NEW-RELEASE --zip-name App-v1-Windows-x64.zip --schema recomplauncher.schema.json

List every additionally approved redistributable file explicitly with
--include. Do not include original disks, extracted game data, proprietary or
recompiled game code, fonts, keys, screenshots, saves or private paths. A file
extension check is not a license/provenance audit.

The manifest must pass the official schema, provide an Easy Setup game input,
and name the same existing executable for prepare and start, with completion
markers. Build and test the actual executable paths and arguments separately;
the packaging check cannot prove that the game runs.

Synthetic packaging test:

    python -B test_build_release.py recomplauncher.schema.json

Do not publish the synthetic fixture or an unverified local installer.

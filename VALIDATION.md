# Validation report — V0.40 source preview

## Verified

- Exact pinned revision: 5aea9d3c8fdbb37697748113d0616850dd2cb5db.
- Git patch dry-run succeeds; applying it recreates the selected modified source contents.
- Synthetic blend equivalence: **16,777,216** input combinations, all matched between upstream and optimized source.
- Upstream audio mixer unit tests: passed.
- Local Windows test build with the runtime fixes compiled successfully.
- Older local approved build: approximately 57.49 presentations/s over 3,600 presentations without performance logging. User reported that the result was very good.
- Subsequent interactive log revealed a missing sceDisplayWaitVblankCB HLE handler. Registered both missing non-Start vblank wait variants using the existing scheduler implementation.
- New corrected build: 4,800 presentations reached the configured test limit without a recorded crash. First displayed frame 26.39 s; total 111.49 s; approximately 56.4 presentations/s after first frame. Zero XAudio2 hardware underruns; 1,453 padding blocks and 720 padding transitions. The audio is not automatically judged continuous from zero hardware underruns.

## Scope limits

The test did not prove that the interactive branch triggering the missing HLE entry was exercised again. Further interactive coverage is needed. The existing scheduler's latched-vblank approximation is reused for the new entries; exact hardware timing equivalence is not claimed. A separate title-specific display crop was used in the local benchmark, and is deliberately not included in this generic runtime patch. The game menu, unlock and program handoff have not been verified. The generic sceKernelLoadExec API has no registered handler in the local upstream-based implementation. No full-game release, installer or RecompLauncher integration is certified by this report.

No original game data, saves, logs containing private paths or executable images are included. The approved local V0.39 installation remains unchanged.

## Consolidated source bundle — 2026-11-27

- Clean extraction of the four patched files from the pinned Git revision:
  patch check and application passed again.
- Repeated 16,777,216-case synthetic blend test on the clean patched source:
  passed.
- DesktopShortcut.cs and DesktopShortcutTest.cs compiled on Windows with the
  .NET Framework C# compiler. Synthetic tests passed (target, working
  directory, empty arguments, repeated call, existing-link protection and
  missing-target rejection). The actual Windows desktop was not modified.
- No production game installer or actual unlock flow was tested by these checks.
## ISO setup framework

- C# transaction and Windows Forms components compiled as a library.
- Synthetic transaction tests: invalid ISO, missing preparation implementation,
  partial-preparation rollback, missing launcher, destination protection,
  committed main shortcut and shortcut conflict handling: PASS.
- Desktop shortcut regression tests: PASS.
- The test uses synthetic input and does not alter the real desktop.
- No complete ISO-to-game preparation implementation is included or certified.
## ISO preflight

- Generic ISO9660 reader implemented in Python; no dependencies beyond
  Python 3.
- Synthetic inspection, extraction equivalence, no overwrite, rejection of
  encrypted and invalid images: PASS.
- Read-only inspection of the local original ISO found an unencrypted MIPS
  ELF. No extraction was performed on this actual media during validation.
- Full product preparation and installation from ISO were not validated.
## Original-media verification (2026-11-28)

- Read-only streaming digest and size verification, with SHA-1 and SHA-256.
- Synthetic tests passed for correct metadata, incorrect size/digest, malformed
  metadata, unsupported algorithms, monotonic progress and unchanged input.
- Local original media matched the recorded 1,111,359,488-byte size and SHA-1
  ECDB3675C7238C0E94D256801AA7655B24F47CAC; process completed with exit code 0.
- Repeated synthetic ISO reader tests passed.
- This is not a complete product preparation, installer, or launch test.

## Release packaging helper (2026-11-28)

- Retrieved the official RecompLauncher developer guide and schema.
- Synthetic package passed schema validation, verified installer identity,
  root-level manifest, ZIP integrity, SHA-256 output and rejection of raw ISO
  entries and mismatched start/prepare programs. Test run used Python with
  jsonschema in a separate test environment, not the real game.
- No independent production installer or runnable game package is certified.

## Integrated setup media check (2026-11-28)

The Windows C# installer framework compiled with MediaVerification.cs.
MediaVerificationTest passed: incorrect digest rejected before preparation,
clean-folder commit and correct shortcut with synthetic files, original media
unchanged. No production game preparation was run or certified.

## External preparation process adapter (2026-11-28)
The adapter compiled on Windows. The synthetic integration test passed for
paths containing spaces, status delivery, child failure, missing launcher,
timeout rollback, media digest check, staged commit and a temporary desktop
shortcut. No real game preparation, normal unlock flow, full installer or
RecompLauncher launch path was validated. The approved local builds, original
media, existing saves and existing desktop were left unchanged.

## Setup interface and nested package layout

- Windows Forms setup with progress bar and disabled controls during work compiled successfully.
- Synthetic setup transaction regression tests passed.
- Synthetic ZIP with game/App.exe, a root recomplauncher.json and byte-identical installer passed schema and archive checks using the locally saved SDK schema.
- This is a source-only verification. No production remaster preparation, game installer or actual Easy Setup launch was validated.

# Release gates / critérios de publicação

## Source preview (this repository)

- [x] Patch against pinned upstream psp-recomp revision.
- [x] No extracted game files, binaries, saves or keys in this package.
- [x] Upstream attribution and GPL license included.
- [x] Patch applies and reproduces the selected modified source files.
- [ ] Broader regression coverage across different titles and machines.

## Full local port (not included in this source preview)

- [x] Preserve the user-approved V0.39 installation.
- [x] Windowed lightweight startup and aspect-ratio-preserving output verified in local benchmark.
- [x] User reported that the preceding performance build played very well.
- [ ] Confirm missing-vblank correction in extended interactive play.
- [ ] Verify opening time, frame pacing, audio and menus during normal use.
- [ ] Verify the existing game's native unlock flow, without automatic unlocks or independent bonus-game shortcuts.
- [ ] Resolve the runtime's missing generic program switching (sceKernelLoadExec) and validate it against an original unlocked local save.
- [ ] Verify licensed provenance of any optional visual content before sharing.
- [ ] Create a reproducible, source-based setup that uses the player's own original files.
- [ ] Add and schema-validate a real RecompLauncher manifest, with a functioning start and preparation step.
- [ ] Test a clean install and publish only the approved files.

## RecompLauncher

Official instructions: https://recomplauncher.com/sdk-files/recomplauncher-agent.md

Do not publish a placeholder manifest that points to a nonexistent launcher. No game package or manifest is marked ready until it has a tested launch path. The source-only performance patch can be reviewed separately.

The old local installer depends on pre-prepared files; it is not a reproducible public installer. Neither its contents nor any precompiled game executables are part of this source preview.

## Optional Windows installer component

- [x] Reusable shortcut source and synthetic test included.
- [x] Single primary-launcher target with no extra arguments.
- [x] Verified idempotence, protection of unrelated shortcuts, missing-target rejection.
- [ ] Tested in a clean, reproducible production installation of a game.
## ISO setup framework

- [x] Generic ISO + destination setup source, without local paths.
- [x] Staged installation, cleanup and main shortcut tests.
- [ ] Independent, verified preparation implementation for the actual product.
- [ ] End-to-end test on a fresh Windows installation with the original user's media.
- [ ] Actual public installer and RecompLauncher integration.
## Initial ISO preparation

- [x] Generic read-only ISO inspection and optional unencrypted ELF extraction.
- [x] Synthetic tests and read-only original media preflight.
- [ ] Completed product-specific workflow and clean-machine installation.
## Trusted input verification

- [x] Read-only input size and digest check with machine-readable progress.
- [x] Synthetic tests and local original-media verification.
- [ ] Connect verification to a complete, tested application preparation pipeline.

## Windows release packaging helper

- [x] Source helper for separate EXE and identical EXE inside Windows-x64 ZIP.
- [x] Synthetic schema, archive and checksum tests passed.
- [ ] Provide actual approved, independent installer and tested app preparation/launch program.
- [ ] Verify actual manifest, run clean install and publish real release.

## External preparation adapter
- [x] Synthetic process execution, progress, failure/timeout rollback and committed shortcut.
- [ ] Verified actual media-to-application preparer, real launcher and full end-to-end installation.

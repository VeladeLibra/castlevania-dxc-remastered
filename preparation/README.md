# ISO preflight and initial preparation

This generic Python 3 tool detects an already unencrypted PSP MIPS ELF in
the original ISO9660 image, without decryption, patching or modifying the ISO.
It supports the standard PSP_GAME/SYSDIR/BOOT.BIN or EBOOT.BIN paths when they
contain an ELF32 little-endian MIPS header. It is not a complete ELF validator
or a title authenticity verifier. Unsupported image layouts are rejected.

Inspect only (no output):

    python -B prepare_elf.py "original.iso"

Optional extraction to a new file for local use:

    python -B prepare_elf.py "original.iso" --out "local.elf"

The program never intentionally overwrites an existing file. Input is opened
read-only. Keep extracted material local; do not distribute it with this
tool. No game-specific patches, assets, recompiled code or unlocking are
included. The next stages for a generic runtime workflow must be implemented
and verified separately by an integrator.

Tests (synthetic data only):

    python -B test_prepare_elf.py

The synthetic fixture checks ISO structure, extraction accuracy, no overwrite,
and rejection of an encrypted container and a malformed image. Local read-only
inspection also confirmed an ELF in one original input image.

## Trusted media verification

Before preparation, compare the user's original file with independently trusted
size and digest metadata. This is a read-only operation; the expected values
must come from verified project documentation or a trusted dump database.

    python -B verify_media.py "original.iso" --size EXPECTED_BYTES --digest EXPECTED_SHA1 --algorithm sha1 --progress

SHA-256 is the default algorithm; choose SHA-1 only for existing trusted
records. A mismatch returns a nonzero exit code. With --progress, the utility
emits RecompLauncher-compatible progress lines. It does not claim ownership,
extract assets, or prepare a runnable game.

    python -B test_verify_media.py

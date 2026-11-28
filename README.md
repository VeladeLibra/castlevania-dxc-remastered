# PSP runtime performance — V0.40 preview

Experimental runtime improvements by VeladeLibra, based on the open-source [psp-recomp toolkit](https://github.com/Tzeentchnet/psp-recomp).

**Status:** source patch preview, not a standalone game, not an installer, and not a RecompLauncher-ready release.

## Changes

- Software sprite rasterization: clip against the visible bounds, preserve stencil bits, and optimize uncomplicated source-alpha blending.
- Compile the software rasterizer with O3, without fast-math.
- XAudio2 feeder: prioritize real samples, use a small silence reserve, and shorten recovery after brief interruptions.
- Register missing wait-vblank HLE entry points using the existing scheduler and callback handling.

## Apply the patch

Use the upstream source at commit `5aea9d3c8fdbb37697748113d0616850dd2cb5db`:

```sh
git clone https://github.com/Tzeentchnet/psp-recomp.git
cd psp-recomp
git checkout 5aea9d3c8fdbb37697748113d0616850dd2cb5db
git apply --check /path/to/patches/runtime-performance.patch
git apply /path/to/patches/runtime-performance.patch
```

Build and run the upstream unit tests according to its documentation. Each title still requires its own verified compatibility and a legally obtained original copy. Do not distribute extracted or generated game content.

## What is not included

No game executable, ISO, ROM, executable image, proprietary game source, recompiled game code, extracted texture, font, audio, shader cache, save, key, or account information. The patch does not implement title-specific menu integration or unlocks. It does not recreate or modify any copyrighted game artwork. It is not an independent way to access a bonus game.

## Validation

The patch was checked by applying it to exact files from the pinned commit and comparing the resulting files byte-for-byte (normalized line endings for text). Local application benchmarks are described in VALIDATION.md; results are not a guarantee for other titles or hardware.

## Credits and license

Runtime: Tzeentchnet/psp-recomp and its contributors, with upstream attribution retained in CREDITS.md. Additional runtime patch by VeladeLibra with AI-assisted development. GPL-2.0-or-later, as described in LICENSE and the upstream source. This project is unofficial and not affiliated with any game publisher.

## Optional Windows installer component

See [installer/README.md](installer/README.md). This bundle also includes a
reusable source-only Windows desktop shortcut helper and its synthetic tests.
The helper creates one shortcut to an already-installed main launcher with
no extra arguments. It does not provide a complete installer or change unlocks.
See [README-PT-BR.md](README-PT-BR.md) for the Portuguese overview.
## Reusable ISO setup framework

The installer directory also contains a two-input Windows Forms setup and a
transactional installation component. These need an independently verified
ISO preparation implementation supplied by an integrator. No game setup
executable is included. The synthetic tests cover failure cleanup, destination
protection and creation of the main launcher shortcut after commit.
See installer/README.md for build and test commands.
## Initial ISO preflight

See preparation/README.md for a generic ISO reader that recognizes and
optionally extracts an already unencrypted PSP ELF from user-owned media.
No complete remaster preparation or executable setup is provided.
## Original-media verification

The source preview now includes a read-only media digest verifier with
machine-readable progress and synthetic tests. See preparation/README.md.
This verification step does not make a game package or RecompLauncher
release ready by itself.

## Windows release packaging helper

See packaging/README.md for building a separate installer EXE and a ZIP
containing the same installer plus the manifest and main program. A synthetic
fixture passed the official schema and checksum checks. The actual game
package is not included or certified.

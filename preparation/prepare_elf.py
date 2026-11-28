# SPDX-License-Identifier: GPL-2.0-or-later
"""Inspect or extract an already unencrypted PSP ELF from an ISO9660 image.

No decryption, game modifications, or title-specific offsets are implemented.
Use only media you are entitled to use. No game content ships with this tool.
"""
import argparse
import os
import pathlib
import struct
import sys

BLOCK = 2048
MAX_DIRECTORY = 16 * 1024 * 1024

class Image:
    def __init__(self, file):
        self.file = file
        self.size = os.fstat(file.fileno()).st_size

    def read(self, offset, size):
        if offset < 0 or size < 0 or offset + size > self.size:
            raise ValueError("ISO extent outside file")
        self.file.seek(offset)
        data = self.file.read(size)
        if len(data) != size:
            raise ValueError("Unexpected end of ISO")
        return data

    @staticmethod
    def record(data):
        if len(data) < 34 or data[0] != len(data) or 33 + data[32] > len(data):
            raise ValueError("Invalid directory record")
        loc = int.from_bytes(data[2:6], "little")
        size = int.from_bytes(data[10:14], "little")
        if loc != int.from_bytes(data[6:10], "big") or size != int.from_bytes(data[14:18], "big"):
            raise ValueError("Inconsistent ISO extent")
        if data[1] or data[26] or data[27] or data[25] & 128:
            raise ValueError("Unsupported extended, interleaved, or multi-extent record")
        name = data[33:33 + data[32]].decode("ascii", "replace").split(";", 1)[0]
        return (loc, size, data[25], name)

    def root(self):
        for sector in range(16, 256):
            pvd = self.read(sector * BLOCK, BLOCK)
            if pvd[1:7] != b"CD001\x01":
                raise ValueError("Invalid ISO volume descriptor")
            if pvd[0] == 255:
                break
            if pvd[0] == 1:
                if pvd[128:132] != b"\x00\x08\x08\x00":
                    raise ValueError("Only 2048-byte logical blocks supported")
                root = self.record(pvd[156:156 + pvd[156]])
                if not root[2] & 2:
                    raise ValueError("Invalid root directory")
                return root
        raise ValueError("ISO primary volume descriptor not found")

    def entries(self, rec):
        loc, size, flags, _ = rec
        if not flags & 2 or size > MAX_DIRECTORY:
            raise ValueError("Invalid or oversized directory")
        data = self.read(loc * BLOCK, size)
        i = 0
        while i < len(data):
            n = data[i]
            if n == 0:
                i = ((i // BLOCK) + 1) * BLOCK
                continue
            if i + n > len(data) or i % BLOCK + n > BLOCK:
                raise ValueError("Directory record crosses boundary")
            yield self.record(data[i:i + n])
            i += n

    def child(self, rec, name, directory):
        matches = [e for e in self.entries(rec) if e[3].upper() == name.upper() and bool(e[2] & 2) == directory]
        if len(matches) > 1:
            raise ValueError("Ambiguous ISO record")
        return matches[0] if matches else None

    def elf(self):
        node = self.root()
        for name in ("PSP_GAME", "SYSDIR"):
            node = self.child(node, name, True)
            if node is None:
                raise ValueError("Missing ISO directory: " + name)
        for name in ("BOOT.BIN", "EBOOT.BIN"):
            rec = self.child(node, name, False)
            if rec is None or rec[1] < 52:
                continue
            loc, size, _, _ = rec
            if loc * BLOCK + size > self.size:
                raise ValueError("Invalid executable extent")
            head = self.read(loc * BLOCK, 52)
            if head[:7] == b"\x7fELF\x01\x01\x01" and struct.unpack_from("<H", head, 18)[0] == 8:
                return rec
        raise ValueError("No already-unencrypted 32-bit little-endian MIPS ELF found")

    def extract(self, rec, output):
        loc, size, _, _ = rec
        remaining = size
        offset = loc * BLOCK
        # Exclusive creation: cannot replace existing files or the input.
        with open(output, "xb") as out:
            try:
                while remaining:
                    count = min(remaining, 1024 * 1024)
                    out.write(self.read(offset, count))
                    offset += count
                    remaining -= count
                out.flush()
            except BaseException:
                out.close()
                pathlib.Path(output).unlink()
                raise

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("iso", type=pathlib.Path)
    parser.add_argument("--out", type=pathlib.Path, help="New ELF file path. Omit for read-only inspection.")
    args = parser.parse_args()
    try:
        with args.iso.open("rb") as file:
            image = Image(file)
            rec = image.elf()
            print("Found an unencrypted MIPS ELF:", rec[3], rec[1], "bytes")
            if args.out is not None:
                image.extract(rec, args.out)
                print("Extracted to the selected new file.")
        return 0
    except (OSError, ValueError) as error:
        print("Preparation failed:", error, file=sys.stderr)
        return 1

if __name__ == "__main__":
    sys.exit(main())

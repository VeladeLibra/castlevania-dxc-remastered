# SPDX-License-Identifier: GPL-2.0-or-later
"""Construct synthetic ISO metadata and fake ELF header; no real game data."""
import pathlib
import struct
import tempfile
from prepare_elf import Image

B = 2048

def both(n, count):
    return n.to_bytes(count, "little") + n.to_bytes(count, "big")

def record(loc, size, flags, name):
    r = bytearray(33 + len(name) + (len(name) % 2 == 0))
    r[0] = len(r)
    r[2:10] = both(loc, 4)
    r[10:18] = both(size, 4)
    r[25] = flags
    r[28:32] = both(1, 2)
    r[32] = len(name)
    r[33:33+len(name)] = name
    return r

def fixture(path, encrypted=False):
    data = bytearray(24 * B)
    def put(sector, content, off=0):
        start = sector * B + off
        data[start:start + len(content)] = content
    put(16,b"\x01CD001\x01")
    put(16,both(B,2),128)
    put(16,record(18,B,2,b"\x00"),156)
    put(17,b"\xffCD001\x01")
    put(18,record(19,B,2,b"PSP_GAME"))
    put(19,record(20,B,2,b"SYSDIR"))
    put(20,record(21,64,0,b"BOOT.BIN;1"))
    elf = bytearray(64)
    elf[:7] = b"\x7fELF\x01\x01\x01" if not encrypted else b"~PSP\x00\x00\x00"
    struct.pack_into("<H",elf,18,8)
    put(21,elf)
    path.write_bytes(data)
    return bytes(elf)

with tempfile.TemporaryDirectory() as tmp:
    root = pathlib.Path(tmp)
    iso = root/"synthetic.iso"
    expected = fixture(iso)
    output = root/"new.elf"
    with iso.open("rb") as file:
        img = Image(file)
        rec = img.elf()
        assert rec[3] == "BOOT.BIN"
        assert not output.exists()
        img.extract(rec, output)
        assert output.read_bytes() == expected
        try:
            img.extract(rec, output)
            raise AssertionError("overwrote file")
        except FileExistsError:
            pass
        assert output.read_bytes() == expected
    fixture(iso, encrypted=True)
    with iso.open("rb") as file:
        try:
            Image(file).elf()
            raise AssertionError("accepted encrypted container")
        except ValueError:
            pass
    iso.write_bytes(b"invalid")
    with iso.open("rb") as file:
        try:
            Image(file).elf()
            raise AssertionError("accepted invalid ISO")
        except ValueError:
            pass
print("PASS: synthetic ISO inspection, extraction equivalence, no overwrite, encrypted and invalid input rejection")

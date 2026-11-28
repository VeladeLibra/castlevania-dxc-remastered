# SPDX-License-Identifier: GPL-2.0-or-later
"""Read-only verification of a user-supplied ISO against a trusted digest."""
import argparse
import hashlib
import hmac
import pathlib
import re
import sys

CHUNK = 4 * 1024 * 1024

def verify(path, expected_size, digest, algorithm, progress=lambda *_: None):
    digest = digest.lower()
    if algorithm not in ("sha1", "sha256"):
        raise ValueError("Unsupported digest algorithm")
    h = hashlib.new(algorithm)
    if not re.fullmatch(r"[0-9a-f]{%d}" % (2 * h.digest_size), digest):
        raise ValueError("Expected digest has incorrect format")
    if expected_size <= 0:
        raise ValueError("Expected size must be positive")
    with pathlib.Path(path).open("rb") as media:
        import os
        size = os.fstat(media.fileno()).st_size
        if size != expected_size:
            raise ValueError("Input size differs from trusted metadata")
        done = 0
        last = -1
        progress(0.0, "Verifying original media")
        while True:
            data = media.read(CHUNK)
            if not data:
                break
            done += len(data)
            if done > size:
                raise ValueError("Input changed during verification")
            h.update(data)
            pct = int(done * 100 / size)
            if pct != last and pct < 100:
                progress(done / size, "Checking media digest")
                last = pct
        if done != size or os.fstat(media.fileno()).st_size != size:
            raise ValueError("Input changed during verification")
    if not hmac.compare_digest(h.hexdigest(), digest):
        raise ValueError("Input digest differs from trusted metadata")
    progress(1.0, "Original media verified")
    return h.hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("iso", type=pathlib.Path)
    parser.add_argument("--size", required=True, type=int)
    parser.add_argument("--digest", required=True)
    parser.add_argument("--algorithm", choices=("sha1", "sha256"), default="sha256")
    parser.add_argument("--progress", action="store_true")
    args = parser.parse_args()
    def report(fraction, message):
        if args.progress:
            print(f"progress {fraction:.6f} {message}", flush=True)
    try:
        verify(args.iso, args.size, args.digest, args.algorithm, report)
    except (OSError, ValueError) as error:
        print("Verification failed:", error, file=sys.stderr)
        return 1
    print("Media verified successfully.", flush=True)
    return 0

if __name__ == "__main__":
    raise SystemExit(main())

# SPDX-License-Identifier: GPL-2.0-or-later
import hashlib
import pathlib
import tempfile
from verify_media import verify

with tempfile.TemporaryDirectory() as tmp:
    p = pathlib.Path(tmp) / "synthetic.iso"
    data = bytes(range(256)) * 20000
    p.write_bytes(data)
    events = []
    for alg in ("sha1", "sha256"):
        digest = hashlib.new(alg, data).hexdigest()
        events.clear()
        assert verify(p, len(data), digest, alg, lambda f, m: events.append((f, m))) == digest
        assert events[0][0] == 0 and events[-1][0] == 1
        assert all(a[0] <= b[0] for a, b in zip(events, events[1:]))
        assert p.read_bytes() == data
    for size, digest, alg in [
        (len(data)+1, hashlib.sha256(data).hexdigest(), "sha256"),
        (len(data), "0"*64, "sha256"),
        (len(data), "abc", "sha256"),
        (len(data), "0"*32, "md5"),
    ]:
        events.clear()
        try:
            verify(p, size, digest, alg, lambda f, m: events.append((f,m)))
            raise AssertionError("Accepted invalid input or metadata")
        except ValueError:
            assert all(f < 1 for f, _ in events)
    assert p.read_bytes() == data
print("PASS: digest and size verification, monotonic progress, rejection of mismatches, read-only handling")

#!/usr/bin/env python3
"""Verify the immutable private EXR source closure and packaging adaptations."""
import hashlib
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
vendor = root / "src/Vendor/EXR"
manifest = json.loads((vendor / "manifest.json").read_text())
assert manifest["version"] == "1.3.0"
assert manifest["commit"] == "9ff12fa64b8646402d4d76e2dacb1f6049a9c268"
assert manifest["archive_sha256"] == "d0c9cc1e9d22bfa534c9d7f85626ab08d1b24217b7e2b8e5c67d0379f27c9494"
actual = {p.relative_to(vendor).as_posix() for p in vendor.rglob("*.cs")}
assert actual == set(manifest["files"]) == set(manifest["original"])
for name, digest in manifest["files"].items():
    assert hashlib.sha256((vendor / name).read_bytes()).hexdigest() == digest, name
assert (vendor / "LICENSE").read_bytes() == (root / "licence/TinyEXR.NET-LICENSE.txt").read_bytes()
print(f"EXR private source: {len(actual)} files, original and adapted fingerprints retained")

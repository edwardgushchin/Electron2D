"""Compare public IDs from fresh Windows processes with the Win32 source."""

import ctypes
from ctypes import wintypes
import hmac
import re
import subprocess
import sys


class HardwareProfile(ctypes.Structure):
    _fields_ = [
        ("dock_info", wintypes.DWORD),
        ("guid", wintypes.WCHAR * 39),
        ("name", wintypes.WCHAR * 80),
    ]


def derive():
    query = ctypes.WinDLL("advapi32.dll", use_last_error=True).GetCurrentHwProfileW
    query.argtypes = [ctypes.POINTER(HardwareProfile)]
    query.restype = wintypes.BOOL
    profile = HardwareProfile()
    if not query(ctypes.byref(profile)):
        raise RuntimeError(f"GetCurrentHwProfileW failed (error {ctypes.get_last_error()}).")
    if not re.fullmatch(r"\{[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}\}", profile.guid):
        raise RuntimeError("GetCurrentHwProfileW returned malformed data.")
    raw = bytes.fromhex(profile.guid[1:-1].replace("-", ""))
    if not any(raw):
        raise RuntimeError("GetCurrentHwProfileW returned a zero GUID.")
    return hmac.digest(b"Electron2D.OS.GetUniqueID", raw, "sha256").hex().encode("ascii")


def query_consumer(command):
    result = subprocess.run(
        [*command, "unique-id"],
        creationflags=subprocess.CREATE_NO_WINDOW,
        capture_output=True,
        timeout=30,
        check=False,
    )
    if result.returncode or result.stderr:
        raise RuntimeError(f"Hardware profile ID consumer failed (exit {result.returncode}).")
    return result.stdout


if __name__ == "__main__":
    if sys.platform != "win32" or len(sys.argv) < 2:
        raise SystemExit("Usage on Windows: test_windows_profile_id.py COMMAND [ARG ...]")
    expected = derive()
    first = query_consumer(sys.argv[1:])
    second = query_consumer(sys.argv[1:])
    if first != expected or second != expected:
        raise AssertionError("Independent processes did not match the Win32-derived ID.")
    print("Windows hardware profile ID: both headless processes matched the independent Win32 query.")

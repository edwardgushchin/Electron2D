"""Check the signed host-platform APK without printing either identifier."""

import argparse
import re
import shlex
import subprocess


PACKAGE = "org.electron2d.hostplatform"
PROBE = f"{PACKAGE}/{PACKAGE}.UniqueIDProbe"


def check(apk, serial, legacy_fixtures):
    def adb(*args, stdin=None):
        result = subprocess.run(
            ["adb", "-s", serial, *args], input=stdin, capture_output=True,
            text=True, timeout=120, check=False,
        )
        if result.returncode != 0:
            raise RuntimeError(f"adb {args[0]} failed (exit {result.returncode}).")
        return result.stdout.rstrip("\r\n")

    def read_setting():
        return adb("shell", "settings", "get", "secure", "android_id")

    def replace_setting(value):
        if value is None:
            command = "settings delete secure android_id"
        else:
            command = f"settings put secure android_id {shlex.quote(value)}"
        adb("shell", "sh", stdin=command + "\n")
        if read_setting() != ("null" if value is None else value):
            raise RuntimeError("The emulator did not apply the Android ID change.")

    def run(scenario):
        adb("shell", "am", "force-stop", PACKAGE)
        output = adb("shell", "am", "instrument", "-w", "-e", "scenario", scenario, PROBE)
        if f"INSTRUMENTATION_RESULT: identity=PASS api={api} scenario={scenario}" not in output.splitlines():
            failure = re.search(r"(?m)^INSTRUMENTATION_RESULT: identity=FAIL step=([a-z-]+) error=([A-Za-z]+)$", output)
            detail = f" ({failure[1]}, {failure[2]})" if failure else ""
            raise RuntimeError(f"Android API {api}: {scenario} failed{detail}.")
        print(f"Android API {api}: {scenario} passed.")

    api = int(adb("shell", "getprop", "ro.build.version.sdk"))
    if legacy_fixtures and (not 23 <= api <= 25 or adb("shell", "getprop", "ro.kernel.qemu") != "1"):
        raise RuntimeError("Source replacement requires a disposable Android API 23–25 emulator.")

    if adb("install", "-r", apk).splitlines()[-1:] != ["Success"]:
        raise RuntimeError("APK installation failed.")
    package_info = adb("shell", "dumpsys", "package", PACKAGE)
    permissions = re.search(r"(?m)^\s+requested permissions:\s*\n(?:^ {6,}\S.*\n?)*", package_info)
    if permissions and len(permissions.group().splitlines()) > 1:
        raise RuntimeError("The probe declares additional permissions.")

    run("first")
    run("second")
    if not legacy_fixtures:
        return

    original = read_setting()
    if not re.fullmatch(r"[0-9a-fA-F]{1,16}", original):
        raise RuntimeError("A valid original source is required.")
    try:
        replace_setting(None)
        run("missing")
        for invalid in ("123g", "0x123", "123456789abcdef00", " 123 ", "+123"):
            replace_setting(invalid)
            run("invalid")
        replace_setting("Ab9")
        run("valid")
        replace_setting("0011223344556677")
        run("valid")
    finally:
        replace_setting(original)
    run("valid")
    print(f"Android API {api}: original setting restored.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk")
    parser.add_argument("serial")
    parser.add_argument("--legacy-fixtures", action="store_true")
    options = parser.parse_args()
    check(options.apk, options.serial, options.legacy_fixtures)

"""Run the public consumer before and after applying App Sandbox."""

import os
from pathlib import Path
import plistlib
import subprocess
import sys
import tempfile
import uuid


def run(*command, **options):
    subprocess.run(command, check=True, timeout=1800, **options)


def main():
    if sys.platform != "darwin":
        raise SystemExit("This verification requires macOS.")

    project = Path(__file__).resolve().parent / "HostPlatform.Consumer.csproj"
    run("git", "rev-parse", "HEAD")
    run("sw_vers")
    run("uname", "-m")
    run("dotnet", "--version")

    environment = os.environ.copy()
    environment.pop("APP_SANDBOX_CONTAINER_ID", None)
    with tempfile.TemporaryDirectory(prefix="electron2d-app-sandbox-") as scratch:
        temporary = Path(scratch)
        bundle = temporary / "SandboxProbe.app"
        contents = bundle / "Contents"
        binaries = contents / "MacOS"
        binaries.mkdir(parents=True)
        executable = binaries / "HostPlatform.Consumer"
        identifier = f"com.electron2d.sandbox-probe.{uuid.uuid4().hex}"
        (contents / "Info.plist").write_bytes(plistlib.dumps({
            "CFBundleExecutable": executable.name,
            "CFBundleIdentifier": identifier,
            "CFBundlePackageType": "APPL",
            "CFBundleVersion": "1",
            "LSBackgroundOnly": True,
        }))
        run("dotnet", "publish", project, "-c", "Release",
            "--self-contained", "true", "-p:PublishSingleFile=true", "-o", binaries)

        # codesign treats files in MacOS as nested code. Put publish resources in Resources.
        resources = contents / "Resources"
        for published_file in sorted(binaries.rglob("*")):
            if not published_file.is_file() or published_file == executable:
                continue
            if published_file.suffix == ".dylib":
                run("codesign", "--force", "--sign", "-", published_file)
            else:
                destination = resources / published_file.relative_to(binaries)
                destination.parent.mkdir(parents=True, exist_ok=True)
                published_file.rename(destination)

        run(executable, "sandbox", "plain", env=environment)
        entitlements = temporary / "AppSandbox.plist"
        entitlements.write_bytes(plistlib.dumps({"com.apple.security.app-sandbox": True}))
        run("codesign", "--force", "--sign", "-", "--entitlements", entitlements, bundle)
        run("codesign", "--verify", "--strict", "--verbose", bundle)
        run("codesign", "--display", "--entitlements", "-", bundle)
        run(executable, "sandbox", "sandboxed", env=environment)


if __name__ == "__main__":
    main()

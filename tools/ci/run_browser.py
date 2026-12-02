"""Run the published browser test app in Chromium and require its PASS result."""

import argparse
from contextlib import contextmanager, suppress
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import tempfile
from threading import Event, Thread
import time
from urllib.error import URLError
from urllib.parse import quote, urlencode
from urllib.request import Request, urlopen
import uuid

from check_rid import check_notices


def validate_result(value, token):
    if not isinstance(value, dict) or value.get("run") != token or value.get("status") not in ("passed", "failed"):
        raise ValueError("Invalid or stale browser test result.")
    if not isinstance(value.get("error", ""), str):
        raise ValueError("Invalid browser error detail.")
    return value


@contextmanager
def temporary_profile():
    profile = tempfile.TemporaryDirectory(prefix="e2d-chromium-")
    try:
        yield profile.name
    finally:
        deadline = time.monotonic() + 10
        while True:
            try:
                profile.cleanup()
                break
            except PermissionError:
                # Windows child processes can release profile handles after Chrome exits.
                if os.name != "nt" or time.monotonic() >= deadline:
                    raise
                time.sleep(0.1)


def stop(process):
    # Chromium children can outlive the launcher and keep writing its temporary profile.
    if os.name == "nt":
        # Keep the root alive until taskkill has captured its children.
        if process.poll() is None:
            subprocess.run(["taskkill", "/PID", str(process.pid), "/T", "/F"],
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=10)
        if process.poll() is None:
            process.kill()
        process.wait(timeout=10)
        return

    try:
        with suppress(ProcessLookupError):
            os.killpg(process.pid, signal.SIGTERM)
        process.wait(timeout=10)
    except subprocess.TimeoutExpired:
        pass
    finally:
        with suppress(ProcessLookupError):
            os.killpg(process.pid, signal.SIGKILL)
        process.wait(timeout=10)


class Handler(SimpleHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def do_POST(self):
        if self.path != "/__electron2d_result":
            self.send_error(404)
            return
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if not 0 < length <= 16384:
                raise ValueError("Invalid result length.")
            value = validate_result(json.loads(self.rfile.read(length)), self.server.token)
        except (ValueError, UnicodeError):
            self.send_error(400)
            return
        self.server.result = value
        self.send_response(204)
        self.end_headers()
        self.server.completed.set()


def devtools_request(endpoint, path, method="GET"):
    with urlopen(Request(endpoint + path, method=method), timeout=10) as response:
        return response.read()


def wait_for_devtools(profile, process):
    port_file = Path(profile) / "DevToolsActivePort"
    deadline = time.monotonic() + 30
    while process.poll() is None and time.monotonic() < deadline:
        try:
            port = int(port_file.read_text(encoding="ascii").splitlines()[0])
            endpoint = f"http://127.0.0.1:{port}"
            return endpoint, json.loads(devtools_request(endpoint, "/json/version"))["Browser"]
        except (OSError, IndexError, ValueError):
            time.sleep(0.1)
    raise RuntimeError(f"Chromium DevTools did not start (process exit: {process.poll()}).")


def close_tab(endpoint, target_id):
    devtools_request(endpoint, f"/json/close/{target_id}")
    deadline = time.monotonic() + 10
    while time.monotonic() < deadline:
        targets = json.loads(devtools_request(endpoint, "/json/list"))
        if all(target["id"] != target_id for target in targets):
            return
        time.sleep(0.1)
    raise RuntimeError(f"Chromium did not close test tab {target_id}.")


def run_tab(server, process, endpoint, origin, phase, value):
    server.token = uuid.uuid4().hex
    server.result = None
    server.completed.clear()
    query = urlencode({"run": server.token, "phase": phase, "value": value})
    app_url = f"{origin}/index.html?{query}"
    target = json.loads(devtools_request(endpoint, f"/json/new?{quote(app_url, safe='')}", "PUT"))
    try:
        deadline = time.monotonic() + 120
        while not server.completed.wait(1):
            if process.poll() is not None or time.monotonic() >= deadline:
                raise RuntimeError(f"Browser phase {phase} exited or timed out without a test result.")
        if server.result["status"] != "passed":
            raise RuntimeError(f"Browser phase {phase} failed: " + server.result.get("error", ""))
    finally:
        close_tab(endpoint, target["id"])


def run(directory, browser):
    if not (directory / "index.html").exists():
        raise ValueError("The published browser test index is missing.")
    check_notices(lambda name: (directory / "licence" / name).read_bytes())
    with ThreadingHTTPServer(("127.0.0.1", 0), partial(Handler, directory=str(directory))) as server:
        origin = f"http://127.0.0.1:{server.server_port}"
        server.token = None
        server.result = None
        server.completed = Event()
        thread = Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            with temporary_profile() as profile, tempfile.TemporaryFile(mode="w+t") as log:
                process = subprocess.Popen([
                    browser, "--headless=new", "--disable-gpu", "--disable-dev-shm-usage",
                    "--no-first-run", "--disable-background-mode", "--disable-extensions",
                    "--user-data-dir=" + profile, "--remote-debugging-port=0", "--enable-logging=stderr",
                    "about:blank",
                ], stdout=log, stderr=log, text=True, start_new_session=os.name != "nt")
                try:
                    endpoint, version = wait_for_devtools(profile, process)
                    print(f"Chromium browser: {version}; origin: {origin}", flush=True)
                    value = uuid.uuid4().hex
                    run_tab(server, process, endpoint, origin, "write", value)
                    print(f"user:// wrote and committed '{value}'; persistence true; ordinary path read/write passed.", flush=True)
                    run_tab(server, process, endpoint, origin, "read-update", value)
                    print(f"First user:// read in a new tab matched '{value}'; persistence true; ordinary path was empty; update committed.", flush=True)
                    run_tab(server, process, endpoint, origin, "denied", value)
                    print("IndexedDB access denied; persistence false; temporary user:// and ordinary path read/write passed.", flush=True)
                    run_tab(server, process, endpoint, origin, "read-updated", value)
                    print(f"First user:// read after reopening matched '{value}-changed'; persistence true.", flush=True)
                    print("Browser WebAssembly contract checks passed in Chromium.")
                except (RuntimeError, URLError) as error:
                    log.seek(0)
                    raise RuntimeError(f"{error}\n{log.read()[-8000:]}") from error
                finally:
                    stop(process)
        finally:
            server.shutdown()
            thread.join()


def find_chromium():
    browser = shutil.which("google-chrome") or shutil.which("chromium") or shutil.which("chrome")
    if browser or os.name != "nt":
        return browser
    for key in ("PROGRAMFILES", "PROGRAMFILES(X86)", "LOCALAPPDATA"):
        if key in os.environ:
            path = Path(os.environ[key]) / "Google/Chrome/Application/chrome.exe"
            if path.is_file():
                return str(path)
    return None


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--browser", default=find_chromium())
    args = parser.parse_args()
    if not args.browser:
        parser.error("A Chromium browser is required.")
    run(args.directory.resolve(), args.browser)

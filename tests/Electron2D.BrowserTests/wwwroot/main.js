import { dotnet } from "./_framework/dotnet.js";
import { restoreUserFileSystem } from "./electron2d-userfs.js";

const parameters = new URLSearchParams(location.search);
const run = parameters.get("run");
const phase = parameters.get("phase");
const value = parameters.get("value");

try {
  if (phase === "denied") {
    indexedDB.open = () => {
      throw new DOMException("IndexedDB access denied for this test tab.", "SecurityError");
    };
  }
  // Keep optimized interpreter code fixed during strict warmed allocation checks.
  const runtime = await dotnet.withDiagnosticTracing(false)
    .withEnvironmentVariable("MONO_INTERPRETER_OPTIONS", "-tiering").create();
  const flush = await restoreUserFileSystem(runtime);
  const result = await runtime.runMain(runtime.getConfig().mainAssemblyName, phase ? [phase, value] : []);
  if (result !== 0) {
    throw new Error(`Managed test runner exited with ${result}`);
  }
  if (phase === "write" || phase === "read-update") {
    await flush();
  }
  globalThis.electron2dResult = { status: "passed" };
  document.body.textContent = "PASS";
} catch (error) {
  globalThis.electron2dResult = { status: "failed", error: String(error.stack ?? error).slice(0, 12000) };
  document.body.textContent = `FAIL: ${error}`;
  console.error(error.stack ?? error);
}

if (run) {
  await fetch("/__electron2d_result", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ run, ...globalThis.electron2dResult }),
  });
}

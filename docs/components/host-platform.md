# Host identity and runtime features

Last updated: 2026-12-03

## Scope and ownership

[`OS`](../classes/OS.md) owns process-wide platform, CPU, operating-system locale and sandbox observations. Its retained service caches immutable identity metadata and reuses the environment gate for live locale/sandbox reads. [`ProjectSettingsRegistry`](../classes/ProjectSettingsRegistry.md) uses the same host feature vocabulary. [`RenderingServer`](../classes/RenderingServer.md), CanvasBackend and GPUCanvasBackend own immutable session compression observations; NativeSystemFonts supplies the optional host-font capability. No new service identity or public Instance accessor is introduced.

## Runtime flow

GetName reports Windows/Linux/macOS/Android/iOS/tvOS/Web. Logical CPU count comes from the platform; it can differ from process scheduling capacity. GetProcessorName caches CPUID brand data, Linux CPU metadata, the Windows ARM64 registry name or the Apple system name in a native macOS arm64 process. Distribution/version queries parse bounded optional Linux metadata with exact keys; empty values retain fallback behavior. GetVersion falls back to the kernel build text on Linux. Missing optional input does not imply a fabricated hardware model.

GetLocale reads current LANG on Linux/FreeBSD, strips the encoding suffix and uses en when the variable is absent. Other hosts use the native preferred locale pointer array, which is freed deterministically. GetLocaleLanguage returns the first language component. These cold queries leave application Culture/catalogs unchanged. Linux sandbox checks use Flatpak/container markers and all of SNAP/SNAP_NAME/SNAP_REVISION; one or two unrelated variables are insufficient. Windows reads the AppContainer flag from the primary process token on each call, releasing the token on both success and failure. Win32Exception preserves the native error code when opening or querying it fails. These sandbox queries run before DisplayServer initialization. Profiles without an adapter throw PlatformNotSupportedException.

Host/build/architecture tags are shared with typed settings, including pc/mobile, x86/arm families, pointer bitness, single precision, template configuration and thread profile. Query matching follows the existing case-insensitive typed feature policy. Custom tags are live and runtime-managed; saving settings persists their typed override values, not an implicit activation. OS.HasFeature adds live movie, system-font and renderer observations. Project default overrides use host/custom tags; explicit supplied feature lists preserve their own selection context.

GPU renderer startup captures complete s3tc/rgtc/bptc family support for ordinary native uploads. Compatibility reports no such native upload family and uses existing decoded image input. OS.HasFeature returns false for renderer tags before startup/after shutdown. RenderingServer.HasOSFeature requires an active service, reads immutable data on any thread and returns false for unknown names. A capability query never opens a renderer. Optional system-font discovery can initialize its existing provider on first use.

## Windows ARM64 processor name

A native ARM64 process reads `ProcessorNameString` from `HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0`. The reader accepts a bounded `REG_SZ` and trims surrounding whitespace. A missing, unreadable or incorrectly typed value yields a cached empty string. Windows x86/x64 processes query CPUID when available.

The [Host processor name workflow](../../.github/workflows/host-processor-name.yml) uses `windows-11-arm` to assert the consumer process architecture, compare the cached public result with a separate PowerShell registry read and record the checked-out commit. The error profile checks a missing key or value, wrong types and oversized or empty values in a temporary user key, then reads a valid string from that key.

## Apple Silicon processor name

The runtime reads `machdep.cpu.brand_string` through `sysctlbyname` once per process. The bounded response must contain one nonblank, NUL-terminated UTF-8 name. A failed query or malformed response caches an empty result. The windowless `--processor-name` profile of `Electron2D.FastTests` calls the public API before engine startup and checks cache reuse. The [Host processor name workflow](../../.github/workflows/host-processor-name.yml) compares its output with `/usr/sbin/sysctl -n machdep.cpu.brand_string` on macOS arm64, records the checked-out commit and exercises an unavailable key and malformed response fixtures in `--processor-name-errors`.

## OS version and device model

GetVersion returns the Windows kernel major, minor and build, the Apple product major, minor and patch, or the Android recognized ROM version or SDK plus incremental build. Android uses the same ordered ROM properties for GetDistributionName, with the stock platform family as fallback. Linux retains the distribution VERSION or kernel build text. Web returns an empty version.

GetVersionAlias adds release branding on Windows and macOS and gives the stock release, SDK and incremental build on Android. Windows uses the native workstation/server product type with the build to identify the release. Android accepts the legacy release property when release-or-codename is absent. Linux, iOS, tvOS and Web return their ordinary version unchanged.

GetModelName uses Windows firmware registry values, preferring the system product and then the board product while ignoring blank and standard placeholder values. macOS reads hw.model, iOS/tvOS read hw.machine, and Android reads the product-model property. An unavailable model or a platform without a model source returns GenericDevice. These queries retain immutable process snapshots and run before display startup.

HostPlatform.Consumer identity compares Windows results with runtime version, installed product role and firmware registry data. The Windows identity profile also passes a NativeAOT publish using runtime and ILCompiler 10.0.14. The managed binary verifies Linux under WSL against os-release and the kernel build text. Both profiles check concurrent reads, zero managed allocation after warmup and unopened native services. The Apple, Android and browser test hosts include their corresponding assertions. The Android x64 test APK builds locally. Native execution on those hosts and package qualification remain open.

## Blocking thread delays

`OS.DelayMSEC` and `OS.DelayUSEC` use a monotonic elapsed clock and widen both input units before converting to ticks. A positive delay blocks its caller for at least the requested duration, subject to managed thread interruption. Desktop and mobile runtimes sleep for whole milliseconds and check the remaining fraction against the same clock. The browser runtime polls that clock on its calling thread because the browser UI thread cannot sleep synchronously. A zero duration returns immediately and a negative one throws before waiting. No SDL timer or display is needed.

`ELECTRON2D_TEST_OS_THREADS=delay` checks zero, negative and interrupted waits, both units, values past the 32-bit nanosecond boundary, a separate caller thread and Windows handle cleanup. It runs on Windows x64 and Arch Linux x64 under WSL. The browser suite includes both units on its UI thread. Browser execution, other target hosts and package qualification remain open.

## Installation and profile identity

On Linux, Windows and Android, `OS.GetUniqueID()` returns an Electron2D-keyed digest
without SDL or a window. Independent processes receive the same digest while
the underlying identifier stays the same. On hosts without an adapter,
the query throws `PlatformNotSupportedException`.
See [ADR 0113](../decisions/host-platform.md#installation-identity) for derivation and use boundaries.

### Linux installation identity

`OS.GetUniqueID()` reads the first nonblank line of `/etc/machine-id` on each
call. It splits lines at LF and trims surrounding whitespace, including a
trailing CR. The line must contain 32 lowercase
hexadecimal digits and represent a nonzero value. Missing or unreadable files,
blank input, the first-boot marker `uninitialized`, and other malformed first
lines yield an empty string. The query uses only this Linux source and opens it
read-only. [Linux machine-id format](https://www.freedesktop.org/software/systemd/man/latest/machine-id.html)

Reinstalling or replacing the machine ID can change the result.

The public consumer check requires Linux, .NET 10, Python 3 and bubblewrap with
mount namespace support. It compares fresh headless processes with an
independent digest and replaces the source only within private mounts. It
checks distinct inputs, parsing failures, missing files, denied reads and
restoration. The test prints only the scenario outcome.

```sh
dotnet build tests/HostPlatform.Consumer/HostPlatform.Consumer.csproj -c Release -r linux-x64
python3 -B tests/HostPlatform.Consumer/test_machine_id.py dotnet tests/HostPlatform.Consumer/bin/Release/net10.0/linux-x64/HostPlatform.Consumer.dll
```

### Windows hardware profile identity

Each call reads the current hardware profile from `GetCurrentHwProfileW`. A failed
query or a missing, malformed or zero GUID yields an empty string. Switching
profiles or replacing the profile GUID can change the result. The API exposes
only the digest and does not record the source GUID.

The Windows x64 consumer check starts two headless processes and compares their
results with a separate Win32 query. It prints only the scenario outcome. The
runtime test checks an injected API failure, invalid GUIDs and a fixed byte-order
vector. Run with .NET 10, Python 3 and a compatible Electron2D Windows native package.

```powershell
dotnet build tests/HostPlatform.Consumer/HostPlatform.Consumer.csproj -c Release -r win-x64
python -B tests/HostPlatform.Consumer/test_windows_profile_id.py dotnet tests/HostPlatform.Consumer/bin/Release/net10.0/win-x64/HostPlatform.Consumer.dll
dotnet run --project tests/Electron2D.Tests/Electron2D.Tests.csproj -c Release -p:Electron2DComputePython=python -p:Electron2DDevicePython=python -- --windows-profile-id
```

### Android app identity

Each call reads `Settings.Secure.ANDROID_ID` from the application context without
an Activity or additional permissions. On API 23–25, different apps of one user
on the same device can receive the same result. On API 26 and later, the source
is scoped to the app-signing key, user and device. Changes to the system source,
such as after a factory reset, can change the digest. An unavailable or invalid
setting returns an empty string. [Android SDK reference](https://developer.android.com/reference/android/provider/Settings.Secure#ANDROID_ID)

Build the signed [host platform consumer](../../tests/HostPlatform.Android/HostPlatform.Android.csproj)
with .NET 10, the Android workload and JDK 21. The check uses two fresh
processes, verifies the digest in the app and prints only the outcome. The
consumer disables the Android SDK's SDL preload and checks that SDL stays
unloaded throughout the query. Use
`--legacy-fixtures` on a disposable API 23–25 emulator to check missing and
malformed settings, corrected input and restoration.

```sh
dotnet build tests/HostPlatform.Android/HostPlatform.Android.csproj -c Release -r android-x64 --artifacts-path bin/android-id-qa
python3 -B tests/HostPlatform.Android/test_unique_id.py bin/android-id-qa/bin/HostPlatform.Android/release_android-x64/org.electron2d.hostplatform-Signed.apk SERIAL
```

The signed Release probe passed on Android x86-64 emulators at API 25 and 36.
Both profiles passed the fresh-process comparison. API 25 also passed the
missing, malformed and restored setting cases. Desktop regression checks
passed on Windows x64 and Arch Linux x64 under WSL2.

## Host entropy

`OS.GetEntropy(size)` uses the runtime cryptographic random provider also used by `Crypto`. It returns an independent array for each positive size and an empty array for zero. Negative sizes throw before allocation. An unavailable or failing provider propagates its exception. The call is synchronous and requires no display, renderer, scene or owner thread.

Run `HostPlatform.Consumer entropy` or set `ELECTRON2D_TEST_OS_ENTROPY=1` on the root runner. The shared profile exercises zero, one byte, 32 bytes, a 65,537-byte request, negative sizes, result ownership and parallel calls before native startup. It runs on Windows x64 and Arch Linux x64 under WSL. Further target and packaged execution follow ADR 0021.

## Invariants and errors

Host metadata and capability preparation are cold. Prepared immutable identity and feature queries reuse data; live environment queries may allocate. Null feature names throw ArgumentNullException; unknown/empty/malformed names return false. Native service shutdown removes its capability snapshot. Environment edits remain process-local and synchronized through OS. No shell subprocess is used to read host identity. Optional file reads have fixed byte budgets; parser results never execute shell syntax.

## Application sandbox

On macOS, the [headless public consumer](../../tests/HostPlatform.Consumer/test_macos_sandbox.py) runs the executable of a temporary app bundle before and after signing the app with only the App Sandbox entitlement. Each run compares `OS.IsSandboxed()` with native `getenv` and independently checks enforcement by attempting to listen on a loopback TCP port. The launcher removes any inherited `APP_SANDBOX_CONTAINER_ID` before both runs. The report includes the checked-out SHA, macOS version and architecture.

```bash
python3 -B tests/HostPlatform.Consumer/test_macos_sandbox.py
```

On Android, `OS.IsSandboxed()` reads the [Android Process API](https://developer.android.com/reference/android/os/Process) before or after Activity and DisplayServer startup, without requesting permissions.

| First API level | Process observation | Result |
| --- | --- | --- |
| 24 | `Process.isApplicationUid(Process.myUid())` is true | `true` |
| 28 | `Process.isIsolated()` is true | `true` |
| 29 | Current UID equals `Process.ROOT_UID` or `Process.SHELL_UID` | `false` |
| 33 | `Process.isSdkSandbox()` is true | `true` |

On API 23, every call throws `PlatformNotSupportedException`. On API 24–27, an unrecognized UID includes isolated processes. Root and shell identities remain unconfirmed through API 28, and other system or service UIDs remain unconfirmed at all levels. An unconfirmed profile throws `PlatformNotSupportedException`. A false result refers to the application sandbox. Android may still restrict the process through other mechanisms.

Build the Activity-free [Android consumer](../../tests/HostPlatform.Android/HostPlatform.Android.csproj) with .NET 10, the Android workload and JDK 21. The example uses an x86-64 target. Run it on each Android level with a compatible device or emulator.

```sh
dotnet build tests/HostPlatform.Android/HostPlatform.Android.csproj -c Release -r android-x64 --artifacts-path bin/android-sandbox-qa
adb -s SERIAL install -r bin/android-sandbox-qa/bin/HostPlatform.Android/release_android-x64/org.electron2d.hostplatform-Signed.apk
adb -s SERIAL shell am instrument -w org.electron2d.hostplatform/org.electron2d.hostplatform.SandboxProbe
adb -s SERIAL logcat -d -s Electron2DSandbox:I
```

Instrumentation expects `sandbox=PASS`. Its two receipts show the package UID, the kernel UID for each process and the API result. The consumer launches no Activity and requests no permissions. On x86-64 emulators, both processes throw on API 23. On API 24, the application returns true and the isolated service throws. Both processes return true on API 28 and 37. The consumer does not start an SDK Sandbox provider or a privileged host process.

## Verification and limits

`tests/HostPlatform.Consumer` uses only public runtime API. Managed mode checks Linux metadata, host/custom feature selection, persistence boundaries, LANG isolation and Snap combinations. `gpu OUTPUT` and `compatibility OUTPUT` select BC1 or RGBA input, render red pixels and save a native framebuffer. Root `ELECTRON2D_TEST_HOST_PLATFORM=1` links the same checks and adds exact-key/quote/malformed metadata fixtures. JIT, strict NativeAOT, both Linux display protocols and both renderer backends are separate observations. Warm queries measure owner-managed bytes only. The Windows sandbox scenario compares the public result in a normal child and a real AppContainer child with an independent observation of each child token. The root Windows sandbox check exercises native access denial and samples the kernel handle count with `GetProcessHandleCount` before and after 1,024 queries. Sandbox adapters for iOS, tvOS and Web remain open, along with remaining version/model host qualification, simulator/browser feature adapters, physical GPU, native allocation, editor and human acceptance.

On Windows, run the public sandbox scenario and the native error and handle checks from the repository root with the current Windows native package available:

```powershell
dotnet run --project tests/HostPlatform.Consumer/HostPlatform.Consumer.csproj -c Release -- sandbox
$env:ELECTRON2D_TEST_WINDOWS_SANDBOX = '1'
try {
    dotnet run --project tests/Electron2D.Tests/Electron2D.Tests.csproj -c Release
} finally {
    Remove-Item Env:ELECTRON2D_TEST_WINDOWS_SANDBOX
}
```

## Decisions

[ADR0113](../decisions/host-platform.md#adr-0113), [ADR0019](../decisions/core-data-io.md#adr-0019), [ADR0021](../decisions/product.md#adr-0021), [ADR0028](../decisions/rendering.md#adr-0028), [ADR0095](../decisions/singleton-services.md#adr-0095).

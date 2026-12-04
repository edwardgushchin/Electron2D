# Host platform queries

Last updated: 2026-12-03

<a id="adr-0113"></a>
## ADR 0113: Retained host identity and feature queries

Last updated: 2026-12-03

- Status: Accepted
- Scope: OS native memory, platform/CPU/locale/sandbox queries, thread identities/native naming, typed project host tags, renderer feature observations and system trust-anchor exports
- Preserves: [0004](product.md#adr-0004), [0019](core-data-io.md#adr-0019), [0021](product.md#adr-0021), [0028](rendering.md#adr-0028), [0095](singleton-services.md#adr-0095)

### Context

Games need to choose assets and worker settings using the actual host and available rendering path. A package being installed does not establish native compression support, and application translation culture is separate from operating-system locale. Existing process/environment, typed project feature and renderer lifecycle services provide those observations without opening another device.

### Decision

OS keeps static public operations on its retained service. GetName reports the platform family. GetProcessorCount uses the native logical-core query, including its unknown-zero result; it is host information rather than a worker recommendation. GetProcessorName caches available CPUID brand data, Linux CPU metadata, the [Windows ARM64 registry CPU name](../components/host-platform.md#windows-arm64-processor-name) or the macOS arm64 system CPU brand string. GetDistributionName uses the exact Linux os-release NAME field, with platform-family fallback. Linux GetVersion uses the exact VERSION field, falling back to the kernel build description. Optional metadata reads are bounded and cold; immutable results are prepared once. The [version and device identity adapters](../components/host-platform.md#os-version-and-device-model) supply Windows exact version and product/board data, Apple product version and model and Android ROM/build/product data. The existing reference fallbacks apply when the host does not provide branded or device metadata.

Linux/FreeBSD locale queries read live LANG and strip the encoding suffix, using en only when absent. Other profiles use the native preferred locale API, serialized with environment edits and freed after reading its pointer array. GetLocaleLanguage returns the language component, including three-letter languages and nonstandard system values. Neither query assigns TranslationServer.Culture; ADR0007 retains its managed application-culture startup policy. IsDebugBuild observes the engine assembly's build, independently of debugger attachment. On Linux, IsSandboxed checks Flatpak/container markers and the complete three-variable Snap environment. On Windows, it reads TokenIsAppContainer from the primary token of the current process, closes the token after each query, and propagates native errors as Win32Exception. The sandbox query works independently of display initialization. Profiles without an adapter throw PlatformNotSupportedException.

On macOS, IsSandboxed returns whether the live process environment contains APP_SANDBOX_CONTAINER_ID. The marker is mutable and cannot establish permissions or detect other kinds of process restriction.

On Android, IsSandboxed uses public process APIs independently of Activity startup, without additional permissions. Positive SDK Sandbox (API 33), isolated process (API 28) or application UID (API 24) checks return true. A current UID matching the public root or shell UID constants (API 29) confirms a host outside the application sandbox and returns false. API 23 and every unconfirmed profile throw PlatformNotSupportedException. The query describes application sandboxing and does not inspect other process restrictions.

OS and ProjectSettings share normalized, case-insensitive host/build/architecture tags under ADR0019. Host tags include process bitness and architecture families, scalar precision, template/build role and current supported thread profile. Custom project tags remain runtime-managed; saved typed overrides follow explicit feature activation. OS.HasFeature also observes live movie output state, the available system-font provider and current renderer tags. Unknown tags return false and null is rejected. Dynamic service observations are available through OS; the typed registry's default feature set remains its documented host/custom set, while explicit caller feature lists retain their own complete selection context.

RenderingServer.HasOSFeature reports the active ordinary native-image upload profile. Each GPU backend captures complete BC family support after creating its already selected device; compatibility has no native compressed-upload family. Queries reuse immutable session data, require no new device and can run across threads. OS returns false for renderer tags without a published service; the renderer's public operation retains its ordinary active-service requirement. Native capability data retires with the session. CPU decompression support and unrelated SDL device-only image roles do not advertise ordinary canvas native upload support.

### Installation identity

The retained OS service exposes a cold, read-only query through `OS.GetUniqueID()`
for the Linux installation and current Windows hardware profile. It returns the
lowercase hexadecimal HMAC-SHA256 digest of the 16 decoded source bytes using
the fixed key `Electron2D.OS.GetUniqueID`. On Windows, it validates the braced GUID
from `GetCurrentHwProfileW`, then decodes the hexadecimal pairs left to right
after removing braces and hyphens. The byte order follows the text, so
`{00112233-4455-6677-8899-AABBCCDDEEFF}` starts with bytes `00 11 22 33`.

On Android API 23 and later, the query reads `Settings.Secure.ANDROID_ID` via the
application context on each call. It accepts one to sixteen ASCII hexadecimal
digits in either case, pads with leading zeroes to sixteen digits, and decodes
eight bytes in text order (most significant byte first). It returns lowercase
hexadecimal HMAC-SHA256 using the separate fixed key
`Electron2D.OS.GetUniqueID.Android`. A missing application resolver, an
unavailable setting or a runtime failure during the read yields an empty
string, as does input outside the accepted format. Only the derived value can
leave the adapter. Reading the setting requires no additional permissions.
API 23–25 scope the setting to the user and device, so apps can share the same
result. API 26 and later scope it to the app-signing key, user and device.

Independent processes receive the same result while the source is unchanged.
Reinstallation or a Windows profile change can change the result. Use it for local
distinction only. It provides no device authentication. A failed read or invalid
source returns an empty string. Hosts without an adapter throw
`PlatformNotSupportedException`. See [host identity sources and checks](../components/host-platform.md#installation-and-profile-identity).

### Thread identities and names

OS.GetThreadCallerID exposes process-local engine identity, not a native kernel
thread number. Ordinary threads have stable distinct identities; the reserved
main identity is assigned to the actual Engine lifecycle owner before startup
callbacks. Manual and owned-window hosts share this role. Failed or normal
retirement clears it before another lifecycle starts; first-use workers and
rejected competing hosts cannot capture it. Retained native-service owner restrictions
remain in force across lifecycle changes. Identity grants no additional scene,
processing-group or native permission. Thread start/join/priority and the unresolved
thread-safety override remain separate under ADR 0104.

OS.SetThreadName submits the caller's native name through pthread naming on
Linux/Android/Apple and SetThreadDescription on Windows. Typed exceptions replace
native error sentinels. Null/embedded NUL input rejects before submission, native
length limits are preserved without truncation and missing adapters fail explicitly.
See [thread identity and naming](../components/os-thread-identity.md) for ownership
and executable verification boundaries.

### Native memory snapshots

OS.GetMemoryInfo returns an immutable OSMemoryInfo value with signed byte counts
and an independent -1 sentinel for each unknown or unrepresentable result. It
queries the host on each call without initializing SDL, a window or a renderer;
concurrent callers do not share mutable output. Host totals do not represent a
container quota, the managed heap or a reservation.

Linux/Android use sysinfo totalram, freeram and freeswap with mem_unit. This is
the kernel source of the pinned proc memory fields: Available is Free plus free
swap, without adding reclaimable cache or MemAvailable. Windows uses
GetPerformanceInfo: PhysicalTotal, PhysicalAvailable and CommitLimit multiplied
by PageSize. Its Available includes existing commitments, preserving the native
commit-limit contract rather than claiming a remaining allocation guarantee.
Apple uses hw.memsize and host_statistics64 with the pinned used-page formula;
macOS adds vm.swapusage available bytes, while mobile/TV has no swap contribution.
The permanent service retains one Apple host-port send right for process lifetime.

Stack preserves the native implementations: Unix reports the process soft
RLIMIT_STACK (including on worker threads); Windows reports the calling thread's
GetCurrentThreadStackLimits range. Unlimited limits become -1. Known zero budgets
remain zero, a deliberate correction to truthiness-based sentinel assignment.
Native failures preserve other independent fields. Multiplication, addition and
Apple page subtraction reject overflow or inconsistent readings as unknown.
Platforms without an adapter fail explicitly. See [host memory](../components/host-memory.md)
for the public fields, independent native checks and platform qualification limits.

### System CA snapshots

OS.GetSystemCACertificates is a cold, concurrent, fresh export of public trust-anchor encodings as concatenated PEM, independent of display/renderer initialization. It does not install certificates, load private keys, select an application trust policy or replace TLSOptions.Client's existing live OS-chain validation. An explicit X509Certificate loaded from this text supplies a custom anchor snapshot; certificate bytes cannot preserve every native policy, disallow-time change, usage constraint or revocation decision.

Windows opens the effective current-user ROOT collection (including inherited machine roots) read-only and existing-only. Retain provider order and omit a certificate whose CERT_DISALLOWED_FILETIME_PROP_ID has arrived. An empty disallow marker is also omitted: real Windows stores contain this zero-byte form, so treating unwritten FILETIME bytes as a date would use uninitialized data. Other malformed sizes and native read/enumeration failures reject the snapshot. Release every enumerated context, including on failure, and close the store. Native errors become IOException rather than an indistinguishable successful empty result.

Desktop Linux/FreeBSD read the first existing native bundle in this order: /etc/ssl/certs/ca-certificates.crt, /etc/pki/ca-trust/extracted/pem/tls-ca-bundle.pem, /etc/ca-certificates/extracted/tls-ca-bundle.pem, /var/lib/ca-certificates/ca-bundle.pem and /etc/ssl/cert.pem. No configured compile-time preferred path exists in this product. Preserve the bundle text and return empty only when no standard source exists; a chosen source's I/O error propagates. macOS copies SecTrustCopyAnchorCertificates and certificate DER, releasing copied CoreFoundation objects. Unsupported mobile/TV/browser adapters fail explicitly. Desktop adapter source is not proof of execution on a foreign host.

The [system certificate component](../components/system-certificates.md) owns public/independent native checks, exact-source failure controls and package/AOT evidence. The private fixture uses memory stores only; it never mutates an OS trust store. Empty input, past/future/empty disallow markers, native open/property/enumeration errors and retirement are distinct controls. Full native allocation and ADR 0021 host/package qualification remain open.

### Verification and remaining gates

The public HostPlatform.Consumer checks host metadata, shared and custom tags, typed override selection/save/load, live locale/environment isolation, sandbox boundaries and prepared queries. Its native modes select an actual compressed or fallback texture, draw and capture pixels on each claimed backend/display pair. Root checks cover metadata parsing and related project/environment/process/font/movie contracts. Strict NativeAOT is a separate executable gate. Target qualification for detailed version/model queries and foreign sandbox and simulator/browser feature adapters, native allocations, physical GPU, editor and human acceptance remain distinct from the exercised Linux profile.

### Reference evidence

The pinned [thread identity and main-role implementation](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/core/os/thread.cpp)
and [POSIX name submission](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/drivers/unix/thread_posix.cpp)
retain logical identities and native naming failures as distinct contracts.

The pinned [OS feature dispatch](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/core/os/os.cpp#L471-L644), [Linux metadata and sandbox queries](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/platform/linuxbsd/os_linuxbsd.cpp#L211-L344) and [Unix locale query](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/drivers/unix/os_unix.cpp#L1031-L1042) define the applicable behavior. Exact metadata key parsing avoids matching VERSION_ID or PRETTY_NAME when another field was requested. No comparison engine identity enters production source, XML or the public wiki.

The pinned [Unix memory query](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/drivers/unix/os_unix.cpp#L406-L607)
and [Windows memory query](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/platform/windows/os_windows.cpp#L1249-L1302)
define memory sources and platform-specific budget meanings.

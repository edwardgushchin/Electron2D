# OS

Last updated: 2026-12-03

**Namespace:** `Electron2D`. **Declaration:** `public sealed class Electron2D.OS`. **Inherits:** `ElectronObject`. **Inherited By:** —. **Source:** [source](../../src/Core/OS/OS.cs). **Component:** [File dialogs](../components/file-dialogs.md).

Retained permanent process operating-system service with static operations and named Engine lookup. It cannot be independently constructed, disposed or unregistered. `MoveToTrash()` uses system GIO on desktop Linux, the [Windows Shell recycle adapter](../components/windows-trash.md) and the [macOS Foundation trash service](../components/file-dialogs.md#macos-trash). Each service handles its platform's recoverable trash. ShellOpen delegates URI/path requests to SDL. [ShellShowInFileManager](../components/file-manager.md) uses Windows Shell identities or Linux FileManager1 to open directories and request exact item selection. macOS native selection requires its backend.

`GetSystemCACertificates()` exports fresh public system CA encodings as PEM for an explicitly selected X509Certificate/TLSOptions trust snapshot. It uses read-only native Windows ROOT/disallow metadata, standard desktop Unix bundles or macOS anchors, without display initialization or trust-store mutation. See [system certificates](../components/system-certificates.md) for source order, native ownership, empty/error behavior, default live OS-trust distinction and verified platform boundaries.

`GetStaticMemoryUsage()` and `GetStaticMemoryPeakUsage()` report the current and highest simultaneous byte counts from the process allocation ledger. They work without a window. Results range from `0` to `long.MaxValue`. Freeing memory reduces the current count and preserves the peak, including peaks between reads. Each call reads the ledger separately.

Release returns `0` for both methods. Debug uses the [instrumented Linux x64 profile](../../tools/runtime-native/memory/README.md), with workstation GC and concurrent collection disabled. The ledger includes dynamic and frozen managed objects and tracked native CPU payloads, including tracked UTF-8 buffers. It excludes GPU memory, stacks, JIT code, unused GC capacity, bookkeeping and allocations outside the ledger. Debug throws `PlatformNotSupportedException` with an ordinary managed runtime or an incompatible allocation ABI. An absent native module can surface as `DllNotFoundException`. See [qualified profiles and allocation boundaries](../coverage/performance-producers.md#managed-heap-source-qualification).

Empty/null/NUL inputs fail before external work. Recoverable trash failure throws IOException or unavailable-service NotSupportedException. Launch failure throws InvalidOperationException. These blocking native operations are unsuitable for real-time callbacks. FileDialog invokes trash only after its confirmation; the caller decides when to launch an external application.

The isolated XDG child verifies recovery content/metadata and symlink-target preservation. Windows file-manager checks inspect the native folder view and exact selection through an independent SDK observer. Other external application launches, native heaps and foreign platforms retain their separate gates. See the [file-dialog component](../components/file-dialogs.md).

Process argv, Linux MIDI names and GIO paths use [tracked UTF8 input storage](../coverage/performance-producers.md#legacy-platform-input-conversion-2026-10-29); partial preparation retires preceding buffers.

## Methods

| Complete declaration | Contract |
| --- | --- |
| `public static System.Int64 GetStaticMemoryUsage()` | Reads current combined allocation bytes. Returns zero in Release. |
| `public static System.Int64 GetStaticMemoryPeakUsage()` | Reads the retained peak of simultaneous combined allocation bytes. Returns zero in Release. |
| `public static System.Boolean IsUserFSPersistent()` | Reports whether the active `user://` filesystem persists between launches. Web requires a restored, working IndexedDB mount containing the active user root. See [Web user storage](../components/project-settings.md#web-user-storage). |
| `public static System.Void MoveToTrash(System.String path)` | Moves a file, directory or symbolic link to the desktop trash without permanently deleting it. path: An ordinary, res:// or user:// path identifying the entry itself. System.ArgumentException: The path is empty or contains a null character. System.ArgumentNullException: The path is null. System.NotSupportedException: The platform or system trash service is unavailable. System.IO.IOException: The native service cannot trash the entry. |
| `public static System.Void ShellOpen(System.String uri)` | Requests the platform's default application for a URI or filesystem resource. uri: A nonempty URI or ordinary filesystem path. System.ArgumentException: The resource identifier is empty or contains a null character. System.InvalidOperationException: The native platform rejects the launch request. |
| `public static System.Void ShellShowInFileManager(System.String fileOrDirPath, System.Boolean openFolder = true)` | Requests the file manager for an ordinary filesystem path; globalize project paths first. Windows enters a directory when openFolder is true, otherwise selects the file/directory in its parent. Existing directory views retain native selection state. Linux sends `ShowFolders` for directory entry and `ShowItems` for selection. If the service is absent, Linux opens the requested or containing folder. Invalid empty/null/NUL input fails before external work. A missing target or native rejection throws `IOException`. The macOS backend remains unavailable. See [native behavior and verification](../components/file-manager.md). |
| `protected override System.Void ValidateDisposal()` | Inherited dialog/tree/scene lifecycle extension point; see the owning base reference. |

## Android application permissions

| Complete declaration | Contract |
| --- | --- |
| `public static System.Boolean RequestPermission(System.String name)` | Returns true for an already-granted manifest permission. An eligible request for a denied dangerous permission goes through the game Activity and reports its decision through `MainLoop.OnRequestPermissionsResult`. |
| `public static System.Boolean RequestPermissions()` | On Android API 23+, returns true when every declared dangerous permission is already granted or none are declared. Otherwise returns false and queues missing permissions if the game Activity is active. Other hosts return false. See [native permission results](../components/main-loop.md#native-permission-results). |
| `public static System.String[] GetGrantedPermissions()` | Reads which declared dangerous permissions Android currently grants to the application without opening a dialog. |
| `public static System.Void RevokeGrantedPermissions()` | On Android API 33+, asks Android to revoke the application's granted dangerous permissions when it can safely terminate the app's processes. An empty list, earlier Android versions, and other hosts have no effect. |

See [permission delivery and platform behavior](../components/main-loop.md#native-permission-results).

## Graphics driver

`GetVideoAdapterDriverInfo()` returns the active renderer's reported driver name and version on Windows and desktop Linux. Each available pair is caller-owned. Direct3D reads its selected adapter's description and version through DXCore when available. See [graphics adapter identity](../components/graphics-adapter-identity.md) for unavailable values.

## Storage, verification and decisions

FileDialogTests, DisplayServerDialogTests and FileDialogRenderingTests exercise the connected owner workflow, saved fresh-process scenes, current Linux native keyboard/pointer/pixels and retained rendering. Their exact measured boundaries and absent native chooser/platform prerequisites are recorded in the [component](../components/file-dialogs.md). [ADR 0051](../decisions/enum-identities.md#adr-0051) controls enum identity; [ADR 0095](../decisions/singleton-services.md#adr-0095) controls static retained service access.

## System font integration

[System font matching](../components/system-fonts.md) adds installed families/styles/logical collection faces and owned automatic text fallback over the shared native owner and canvas path. FontFile.AllowSystemFallback defaults to true; explicit resources retain precedence and explicit support queries remain distinct from automatic rendered coverage. Active parent readers retain retired fallback faces through policy changes. SystemFont archives store preferences and rematch the host. Linux Fontconfig, Windows DirectWrite and macOS CoreText catalogs execute through the same text consumers; Windows native SDK/file/face/metric and both-backend pixel checks are recorded in the component. Unqualified raster modes, native heaps and wider target acceptance remain separate.

<a id="getsystemfontpath"></a>
`public static System.String GetSystemFontPath(System.String fontName, System.Int32 weight = 400, System.Int32 stretch = 100, System.Boolean italic = false)`

Returns copied catalog family names, the closest style file or ordered files contributing text/locale coverage. These are cold static queries independent of a graphics session. Empty/absent catalog results are explicit; null/NUL or queries above 65536 UTF16 units fail. Weight clamps to 100..999 and stretch to 50..200. Script metadata is accepted while actual coverage/locale drives native matching. Linux uses optional host Fontconfig; Windows uses DirectWrite local file/face matching. macOS uses CoreText and returns an empty style path for unknown families. See the component for the native verification profile.

<a id="getsystemfontpathfortext"></a>
`public static System.String[] GetSystemFontPathForText(System.String fontName, System.String text, System.String locale = "", System.String script = "", System.Int32 weight = 400, System.Int32 stretch = 100, System.Boolean italic = false)`

Returns copied catalog family names, the closest style file or ordered files contributing text/locale coverage. These are cold static queries independent of a graphics session. Empty/absent catalog results are explicit; null/NUL or queries above 65536 UTF16 units fail. Weight clamps to 100..999 and stretch to 50..200. Script metadata is accepted while actual coverage/locale drives native matching. Linux uses optional host Fontconfig; Windows uses DirectWrite local file/face matching. macOS uses CoreText and returns an empty style path for unknown families. See the component for the native verification profile.

<a id="getsystemfonts"></a>
`public static System.String[] GetSystemFonts()`

Returns copied catalog family names, the closest style file or ordered files contributing text/locale coverage. These are cold static queries independent of a graphics session. Empty/absent catalog results are explicit; null/NUL or queries above 65536 UTF16 units fail. Weight clamps to 100..999 and stretch to 50..200. Script metadata is accepted while actual coverage/locale drives native matching. Linux uses optional host Fontconfig; Windows uses DirectWrite local file/face matching. macOS uses CoreText and returns an empty style path for unknown families. See the component for the native verification profile.

## Independent process operations

OS process operations use the retained static service. CreateProcess starts a literal executable/argv independently; CreateInstance restarts the current application, including the entry assembly for a framework-dependent host. Execute blocks and appends one captured string after exit, preserving existing collection items. Windows and POSIX stdout/stderr capture merges into one native stream in write order; nonzero exit codes remain ordinary results. Arguments never enter an implicit shell. GetExecutablePath returns the actual native host path, GetCommandLineArgs copies application arguments, and GetCommandLineUserArgs copies the suffix after the first -- or ++ separator.

ExecuteWithPipe returns ProcessPipes with PID, owned bidirectional StandardIO and read-only StandardError FileAccess streams. Pipes are non-seekable. Blocking I/O waits on the caller; nonblocking ReadBytes returns an available prefix immediately without mistaking NotReady for EOF. Exact reads can consume an incomplete prefix before throwing IOException; use byte buffers for incremental framing. A partial write throws PipeWriteException.BytesWritten so retries send only the remainder. Closing/disposal releases streams without killing the independent process. Native SafeHandles also release forgotten streams. IsProcessRunning queries native IDs, GetProcessExitCode retains the most recently owned child status, and Kill terminates only one process, never its descendants. IDs may be reused by the OS. Completed children release native/BCL handles; a small exit-history record remains in the service.

This is cold, blocking/allocating process and I/O work. It is unsuitable for real-time callbacks. The runtime does not impose application-specific deadlines or kill policy. Tooling hosts still own cancellation, deadlines, diagnostics and project orchestration under ADR 0090. Linux/.NET10 with SDL3.4.18 is exercised. Mobile launch adapters and general macOS .app selection remain exact dependencies. Windows x64 shared-output and console-identity checks execute; other architectures/sandboxes remain unqualified. Arbitrary named pipe:// paths remain unavailable; these pipe://PID/channel values identify already-owned streams and do not create a named-pipe connector. See [executable checks and examples](../components/processes.md).

## Process method reference

| Declaration | Contract |
| --- | --- |
| `public static System.Int32 CreateInstance(System.ReadOnlySpan<System.String> arguments)` | [CreateInstance](#createinstance) |
| `public static System.Int32 CreateProcess(System.String path, System.ReadOnlySpan<System.String> arguments, System.Boolean openConsole = false)` | [CreateProcess](#createprocess) |
| `public static System.Int32 Execute(System.String path, System.ReadOnlySpan<System.String> arguments, System.Collections.Generic.ICollection<System.String> output = null, System.Boolean readStderr = false, System.Boolean openConsole = false)` | [Execute](#execute) |
| `public static Electron2D.ProcessPipes ExecuteWithPipe(System.String path, System.ReadOnlySpan<System.String> arguments, System.Boolean blocking = true)` | [ExecuteWithPipe](#executewithpipe) |
| `public static System.Int32 GetProcessID()` | [GetProcessID](#getprocessid) |
| `public static System.String GetExecutablePath()` | [GetExecutablePath](#getexecutablepath) |
| `public static System.String[] GetCommandLineArgs()` | [GetCommandLineArgs](#getcommandlineargs) |
| `public static System.String[] GetCommandLineUserArgs()` | [GetCommandLineUserArgs](#getcommandlineuserargs) |
| `public static System.Int32 GetProcessExitCode(System.Int32 pid)` | [GetProcessExitCode](#getprocessexitcode) |
| `public static System.Boolean IsProcessRunning(System.Int32 pid)` | [IsProcessRunning](#isprocessrunning) |
| `public static System.Void Kill(System.Int32 pid)` | [Kill](#kill) |

### Process method descriptions


<a id="createinstance"></a>
`public static System.Int32 CreateInstance(System.ReadOnlySpan<System.String> arguments)`

Restarts the current native application; a dotnet host prepends its entry assembly. New arguments replace the original argv. Returns child PID; launch failure throws. Android application activity launch is unavailable.

<a id="createprocess"></a>
`public static System.Int32 CreateProcess(System.String path, System.ReadOnlySpan<System.String> arguments, System.Boolean openConsole = false)`

Starts a literal executable and separate ordered arguments; no implicit shell. Virtual project/user paths resolve before launch. Returns a native PID; failures throw before result publication. The child survives renderer/application shutdown. Windows true creates a separate console even with a console-owning parent; false suppresses a console. macOS general .app/Android launch remain dependencies.

<a id="execute"></a>
`public static System.Int32 Execute(System.String path, System.ReadOnlySpan<System.String> arguments, System.Collections.Generic.ICollection<System.String> output = null, System.Boolean readStderr = false, System.Boolean openConsole = false)`

Blocks until actual exit, captures/discards omitted stdout and disabled stderr, and appends one complete output string to a supplied collection. Existing items remain. Windows and POSIX stderr merging preserves native write order on one pipe; large output is drained before exit polling. Windows openConsole selects a separate console or suppresses it without changing capture. Output allocation and unbounded child duration are caller policy.

<a id="executewithpipe"></a>
`public static Electron2D.ProcessPipes ExecuteWithPipe(System.String path, System.ReadOnlySpan<System.String> arguments, System.Boolean blocking = true)`

Starts native owned stdin/stdout and stderr streams, returning ProcessPipes. Blocking I/O waits on the caller. Nonblocking ReadBytes returns available prefixes and keeps EOF false for temporary readiness; partial writes throw PipeWriteException with BytesWritten. Closing pipes does not kill the child. Streams have no cursor/length/resize/whole-file snapshot. Mobile and .app adapters remain dependencies.

<a id="getprocessid"></a>
`public static System.Int32 GetProcessID()`

Returns Environment.ProcessId, the actual current native process identity.

<a id="getexecutablepath"></a>
`public static System.String GetExecutablePath()`

Returns Environment.ProcessPath, the actual native executable (dotnet for framework-dependent applications); unavailable hosts throw.

<a id="getcommandlineargs"></a>
`public static System.String[] GetCommandLineArgs()`

Returns a new string array of application arguments in original literal order, excluding the executable/entry assembly. No shell decoding or mutation of process state.

<a id="getcommandlineuserargs"></a>
`public static System.String[] GetCommandLineUserArgs()`

Returns an independent suffix after the first -- or ++ separator; absent separator yields an empty array. Later separators remain literal arguments.

<a id="getprocessexitcode"></a>
`public static System.Int32 GetProcessExitCode(System.Int32 pid)`

For a positive owned PID, polls/caches actual completed status; returns -1 while running; unknown children throw ArgumentException. Exit history refers to the most recently created child with that PID and retains small metadata after native handles release. Invalid nonpositive IDs throw.

<a id="isprocessrunning"></a>
`public static System.Boolean IsProcessRunning(System.Int32 pid)`

Queries a positive PID. Tracked children are polled/reaped before native lookup; IDs reused by external processes resolve current running state. Missing processes return false; denied/unavailable platform inspection may throw.

<a id="kill"></a>
`public static System.Void Kill(System.Int32 pid)`

Forces termination of one positive native PID; descendants survive. Owned BCL/native handles and external native process lookup execute. Missing/denied targets throw. A later poll reaps exit status; PID reuse is an OS race callers must consider.

## Process environment and directories

GetEnvironment, HasEnvironment, SetEnvironment and UnsetEnvironment manage process-local variables, including empty values, with native SDL child inheritance. GetConfigDir, GetDataDir, GetCacheDir and GetTempDir expose host paths; GetUserDataDir returns the current user:// root. GetSystemDir accepts the nested SystemDir enum and native user-directory policy. Android may create an app-specific external directory during lookup. The query leaves filesystem permissions in effect. See [behavior, failures and executable verification](../components/os-environment.md).

| API | Contract |
| --- | --- |
| GetEnvironment(string variable) / HasEnvironment(string variable) | Empty result for absent variables; existence distinguishes an empty value. |
| SetEnvironment(string variable, string value) / UnsetEnvironment(string variable) | Update managed and SDL environments for subsequent children; process-local, validated names and literal values. |
| GetConfigDir() / GetDataDir() / GetCacheDir() / GetTempDir() | Global host paths, with absolute XDG overrides on Linux. |
| GetUserDataDir() | Exact active ProjectSettings.UserDataRoot. |
| GetSystemDir(SystemDir dir, bool sharedStorage = true) | Native Desktop, DCIM, Documents, Downloads, Movies, Music, Pictures and Ringtones roles. On Android, the storage selector chooses shared or app-specific external storage. Desktop and unknown roles return the corresponding Android root. |

## Standard handles and input

On Android, iOS, tvOS, MacCatalyst and browser profiles, both reads throw `PlatformNotSupportedException` after size validation and before attempting a managed console handle. Invalid buffer sizes retain `ArgumentOutOfRangeException`.

GetSTDINType, GetSTDOUTType and GetSTDERRType return the nested StdHandleType enum. ReadBufferFromSTDIN reads actual owned bytes, filling pipe/file requests or returning a terminal line/prefix. ReadStringFromSTDIN reads a bounded UTF-8 line, normalizes CRLF and removes trailing LF without taking the next line. These cold blocking operations borrow the process handle and reject invalid sizes/handles or invalid UTF-8 explicitly. See [complete semantics, native adapters and child-process checks](../components/standard-input.md).

## Restart on normal process exit

| Complete declaration | Contract |
| --- | --- |
| `public static void SetRestartOnExit(bool restart, ReadOnlySpan<string> arguments = default)` | Copies and validates literal arguments, then replaces the final request. |
| `public static bool IsRestartOnExitSet()` | Thread-safe flag read; false initially. |
| `public static string[] GetRestartOnExitArguments()` | Independent retained argument snapshot, initially empty. |

OS restart-on-exit configuration is a process-wide, desktop-only request with a copied literal argument list. SetRestartOnExit atomically replaces both values; IsRestartOnExitSet reads the flag and GetRestartOnExitArguments returns an independent array, including while disabled. Invalid Unicode, NUL or null elements fail before publication. A single normal managed process-shutdown handler captures the final request and uses CreateInstance. A standalone host must finish its loop cleanup and return; stopping a borrowed loop or returning from Engine.Run alone does not exit its host. The replacement process starts with disabled restart state. Failed native launch reports to standard error and preserves the original exit code; crashes and forced termination do not guarantee shutdown callbacks.

### SetRestartOnExit

Arguments replace the entire previous list. Omitting them launches the application with no application arguments. To preserve the original arguments, explicitly pass GetCommandLineArgs(). Disabling retains the supplied snapshot. Setter and getters may be called from worker threads. Once normal shutdown has captured the request, a setter throws InvalidOperationException. Non-desktop profiles throw PlatformNotSupportedException for this missing process service. ArgumentNullException identifies a null element, ArgumentException a NUL element, and EncoderFallbackException invalid Unicode; none changes the committed request.

### IsRestartOnExitSet and GetRestartOnExitArguments

Both read the retained OS service under its process lock. The flag query allocates no managed memory after warmup. Arguments are intentionally copied; changing the returned array does not change restart. The configured state belongs only to this process. CreateInstance handles both application executables and framework-dependent entry assemblies without shell interpretation.

```csharp
OS.SetRestartOnExit(true, OS.GetCommandLineArgs());
Environment.ExitCode = Engine.Run(window);
// Return from the standalone application entry point after the owned runtime ends.
```

The fragment assumes an authored root Window and a standalone desktop entry point. OSRestartTests launches independent dotnet/apphost children to verify literal empty/Unicode/quote/separator arguments, replacement/cancellation, new process identity, default state and original exit status. Its native profile verifies real GPU/compatibility pixels and runtime cleanup in both applications. Other desktop targets, editor launch behavior and abnormal termination are not verified.

A restart attempt clears its retained flag and arguments before subsequent managed shutdown handlers run. Shutdown capture rejects later setters. A controlled Linux apphost fixture removes only its copied executable and verifies actual launch-failure reporting without changing the original exit status.

The native host check covers both an explicit SceneTree.Quit and a queued native WM-close event. In either case the old host has completed Engine.Run cleanup before normal process shutdown launches the replacement.

CreateInstance resolves a framework-dependent entry DLL by assembly name in AppContext.BaseDirectory, verifies that the file exists, and launches with literal arguments. Application executables relaunch directly. The path no longer depends on Assembly.Location.


Runtime messages now use [diagnostic delivery](../components/diagnostics.md). Engine output flags affect its physical stream; typed logger callbacks retain delivery. Host Console writers retain ordinary C# semantics.

`AddLogger(Logger)`/`RemoveLogger(Logger)` retain registration identity. `LogMessage(string, bool)` and `LogError(string, LoggerErrorType, string, string, string, int)` provide typed message/error ingress with compiler caller metadata. Compose values with `string.Concat` or `string.Join` before sending; physical output appends a newline while message callbacks preserve the original text. Error and Warning classifications share the structured stderr path. See the [text diagnostics audit](../coverage/diagnostic-text.md) for exact composition and verification.

`LogRaw(string message)` writes stdout text without adding a newline. `LogRich(string message)` writes a line with [terminal markup](../components/diagnostics.md#raw-and-rich-stdout). Both send the original message to registered loggers.

`Crash(string message)` reports a fatal error and terminates the current process from the calling thread. It accepts empty text and throws `ArgumentNullException` for null. A fatal call bypasses exception unwinding and ordinary managed shutdown. See [fatal process termination](../components/diagnostics.md#fatal-process-termination).


## Keyboard names

| Declaration | Contract |
| --- | --- |
| `public static string GetKeycodeString(Key code)` | Formats the embedded modifier flags and a named key or Unicode scalar. None produces an empty string; invalid unnamed scalars produce the replacement character. |
| `public static Key FindKeycodeFromString(string text)` | Parses a case-insensitive named final key and recognized plus-separated modifier prefixes. Unknown final names contribute None; unknown prefixes are ignored. Null throws ArgumentNullException. |
| `public static bool IsKeycodeUnicode(int code)` | Classifies the exact unmodified key identity as character-capable. Keypad characters pass; designated editing/navigation/function/system keys do not. |

These operations require no display or renderer and permit independent caller threads.
Their names are stable platform vocabulary, independent of translation and current culture.
Control/Meta/Alt names follow the host platform. Logical CommandOrControl formatting
resolves to the platform modifier; parsing that displayed name returns the concrete modifier.
The parser does not trim input or infer unnamed Unicode characters. Unknown is a known
sentinel name and returns Key.Unknown. The character classifier is not Unicode scalar
validation, produced-text prediction or a keyboard-layout query; it does not remove modifiers.

[The input component](../components/input-runtime.md#keyboard-name-conversion) describes
splitting a parsed chord into a typed persisted action binding. KeyCodeNamesTests checks the
191 named key identities and classifier data, modifier edge cases, thread/culture independence
and 1024 warmed zero-caller-byte lookups. Fresh-process JIT/NativeAOT consumers verify saved
project settings, exact action matching and press/release without native initialization.

<a id="getkeycodestring"></a>
`public static string GetKeycodeString(Key code)` masks the key identity and modifier
fields, emits modifiers in canonical Control/Alt/Shift/Meta order, then the key name.
CommandOrControl resolves at its platform-specific position. A modifier-only value
formats only those modifiers. String construction is a cold UI operation.

<a id="findkeycodefromstring"></a>
`public static Key FindKeycodeFromString(string text)` combines known Shift/Control/Alt/Meta
prefixes and the final named key. Repeated modifiers collapse; `Ctrl+missing` retains
Control with no key, and a literal plus uses the named key `Plus`. Split the code and
modifier masks before populating an InputEventKey or InputBindingSettings.

<a id="iskeycodeunicode"></a>
`public static bool IsKeycodeUnicode(int code)` tests the supplied identity directly.
None, Unknown and otherwise unlisted integer identities return true; this permissive
classification does not establish valid text. Use actual text-input events for produced characters.

```csharp
Key chord = OS.FindKeycodeFromString("Ctrl+Shift+K");
string label = OS.GetKeycodeString(chord);
bool characterKey = OS.IsKeycodeUnicode((int)Key.K);
```

## Low-processor rendering properties

| Complete declaration | Contract |
| --- | --- |
| `public static bool LowProcessorUsageMode { get; set; }` | Initially false; change-driven owned-window drawing with continued processing and input. |
| `public static int LowProcessorUsageModeSleepUsec { get; set; }` | Initially 6900 microseconds; nonnegative additional wait, thread-safe. |
| `protected override IEnumerable<PropertyDescriptor> GetPropertyDescriptors()` | Inherited descriptors plus the two retained rendering-policy properties. |

## Property Descriptions

<a id="lowprocessorusagemode"></a>
### LowProcessorUsageMode

Process-wide, thread-safe policy. Engine.Run/RunAsync sample ProjectSettings.LowProcessorMode before scene readiness, then consume the current OS value each iteration. True skips automatic unchanged frames; process, physics and input continue. ForceDraw and movie capture still execute. Each new window startup reapplies project configuration.

<a id="lowprocessorusagemodesleepusec"></a>
### LowProcessorUsageModeSleepUsec

Nonnegative microsecond interval, initially 6900. Zero removes the extra wait; MaxFPS can still require waiting. A negative assignment throws ArgumentOutOfRangeException without changing the interval. The owned host continues pumping events during long waits. Manual AdvanceFrame and movie capture do not apply this delay; precision is host-dependent.

See [change reporting, producer coverage and verification](../components/low-processor-rendering.md).

## Blocking thread delays

| Declaration | Contract |
| --- | --- |
| `public static void DelayMSEC(int msec)` | Waits for at least the given number of milliseconds on the calling thread. |
| `public static void DelayUSEC(int usec)` | Waits for at least the given number of microseconds on the calling thread. |

Both accept nonnegative durations. Zero returns immediately. A negative value throws `ArgumentOutOfRangeException`. A managed interrupt during host sleep propagates as `ThreadInterruptedException`. Timing uses a monotonic clock and actual waits may be longer due to host scheduling. These operations can run before engine startup. Calling them on the scene owner pauses input and frame processing until the call returns. Use a `SceneTreeTimer` to delay scene work while frames continue. See [host timing](../components/host-platform.md#blocking-thread-delays).

## Frame-delta policy

| Complete declaration | Contract |
| --- | --- |
| `public static bool DeltaSmoothing { get; set; }` | Thread-safe ordinary owned-loop filter policy, initially true; initialized from effective project configuration before every window startup. |

### DeltaSmoothing

Changes the next measured sample in Engine.Run/RunAsync. Stable effective classical VSync is required; bypass retains history and raw fractional elapsed input. New runs reset estimator state. This nonstored typed service property has true as its revert default. Manual/batch explicit elapsed and fixed movie clocks do not sample it. FPS/Performance diagnostics retain raw measured time. See [host delta smoothing](../components/host-delta-smoothing.md) for confidence, pause, rate-change and platform boundaries.

## File save policy

`public static void SetUseFileAccessSaveAndSwap(bool enabled)`

Thread-safely selects staging for subsequent exact write-only FileAccess opens; false is the process default. Existing streams capture their selection. Flush persists staging, while Close/disposal publishes it. Mixed modes, pipes and independent transformed/configuration commits retain their contracts. See [file save and swap](../components/file-save-and-swap.md) for symlinks, permissions, temporary files, failures and recovery. This is blocking filesystem work.

## Thread identities and names

| Method | Behavior |
| --- | --- |
| `public static ulong GetMainThreadID()` | Reserved engine main identity, also available outside an active lifecycle. |
| `public static ulong GetThreadCallerID()` | Actual lifecycle owner's main identity, otherwise the caller's distinct ordinary identity. |
| `public static void SetThreadName(string name)` | Submits a native name for the caller; null/NUL and native rejection throw. |

These process-local IDs are opaque engine values and grant no access permission.
First use on a worker cannot choose the main owner. Manual and windowed Engine
startup/cleanup publish and retire the role, including failed initialization or
finalization. Native naming changes no managed Thread.Name and does not truncate
overlong UTF-8 input. Unsupported profiles fail explicitly. See the
[complete behavior and verification](../components/os-thread-identity.md).

## Verbose diagnostics

`OS.IsSTDOUTVerbose()` reports whether the current engine run or process arguments enable verbose output. `OS.LogVerbose(string message)` delivers a message to registered loggers and, when `Engine.PrintToSTDOUT` is enabled, to stdout. Null messages throw `ArgumentNullException`. See [verbose stdout](../components/diagnostics.md#verbose-stdout) for setting precedence and lifecycle.

## Host entropy

`OS.GetEntropy(int size)` returns the requested number of cryptographically secure bytes from the host runtime provider. Each positive request returns a caller-owned array. Zero returns an empty array. Negative sizes throw `ArgumentOutOfRangeException` and provider failures propagate. Calls can run concurrently before engine startup. [Host entropy](../components/host-platform.md#host-entropy)

## Host identity and feature queries

Sources: [OS.Host.cs](../../src/Core/OS/OS.Host.cs), [OS.HostIdentity.cs](../../src/Core/OS/OS.HostIdentity.cs), [OS.Features.cs](../../src/Core/OS/OS.Features.cs). All operations are static on the retained process service.

| Signature | Contract |
| --- | --- |
| `public static string GetName()` | Platform family; no renderer required. |
| `public static string GetDistributionName()` | Linux os-release NAME, Android ROM name or platform-family fallback. |
| `public static string GetVersion()` | Production version reported by the host. |
| `public static string GetVersionAlias()` | Windows, macOS and Android release branding with version or build. |
| `public static string GetModelName()` | Native device model or GenericDevice. |
| `public static int GetProcessorCount()` | Native logical CPU count; zero means unknown. |
| `public static string GetProcessorName()` | Cached CPU model from CPUID, Linux CPU metadata, the Windows ARM64 registry or macOS arm64 sysctl. |
| `public static string GetUniqueID()` | Derived identifier for Linux, Windows and Android. Stable across processes while the source stays the same. On Android API 23–25, apps of one user on the same device can share the result. On API 26 and later, the source is scoped to the app-signing key, user and device. An unavailable or invalid source yields an empty string. Hosts without an adapter throw `PlatformNotSupportedException`. See [installation and profile identity](../components/host-platform.md#installation-and-profile-identity). |
| `public static string GetLocale()` | Live host locale, independent of application Culture. |
| `public static string GetLocaleLanguage()` | Language component, retaining nonstandard system values. |
| `public static bool IsDebugBuild()` | Engine assembly's Debug configuration. |
| `public static bool IsSandboxed()` | Live Windows, Linux, macOS and Android application sandbox detection. |
| `public static bool HasFeature(string tagName)` | Shared host/custom tags and live movie/font/renderer observations. |

### GetName

Returns Windows, Linux, macOS, Android, iOS, tvOS or Web for supported platform families. An unrecognized managed profile supplies its OS description. This does not report the distribution or engine version.

### GetDistributionName

Reads bounded optional metadata once. Linux uses the exact NAME key, ignoring PRETTY_NAME and other keys containing that word. Missing/empty NAME falls back to GetName. Android selects the first recognized ROM property or falls back to Android.

### GetVersion

Linux selects the exact VERSION key rather than VERSION_ID; missing/empty metadata falls back to the native uname version field. Initial I/O may allocate. Windows uses major, minor and build. Apple targets use the product major, minor and patch. Android returns the ROM version or SDK/build. Web returns an empty string.

### GetVersionAlias

Returns the Windows product release and build, the macOS release name and product version, or the Android release, SDK and incremental build. Other targets reuse GetVersion.

### GetModelName

Returns the Windows firmware system product or board name, the Apple hardware identifier, or the Android product model. When unavailable, returns GenericDevice. See [version and device identity](../components/host-platform.md#os-version-and-device-model) for source and verification boundaries.

### GetProcessorCount

Returns the native host logical-core count, possibly zero. It is independent of cgroup/affinity recommendations for a game worker pool. No graphics device is opened.

### GetProcessorName

Caches the available CPUID brand string on supported x86/x64 processes, a model/Hardware field in bounded Linux CPU input, the [Windows ARM64 registry name](../components/host-platform.md#windows-arm64-processor-name), or `machdep.cpu.brand_string` in a native macOS arm64 process. An unavailable source, a wrongly typed Windows value or a malformed macOS response yields a cached empty string. The query works before engine startup and opens no window.

### GetLocale

Linux/FreeBSD read live LANG and strip its first encoding suffix. Absence returns en; C and empty/nonstandard system values remain host data. Other profiles read the first native preferred language/country entry and free its array. Calls serialize with OS environment edits. This cold query can allocate and does not change TranslationServer.Culture.

### GetLocaleLanguage

Returns the locale's language component before `_`, `-` or `@`, including three-letter identifiers. It does not perform catalog negotiation or invent a supported CultureInfo entry.

### IsDebugBuild

Observes the engine build symbol. A Release engine remains Release when its consumer is debugged or built in Debug. Host feature tags debug/release and template_debug/template_release use the same value.

### IsSandboxed

On Windows, this query returns whether the primary token of the current process identifies an AppContainer. It works before DisplayServer initialization and throws Win32Exception with the native error code if the token cannot be opened or queried.

On Linux, Flatpak/container-manager markers or the complete SNAP, SNAP_NAME and SNAP_REVISION environment identify application sandboxing. Each call reads the current markers and environment. Profiles without a native adapter throw PlatformNotSupportedException.

On macOS, the query reports whether `APP_SANDBOX_CONTAINER_ID` is present in the current process environment. It works before DisplayServer initialization. The marker is mutable and cannot establish permissions or detect other restrictions. See [native verification](../components/host-platform.md#application-sandbox).

On Android, the query runs before Activity or DisplayServer startup and requires no additional permissions. It returns true for a confirmed application UID from API 24, an isolated process from API 28, or an SDK Sandbox process from API 33. From API 29, the root and shell UIDs identify hosts outside the application sandbox and return false. API 23 and unconfirmed profiles throw PlatformNotSupportedException. See [Android process classification](../components/host-platform.md#application-sandbox).

### HasFeature

Null throws ArgumentNullException. Case-insensitive matching shares the existing typed project policy; unknown/empty/malformed names return false. Host/custom tags reuse the project registry. Movie reflects the current output lifecycle, system_fonts the available host provider, and native compression tags the current renderer snapshot. First font discovery is cold. Renderer queries create no device and expire at shutdown. Project default feature overrides retain their documented host/custom context; explicit supplied features remain a caller-owned selection context.

```csharp
int workers = Math.Max(1, OS.GetProcessorCount());
bool nativeBlocks = OS.HasFeature("s3tc");
string hostLanguage = OS.GetLocaleLanguage();
```

See [host query lifecycle and executable consumers](../components/host-platform.md) and [ADR0113](../decisions/host-platform.md#adr-0113). Linux JIT/AOT/native evidence does not establish detailed foreign adapters, native allocation, editor or human acceptance.

## Native host memory

`public static OSMemoryInfo GetMemoryInfo()` queries an independent immutable snapshot
without an Engine lifecycle or renderer, including from worker threads. Each signed
byte field is -1 when unavailable. See [OSMemoryInfo](OSMemoryInfo.md) and
[host memory](../components/host-memory.md) for platform-specific meanings and checks.

## Alert

`public static void Alert(string text, string title = "Alert!")` displays a blocking native acknowledgement message before startup, during a lifecycle or after shutdown. Empty strings are accepted; null/NUL values reject. The active Engine/display owner rules apply; otherwise use the host main thread. Native failure throws InvalidOperationException. A main window is supplied as an optional native parent when available. This does not create engine/display/renderer services. [Native modal alerts](../components/native-alerts.md) owns presentation, lifetime and verification limits.

## OpenWithProgram

`public static void OpenWithProgram(string programPath, ReadOnlySpan<string> paths)`

Launches a chosen desktop application with literal ordered host file/directory paths. Ordinary executable children are independent; macOS .app requests use the system open launcher. Empty arrays launch without arguments. Complete input validation precedes creation; launch failures throw. Virtual executable paths resolve through ProjectSettings, while file arguments are unchanged. Success confirms launch acceptance. See [specified application launch](../components/processes.md#specified-application-launch) for ownership, platform and verification limits.

## MIDI inputs

`OpenMIDIInputs()`, `GetConnectedMIDIInputs() -> string[]` and `CloseMIDIInputs()` operate an explicit retained input session. Desktop Linux uses ALSA Sequencer, Windows uses WinMM, and macOS 11 or later uses CoreMIDI with MIDI 1. Open and close are repeat-safe. The names array is a copy indexed by event `Device`. A successful acquisition may have zero sources. [MIDI input](../components/midi-input.md) owns the lifecycle, exceptions, thread/delivery contract, executable evidence and platform limits.

Windows trash executes source, managed-package and NativeAOT native recovery/restore, caller apartment, concurrency, data-safety and managed browser confirmation/failure checks. Other target and native-heap gates remain open; see [the owning component](../components/windows-trash.md).

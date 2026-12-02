# Project settings component

Last updated: 2026-12-01

The [verbose stdout setting](diagnostics.md#verbose-stdout) uses the ordinary typed setting and feature override flow. Engine startup samples it for each lifecycle. The [frame-rate settings](engine-runtime.md#frame-rate-settings) use the same flow for window pacing and rate diagnostics.

The permanent nonbasic `MainLoopType` string selects the scene host or a registered custom loop for [configured project startup](engine-runtime.md#project-main-scene). Its default is `SceneTree`, and every independent registry supports the same validation, persistence and feature overrides.

The permanent nonbasic `DebugRedrawColor` and `DebugRedrawTime` keys supply the startup values of the [canvas redraw diagnostic](canvas-rendering.md#canvas-redraw-diagnostic), including in independent registries and feature overrides.

## Scope

The built-in NodeNameNumberSeparator now drives [readable node collision names](scene-hierarchy.md#child-name-collisions), with zero default, validated 0–3 values, live feature overrides and independent-registry file persistence. Existing names remain unchanged until a naming operation resolves a collision.

Custom model definitions can carry compiled `JsonTypeInfo<T>` through the four-argument [`ProjectSetting<T>` constructor](../classes/ProjectSetting.Generic.md#constructor-metadata). Defaults, validation, registered base values and feature overrides reuse that compact schema. Trimmed/AOT applications do not discover arbitrary models through reflection; ordinary reflection-enabled hosts retain the existing path. [Contract checks](../../tests/Portability/ContractChecks.cs) verify both override paths and validation rollback.

Process-wide service operations and events use static access to retained objects under [ADR 0095](../decisions/singleton-services.md#adr-0095). Native availability remains explicit through DisplayServer.IsAvailable and RenderingServer.IsAvailable. Independent project registries use ProjectSettingsRegistry; static ProjectSettings operations address only the runtime registry.

This Core component provides the process-wide typed settings registry, isolated registries, defaults/validation/revert metadata, feature overrides, unsaved/change-notification tracking, project persistence, project discovery, and directory-backed `res://`/`user://` resolution.

## Owned types

| Type | Role |
| --- | --- |
| [`ProjectSetting<T>`](../classes/ProjectSetting.Generic.md) | Immutable typed name/default/validator identity |
| [`ProjectSettings`](../classes/ProjectSettings.md) | Registry, metadata, override, persistence, event, and virtual-path owner |
| [`ProjectSettingsRegistry`](../classes/ProjectSettingsRegistry.md) | Independent disposable registry and shared state implementation |

The input action records are defined by the [Input runtime](input-runtime.md); this component registers six typed defaults and provides the internal typed group snapshot used by explicit `InputMap` reload. Two locale-selection settings, one localized-resource map and nine pseudolocalization settings have executable consumers in [Localization](localization.md). Both types are implemented in [`src/Core/Config/ProjectSettings.cs`](../../src/Core/Config/ProjectSettings.cs).

`DefaultScrollDeadzone` registers `gui/common/default_scroll_deadzone` as a signed integer defaulting to zero. Each new [ScrollContainer](../classes/ScrollContainer.md) samples its active feature override once during construction; an existing container keeps its own writable `ScrollDeadzone` value.

`InputUISelect`, `InputUIPageUp`, `InputUIPageDown` and `InputUIMenu` permanently register typed action defaults for list selection, paging and menu activation. `IncrementalSearchMaxIntervalMsec` registers `gui/timers/incremental_search_max_interval_msec` with a nonnegative 2000 ms default; [ItemList](../classes/ItemList.md) reads its active feature override for each typed-character search.

`DefaultGUIDragThreshold` registers `gui/common/drag_threshold` as a signed integer defaulting to ten. A new [Viewport](../classes/Viewport.md) samples its active feature override once; changing a project's setting later does not rewrite a viewport's writable `GUIDragThreshold`.

## Runtime flow

The [Windows system menu shortcut](window-runtime.md#windows-system-menu) samples its effective typed setting at window startup.

The [project boot splash](boot-images.md#project-startup-splash) consumes six typed settings at native project startup.

`ApplicationIcon` and `WindowsNativeIcon` follow the normal typed startup and feature-override path and accept mounted project files. [Application image icons](window-runtime.md#application-image-icons) · [Windows native icons](window-runtime.md#windows-native-icons)

1. The component creates built-in application, timing, rendering, six GUI-focus input, two locale and nine pseudolocalization definitions and registers them in each registry.
2. Domains register additional `ProjectSetting<T>` definitions. A definition immediately claims and validates compatible values that may already exist in the loaded document.
3. Typed writes snapshot through the configuration serializer, validate, commit under the registry lock, mark the base name unsaved, increment `Version`, and queue one change notification.
4. Typed reads choose base/default or the first active feature override, then return a scalar cache or independent mutable snapshot.
5. Engine flushes the process registry after a successful process callback. Independent registries flush explicitly.
6. Loads build and validate a complete temporary document before replacement. Saves omit redundant base values and apply metadata order to a candidate document. A failed write leaves the live document and its tracking intact.
7. Virtual paths resolve lexically against immutable snapshots of the current project/user roots; `DirAccess` can capture both roots under one lock for a two-path operation.

## Base values and notification batches

A definition claims its exact ordinal name and uses its immutable default as the first initial value. Registration validates preloaded base and feature values before assigning order or publishing the definition. A validator may inspect the registry. The registry rejects reentrant mutations during registration. Changing the initial value preserves the observable base, making the previous value explicit when needed. Reset removes explicit base storage and retains overrides. Unregister removes a custom definition and both forms of storage.

Both changed-name queries inspect pending and in-flight names under the same lock. The list is an immutable ordinally sorted snapshot with duplicates removed. Prefix matching is ordinal. An empty prefix checks for any changed name. Flush delivers one batch outside the lock. Edits made during delivery remain queued, including another edit to a name in flight. Callback exceptions consume the in-flight batch and propagate. A flush during delivery returns false. Saves and notification delivery track separate state.

Run the public registry and Engine frame checks with `ELECTRON2D_TEST_PROJECT_SETTINGS=1` in the Release test runner.

## Metadata and persistence

`GetOrder`, `SetOrder`, `SetAsBasic`, `SetAsInternal` and `SetRestartIfChanged` require the exact registered definition. Order accepts the full signed integer range; ties use ordinal names. Internal entries remain readable and persist normally but are omitted from ordinary name discovery and property descriptors. Basic and restart flags are host metadata; they do not change value validation or restart the host.

Use [`AddPropertyInfo`](../classes/ProjectSettingsRegistry.md#member-c90d141bb7ea) with the exact registered definition to set or replace its advisory `PropertyHint` and text. New descriptors in `GetPropertyList()` expose the pair as `Hint` and `HintString`. The hint leaves the setting's type and validation intact. Hidden settings remain absent from the list and show their updated hint when made visible. Call `AddPropertyInfo(setting, PropertyHint.None)` to reset the hint and text.

An actual metadata change synchronously publishes `PropertyListChanged` after committing the update and releasing the registry lock. Repeated values are silent. A callback can inspect or edit committed metadata. Its exception propagates without rollback. Metadata belongs to the registry, stays in memory across value loads, and leaves the value version, unsaved-value tracking, and `SettingsChanged` batch intact.

`Save` and `SaveCustom` share the ConfigFile text writer: known settings are grouped by section in order/name order, each base followed by overrides in stored precedence order. Unknown keys follow known keys within each section, retaining their relative order; unknown sections retain their relative order after known sections. Base values equal to the current initial value are omitted; overrides are retained even when equal to an initial value. The receiver supplies its own definitions and initial values on reload. This is the accepted typed text format, irrespective of destination extension.

The destination directory must exist. A same-directory temporary file is flushed and moved over the destination; failures preserve the live document, dirty names, pending notifications and previous destination bytes, with best-effort temporary cleanup. A successful custom save also clears dirty tracking; neither save delivers notifications. Physical, `res://` and `user://` paths use the registry's resolver.

[`ProjectSettingsMetadataTests`](../../tests/Electron2D.Tests/ProjectSettingsMetadataTests.cs) and the existing registry/persistence checks cover this public contract on Windows x64 CLR. Locked-destination replacement is a Windows-specific failure control. Other target filesystems and runtime profiles remain unverified.

## Automatic override files

Call `ProjectSettings.Load()` after configuring the project and user roots and before starting the project. `ProjectSettingsRegistry.Load()` applies the same policy against that registry's roots. The loader builds a candidate from `project.e2d`, then reads `res://override.cfg`, then the file named by `ProjectSettingsOverride`. The last file has precedence for matching keys. The configured path is selected once from the first two layers, including the first active feature override. A relative name resolves beneath the project root. Absolute paths, `res://`, `user://` and registered UIDs use the existing path resolver. Automatic resource paths in the process registry see mounted files. Independent registries use their own directory roots.

The effective `DisableProjectSettingsOverride` in the main document skips both layers. The conventional layer can also disable the configured layer. An empty path or missing optional file leaves earlier settings in effect. Project files, overrides and `LoadCustom` use [ConfigFile](../classes/ConfigFile.md) with strict UTF-8 and an optional UTF-8 BOM. An unreadable or invalid layer fails the load and preserves the existing settings and pending changes. The typed document loader keeps the final validation and commit atomic. Explicit `LoadCustom` is available independently of the automatic policy.

The registry fixture covers layer precedence, feature selection, rollback, missing files, lexical path checks and a packed override. The Windows project host fixture observes the scene and its pixels selected by a configured `user://` file.

## User-data directory

`ProjectSettings.ConfigurePaths(projectRoot)` and the single-path registry constructor select the automatic `user://` root. Use the two-path constructor or overload to give the host's root precedence. Before loading, the automatic root uses the project's folder name beneath the Electron2D directory in local application data. A successful `Load()` uses the effective application name there. An empty application name keeps the folder-name fallback.

Set `UseCustomUserDir` to place the directory under the platform's user data location. On Windows, macOS and desktop Linux this is `OS.GetDataDir()`. Other hosts use the existing local application-data fallback. `CustomUserDirName` can name nested directories and defaults to the application name, with the same folder-name fallback. Separators, unsafe characters, parent components, trailing periods and reserved names are normalized before joining the platform root.

A configured `user://` override is resolved once against the root selected from the main document and conventional override. The final merged document can choose a different root. Changes to settings are applied at the next successful project load. A failed load preserves both the previous document and root. Resolving the path creates no directories or files. `OS.GetUserDataDir()`, new `FileAccess` operations and new `DirAccess` handles see the selected root. An existing directory handle keeps its original root.

### Web user storage

On Web, the automatic roots use `/electron2d-user` as the local data directory. The Web package supplies `electron2d-userfs.js`. After the .NET runtime is created, the host awaits `restoreUserFileSystem(runtime)` before starting managed code. The helper restores the IndexedDB-backed filesystem into that directory. This makes saved files available to the first `FileAccess` call, including reads during project configuration. An explicitly configured root outside that directory keeps its ordinary filesystem behavior.

Web changes synchronize asynchronously. The helper returns an asynchronous checkpoint function when storage is available. A host can await it after closing its file handles when it needs confirmation before closing the application. Committed data can be restored in the same origin and browser storage partition, subject to browser eviction and site-data clearing. The mount is intended for one active writer per origin. If IndexedDB cannot be opened or restored, the application starts with writable temporary storage. If a later synchronization fails, the current files remain accessible in memory and `OS.IsUserFSPersistent()` reports `false`. On native hosts, `user://` uses the configured host filesystem.

## Dependencies

The root renderer samples `RenderingMethod`, `RenderingFallback` and `DefaultClearColor` from the process registry during Engine.Run startup. Their feature overrides use the same typed lookup as other settings. They do not switch an active backend or continuously update its clear color. GPU canvas sampler creation uses `UseNearestMIPMapFilter` sampled at backend startup; newly constructed viewports read `AnisotropicFilteringLevel` (default 4×). New Windows also read SnapTransformsToPixel and SnapVerticesToPixel at construction; explicit window configuration then takes precedence. These reads apply active feature overrides and do not reconfigure existing consumers when the project setting changes. [ProjectSettings](../classes/ProjectSettings.md) documents keys, defaults and validation; [canvas rendering](canvas-rendering.md) documents startup fallback and runtime controls.

- Core `ElectronObject`, typed `PropertyDescriptor`, `ConfigFile`, `Engine`, `FileAccess`, and `DirAccess` integration.
- .NET path, filesystem, runtime-platform, architecture, collection, and synchronization primitives.
- No SDL, renderer, input, audio, collision physics, scripting, resource pack, asset loader, networking, or editor dependency.

## Invariants

- Public values remain generic and exact-definition keyed; no universal value API exists.
- Names are ordinal and case-sensitive; feature tags are normalized and case-insensitive.
- Built-in definitions cannot be removed; the process registry cannot be disposed.
- Failed serialization, validation, parse, file read, or re-entrant load mutation cannot partially replace registry state; user validators must be deterministic, thread-safe, and free of registry mutations.
- A registered base value equal to its current initial value is implicit and omitted from persistence; feature overrides remain explicit.
- Save failure does not clear unsaved-value tracking; main load/path reset/successful save establishes a clean persistence boundary, while custom merge preserves unsaved names that predated it.
- Notification batches are independent of persistence state. One flush exposes and then clears at most one batch; handler-created changes wait for a later flush.
- Unknown persisted entries survive until a domain registers a matching typed definition.
- Virtual paths reject lexical escape but do not claim symbolic-link sandboxing.
- No disk or serializer path is considered real-time safe; warmed Engine scalar reads remain allocation-free.

## Current implementation status

Implemented and covered by the executable harness. The process singleton is registered in Engine; Engine timing properties read active project-setting overrides and write their typed base definitions. Two locale-selection settings, one localized-resource map and nine pseudolocalization settings are sampled at Engine startup and their eight transform options can be reapplied by TranslationServer during a run; the enabled switch remains a runtime choice until the next startup. Built-in features include build configuration, managed runtime, current OS when recognized, and process architecture. Custom features are runtime-managed.

The typed `physics/common/physics_interpolation` setting defaults false and initializes each new SceneTree. An active tree retains its own flag when the setting changes; callers can set `SceneTree.PhysicsInterpolation` immediately. Its renderer integration affects displayed 2D transforms and camera scroll without changing logical values.

Four typed `physics/2d/default_*` settings supply the new physics world's gravity strength (980), unnormalized direction (0, 1), linear damping (0.1/s) and angular damping (1/s). The world samples feature overrides when its first body or area attaches; existing worlds retain those values after later setting changes. The [physics bodies component](physics-bodies.md) owns their fixed-step use. Finite values are required; signed strength and damping are accepted.

## Exclusions and deferred integration

- [Global script-class discovery](scripting.md#global-class-discovery) uses the registered compiled C# catalog.
- Resource pack loading and ZIP-backed `res://` use the existing file-access/resource-pack layer; locale selection shares that input route. Import/editor metadata remains separate.
- Editor-specific hints, override layers, hidden-prefix UI, and settings dialogs require an editor.
- Rendering registers backend selection, startup fallback, clear color and the implemented canvas mip/anisotropy defaults with its executable canvas integration. Four 2D physics world defaults are implemented; remaining settings enter with their owning input, audio, networking, physics or other domain capabilities. Three-dimensional settings will never be added.
- Symbolic-link resolution and hostile-filesystem confinement are outside the current lexical resolver contract.

## Verification

`tests/Electron2D.Tests/Program.cs` verifies registration, values, snapshots, validation, metadata, feature selection, changes/events, persistence/ordering, virtual paths, root-pair consumption by directory operations, failures, concurrency, disposal, and Engine integration. `LocalizationProjectSettingsTests` verifies typed locale and pseudolocalization defaults, project-file round trip, startup sampling, and reload; `WindowRuntimeTests` checks native startup sampling with the SDL dummy driver. `CanvasSamplingTests` checks the sampling keys and viewport construction; `PhysicsInterpolationTests` checks tree construction sampling and runtime changes, with native pixels in [canvas rendering](canvas-rendering.md#physics-interpolation). [PhysicsAreaFieldTests](../../tests/Electron2D.Tests/PhysicsAreaFieldTests.cs) checks 2D physics default identities and new-world sampling. Temporary directory-backed projects are used; resource packs, editor UI and crash-time filesystem behavior remain untested.

## Decisions

- [0019: Typed project settings and virtual paths](../decisions/core-data-io.md#adr-0019)
- [0018: Typed configuration files](../decisions/core-data-io.md#adr-0018)
- [0016: Process-wide Engine runtime](../decisions/core-object-runtime.md#adr-0016)
- [0001: Typed C# without Variant](../decisions/product.md#adr-0001)

DebugPathsColor defines debug/shapes/paths/geometry_color, defaults to finite Color(0.1, 1, 0.7, 0.4), and is registered as a built-in nonbasic setting. SceneTree samples active feature overrides at construction. Path debug drawing consumes this color through existing canvas commands; later setting changes affect later trees. SceneDiagnosticsTests checks nonfinite rejection without mutation; native PathRenderingTests verifies construction-time capture and actual pixels.

## Canvas render time

[Canvas animation intervals](canvas-rendering.md#animation-intervals-and-rectangles) use captured scaled process steps and a live typed rollover setting; ordered transform state is replayed alongside retained geometry. The clock is per Engine.Run and also supplies the optional GPU fragment [TIME built-in](shader-materials.md#render-time).

[Code authoring](code-authoring.md) adds seven typed registered input settings for completion query/accept/replace, indentation and blank/above newlines; base newline also accepts Shift variants. Registries preserve these permanent built-in definitions and InputMap executes their bindings.

The permanent `ProjectSettings.RootNodeLayoutDirection` integer selector accepts only 0 application locale, 1 LTR, 2 RTL and 3 system UI locale (default 0). `ForceRightToLeftLayoutDirection` is a permanent boolean, default false. Both support save/load and feature overrides and are sampled independently for each SceneTree before entry. Explicit node LTR/RTL choices override forced policy; other modes are forced RTL when enabled. Global project edits affect subsequent trees, while detached nodes read current settings. [ProjectLayoutDirectionTests](../../tests/Electron2D.Tests/ProjectLayoutDirectionTests.cs) and native [ProjectLayoutDirectionNativeTests](../../tests/Electron2D.Tests/ProjectLayoutDirectionNativeTests.cs) verify the executable profile.

## Physics implementation defaults

`Physics2DEngine` registers physics/2d/physics_engine as nonempty exact text, default DEFAULT. `Physics2DAllowCPUFallback` registers physics/2d/allow_cpu_fallback as a boolean, default false. Both persist base/feature values; a provider name may be loaded before registration. Implicit scene worlds capture active-feature values before lazy startup; explicit and caller parameterless creation keep their choices. [The selection contract](physics-backends.md#project-physics-selection) defines priority, reset/expiration and startup-only fallback with actual motion, no-device and rendered evidence.

## WebP codec settings

The built-in `ProjectSettings.WebPCompressionMethod` and `WebPLosslessCompressionFactor` definitions default to 2 and 25, with ranges 0–6 and finite 0–100. Every independent registry registers them too. They control executable cold image saving and support ordinary typed persistence and feature overrides. See [WebP saving](../components/image-webp.md). The [GZIP and zlib levels](file-access.md#compression-levels) use the same typed persistence and feature overrides for file, buffer and archive compression.

Registered `shader_globals/name` definitions use [GlobalShaderParameterSettings<T>](../classes/GlobalShaderParameterSettings.Generic.md) with exact numeric carriers, copied matrices or image-path strings. Rendering-session preparation samples active features before scene Ready and owns loaded images through shutdown; later setting edits apply to the next session. Headless configuration authoring remains independent of a renderer. See [project global behavior](global-shader-parameters.md#project-authored-globals).

## Localized resource files

The permanent LocaleResourceRemaps definition stores up to 4096 immutable source/locale/target records in a copied array. Feature overrides and project persistence use compiled JSON metadata, including strict NativeAOT. Edits affect subsequent loads and translation refresh; they do not perform file I/O in settings setters. See [localized resources](localized-resources.md).

## Host platform integration

OS and registries share the built-in host/build/architecture/device vocabulary. Parent architecture tags such as x86 and arm, pointer bitness, template build configuration and supported thread profile now select real typed overrides. Custom tags remain runtime-managed; saving stores override values rather than activation. Dynamic service feature observations belong to OS.HasFeature and explicit caller selection contexts.

## Accessibility application policy

The registered typed `ProjectSetting<AccessibilitySupport> ProjectSettings.AccessibilitySupport` uses `accessibility/general/accessibility_support` and defaults to Auto. Independent registries retain the same built-in identity and validation. Auto/Always/Disabled are sampled per display lifetime by [native accessibility](accessibility.md); changes apply at reopening. The policy never changes global desktop preferences. The permanent nonbasic AccessibilityDriver (atspi/dummy) and positive AccessibilityUpdatesPerSecond (default 60) preferences now control real bridge selection and automatic scene publication. Both retain feature overrides, stored values and restart-required metadata. See [native scheduling](accessibility.md#native-driver-and-scene-scheduling) for capture times, coalescing and immediate native requests.

## Path conversion

`GlobalizePath` normalizes `res://`, `user://`, registered `uid://` and ordinary native paths without accessing files. Relative ordinary paths use the process working directory. Virtual suffixes accept both separators and dot segments while rejecting absolute suffixes and lexical escape. `LocalizePath` normalizes physical/res/user paths using one root pair and chooses the deeper containing root; outside paths stay absolute. Coincident roots are rejected when configured. Results use forward slashes for virtual paths. Localization rejects UID tokens; resolve them explicitly with `ResourceUID.EnsurePath` first. Null/empty, unknown schemes and disposed registries throw the documented exceptions. Conversion creates no directories or settings changes and provides no symbolic-link race protection.

`ProjectPathTests` exercises static and independent registries, missing paths, nested roots in both directions, rejected coincident roots, separators, dot segments, sibling prefixes, UID globalization and localization refusal, failures, disposal and concurrent root replacement. Platform qualification remains bounded to the host actually run. See [ADR 0019](../decisions/core-data-io.md#adr-0019) for the reference adaptations.
## Feature query verification

The two queries share stored-order selection and independent typed snapshots. Explicit features replace active tags, including an empty set. With no stored match, `FlushSTDOUTOnPrint` uses `true` for `debug` before considering base/initial values. Queries do not roll back side effects performed by a caller-supplied enumerator. See the [query contract](../classes/ProjectSettingsRegistry.md#feature-query-contract) and `ProjectFeatureQueryTests` for selection, persistence, failure and concurrency checks and Engine timing consumption. Windows CLR is verified; NativeAOT and other hosts remain unverified by this matrix.

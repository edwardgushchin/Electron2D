# ProjectSettings

TextDriver selects a registered exact text-implementation name at engine startup; empty preserves application selection. It is a permanent nonbasic restart setting with ordinary feature overrides. See [concrete text profiles](../components/text-server.md#concrete-implementation-profiles).

[HDROutputRequested](../components/native-hdr-output.md) is the typed false-by-default
`display/window/hdr/request_hdr_output` selector. Engine startup applies its
effective feature override only to an unassigned root Window before native
creation. Explicit scene authoring wins; independent SubViewports retain their
own HDR canvas policy.

Last updated: 2026-12-01

MovieWriterMixRate is ProjectSetting<int> for editor/movie_writer/mix_rate (48000 Hz, 1000..200000); MovieWriterSpeakerMode is ProjectSetting<AudioServer.SpeakerMode> for editor/movie_writer/speaker_mode (Stereo). MovieWriterVideoQuality is ProjectSetting<float> for editor/movie_writer/video_quality (0.75, finite 0..1); MovieWriterAudioBitDepth is ProjectSetting<int> for editor/movie_writer/audio_bit_depth (16, accepts 16 or 32). These are registered nonbasic settings, support feature overrides and are sampled by the built-in recording handler. See [movie writing](../components/movie-writing.md).

**Inherits:** [ProjectSettingsRegistry](ProjectSettingsRegistry.md)

**Inherited By:** —

- **Source:** [`src/Core/Config/ProjectSettings.cs`](../../src/Core/Config/ProjectSettings.cs)
- **Namespace:** `Electron2D`
- **Declaration:** `public sealed partial class ProjectSettings : ProjectSettingsRegistry`

> Stores globally accessible, strongly typed project settings and resolves project virtual paths.

Public static declarations are in [`ProjectSettings.API.cs`](../../src/Core/Config/ProjectSettings.API.cs).


`MainScene` supplies the packed-scene path or resource UID for [configured project startup](../components/engine-runtime.md#project-main-scene). The default is empty.

`public static ProjectSetting<string> MainLoopType { get; }` is the permanent nonbasic selector `application/run/main_loop_type`. `SceneTree` is the default, and an empty string selects the same host. A custom value names an extension class identity or an exact compiled C# global class with a registered default factory. Register a typed startup factory with Engine.RegisterMainLoop for source-free trimmed and NativeAOT builds. Whitespace-only names and control characters are invalid. Configured project runs sample the effective value once after reservation.

`MaxFPS` sets the initial window cadence cap, `FrameDelayMsec` adds a fixed delay after each continuing real-time window frame, and `PrintFPS` enables periodic rate diagnostics. These typed startup settings accept feature overrides. [PrintGPUProfile](../components/gpu-timestamps.md#window-frame-profiling) enables periodic frame and stage timings on Vulkan and Direct3D 12 window renderers with native timestamp support.

`GZIPCompressionLevel` and `ZLibCompressionLevel` control exact compression levels for new encodes. The default is -1 (the codec default), and 0 through 9 are valid explicit levels. `ZstandardCompressionLevel`, `ZstandardLongDistanceMatching` and `ZstandardWindowLogSize` select the native Zstandard file and buffer codec policy. See [compression levels](../components/file-access.md#compression-levels). See [frame-rate settings](../components/engine-runtime.md#frame-rate-settings).

`DisableSTDOUT`, `DisableSTDERR`, `FlushSTDOUTOnPrint` and `PrintHeader` configure [startup output](../components/diagnostics.md#startup-output-policy).

`public static ProjectSetting<Color> DebugRedrawColor { get; }` and `public static ProjectSetting<double> DebugRedrawTime { get; }` set the initial color and duration in seconds of [canvas redraw highlights](../components/canvas-rendering.md#canvas-redraw-diagnostic). The renderer samples active feature overrides at startup. Defaults are RGBA (1, 0.2, 0.2, 0.5) and one second. Colors must be finite. Duration must be finite and nonnegative. The overlay also fades on viewports that retain scene pixels between frames.

`VerboseSTDOUT` is the false-by-default typed setting `debug/settings/stdout/verbose_stdout`. Startup samples its active feature override. See [verbose diagnostics](../components/diagnostics.md#verbose-stdout).

## MeshLODThreshold

`ProjectSettings.MeshLODThreshold` registers the float setting
`rendering/mesh_lod/lod_change/threshold_pixels` with default one and finite
nonnegative validation. An unassigned root window samples the effective
value at startup. Zero selects base geometry. See [authored mesh LOD](../components/meshes.md#authored-lod-indices-and-scale-selection).

## TextureMIPMapBias

`public static ProjectSetting<float> TextureMIPMapBias { get; }` registers `rendering/textures/default_filters/texture_mipmap_bias`, default zero, with finite-value validation and feature overrides. An unassigned root window samples it when Engine.Run starts; explicit window policy and existing viewports retain their state. See [viewport sampler integration](../components/viewport-mipmap-bias.md).

## HDR screen debanding

`public static ProjectSetting<bool> UseDebanding { get; }` names `rendering/anti_aliasing/quality/use_debanding`, default false. Engine startup reads the active feature override for an unassigned root Window. An explicit `Viewport.UseDebanding` assignment wins. Changes to the project setting affect the next startup; live changes use the viewport or RenderingServer method. Typed project files preserve base and feature values across processes.

The GPU effect requires root HDR output to affect 2D pixels; offscreen/SDR images and movie capture retain their original values. Compatibility rejects enabled debanding explicitly. See [HDR screen debanding](../components/hdr-canvas.md#screen-debanding).

## Text LCD layout

`ProjectSettings.LCDSubpixelLayout` is a built-in `ProjectSetting<FontLCDSubpixelLayout>` for `gui/theme/lcd_subpixel_layout`, default HorizontalRGB. None through VerticalBGR are selectable; Max and undefined values reject. The text owner captures the value before first native font use. Live assignments persist a restart-required preference. See [raster and consumer contract](../components/text.md#native-font-antialiasing-and-lcd-layout).

## Root canvas HDR

`public static ProjectSetting<bool> HDR2D { get; }` names `rendering/viewport/hdr_2d`, default false. Active feature overrides select linear half-float rendering for an unassigned root at startup. Explicit Window.UseHDR2D assignments take precedence and SubViewport targets keep their authored selection. Compatibility rejects true. Stored project files preserve base and feature values; [HDR canvas](../components/hdr-canvas.md) describes actual rendering, readback and output transfer.

## Root canvas antialiasing

`ProjectSettings.FrameQueueSize` accepts one through three frames and defaults
to two. The GPU renderer samples `rendering/rendering_device/vsync/frame_queue_size`
and its feature overrides at startup. See [the GPU frame queue](../components/canvas-rendering.md#gpu-frame-queue).

`ProjectSettings.ScreenSpaceAA` registers the typed
`rendering/anti_aliasing/quality/screen_space_aa` setting. Disabled is the default.
Engine startup samples feature overrides for the unassigned root. FXAA and SMAA
require GPU rendering. FXAA also uses the canvas mipmap-bias adapter. See [screen-space antialiasing](../components/canvas-rendering.md#screen-space-antialiasing).

`ProjectSettings.MSAA2D` is a typed `ProjectSetting<Viewport.MSAA>` for `rendering/anti_aliasing/quality/msaa_2d`. Disabled is the default; Max and undefined values reject. Engine startup reads active feature overrides for an unconfigured root window. Explicit window and offscreen viewport selections remain independent. Enabled values require GPU support for the selected byte/half-float format and requested sample count; compatibility fails explicitly. See [canvas MSAA](../components/canvas-rendering.md#canvas-multisample-antialiasing).


## Navigation topology defaults

| Setting | Project key | Default |
| --- | --- | --- |
| `ProjectSetting<float> NavigationDefaultCellSize` | `navigation/2d/default_cell_size` | 1 |
| `ProjectSetting<float> NavigationDefaultEdgeConnectionMargin` | `navigation/2d/default_edge_connection_margin` | 1 |
| `ProjectSetting<float> NavigationDefaultLinkConnectionRadius` | `navigation/2d/default_link_connection_radius` | 4 |
| `ProjectSetting<float> NavigationMergeRasterizerCellScale` | `navigation/2d/merge_rasterizer_cell_scale` | 1 |
| `ProjectSetting<bool> NavigationUseEdgeConnections` | `navigation/2d/use_edge_connections` | true |

These built-in descriptors support project files and feature overrides. A world captures the effective values when its map is first allocated. See [map initialization and effective bounds](../components/navigation-maps.md#project-topology-defaults).

## Project window geometry

| Descriptor | Key under `display/window/` | Default |
| --- | --- | --- |
| `ProjectSetting<int> ViewportWidth` | `size/viewport_width` | 1152 |
| `ProjectSetting<int> ViewportHeight` | `size/viewport_height` | 648 |
| `ProjectSetting<int> WindowWidthOverride` | `size/window_width_override` | 0 |
| `ProjectSetting<int> WindowHeightOverride` | `size/window_height_override` | 0 |
| `ProjectSetting<ContentScaleMode> WindowStretchMode` | `stretch/mode` | Disabled |
| `ProjectSetting<ContentScaleAspect> WindowStretchAspect` | `stretch/aspect` | Keep |
| `ProjectSetting<float> WindowStretchScale` | `stretch/scale` | 1 |
| `ProjectSetting<ContentScaleStretch> WindowStretchScaleMode` | `stretch/scale_mode` | Fractional |

Viewport dimensions and scale must be positive, scale must be finite, override axes must be nonnegative, and the typed modes reject undefined values. See [project startup geometry](../components/window-runtime.md#project-startup-geometry) for feature precedence and observed client sizing.

## Project window placement

`WindowInitialMode` (`display/window/size/mode`) defaults to Windowed. `WindowInitialPositionType` (`display/window/size/initial_position_type`) defaults to CenterPrimaryScreen. Both use the existing window enums and reject undefined values. `WindowInitialPosition` (`display/window/size/initial_position`) defaults to zero and allows signed desktop coordinates. `WindowInitialScreen` (`display/window/size/initial_screen`) defaults to zero and requires a nonnegative index. See [project startup placement](../components/window-runtime.md#project-startup-placement).

## Project window flags

`WindowResizable` defaults to true. `WindowBorderless`, `WindowAlwaysOnTop`, `WindowNoFocus` and `WindowSharpCorners` default to false. These bool descriptors register the corresponding `display/window/size/` keys. See [project startup window flags](../components/window-runtime.md#project-startup-window-flags) for native application and platform limits.

### Caption buttons

`WindowMinimizeDisabled` and `WindowMaximizeDisabled` are bool settings under `display/window/size/`. Both default to false. The effective settings apply to the Windows and X11 project root before scene entry. Explicit window flags, including packed false values, take precedence. See [native caption buttons](../components/window-runtime.md#native-caption-buttons).

## Project window VSync

`ProjectSetting<DisplayServer.VSyncMode> WindowVSyncMode` (`display/window/vsync/vsync_mode`) defaults to Enabled and rejects undefined values. Configured project runs sample the effective feature value before renderer creation. See [startup VSync and override precedence](../components/window-runtime.md#project-startup-vsync).

## Project screen wakefulness

`ProjectSetting<bool> KeepScreenOn` (`display/window/energy_saving/keep_screen_on`) defaults to true. Configured windowed startup applies its effective feature value. False permits normal system blanking. Live changes use DisplayServer.ScreenSetKeepOn. See [project screen wakefulness](../components/window-runtime.md#project-screen-wakefulness).

## Project window transparency

| Descriptor | Project key |
| --- | --- |
| `AllowPerPixelTransparency` | `display/window/per_pixel_transparency/allowed` |
| `WindowTransparent` | `display/window/size/transparent` |
| `ViewportTransparentBackground` | `rendering/viewport/transparent_background` |

All three settings default to false. The permission is sampled at startup and marked restart-required. See [native transparency and viewport clearing](../components/window-runtime.md#main-window-native-transparency).

## Project theme startup

`GUIThemeCustom` and `GUIThemeCustomFont` are permanent typed `ProjectSetting<string>` definitions for `gui/theme/custom` and `gui/theme/custom_font`, both empty by default, basic and restart-required. Feature overrides and ordinary project path resolution apply. Engine.Start and windowed Engine.Run load the selected Theme/font before activating the main loop. Invalid files fail preparation and retain the previous selection. See [ThemeDB](ThemeDB.md#project-startup-theme) for ownership and lookup order.

## Description

The [metadata and persistence contract](../components/project-settings.md#metadata-and-persistence) defines ordering ties, discovery filters, synchronous metadata notifications and transactional text saves.

Public operations and events use static access to the retained object under [ADR 0095](../decisions/singleton-services.md#adr-0095). Object state, identity, property discovery and the owning domain lifetime rules remain intact.

Stores globally accessible, strongly typed project settings and resolves project virtual paths.

`ProjectSettings` owns a typed registry of project-wide values, metadata, feature overrides, independent unsaved/change-notification state, atomic persistence through [`ConfigFile`](ConfigFile.md), and lexical resolution of `res://` and `user://`. Static operations address the permanent runtime registry, registered as the built-in `ProjectSettings` entry in [`Engine`](Engine.md). Construct [`ProjectSettingsRegistry`](ProjectSettingsRegistry.md) for disposable isolated registries used by tools or unopened projects.

The retained registry owns its in-memory `ConfigFile`. It does not own project/user directories and does not create the user directory. Unknown entry values loaded from disk are retained semantically in canonical encoding and can be claimed later by registering a compatible typed definition.

[`ProjectSettings`](ProjectSettings.md) is the process-wide runtime registry. Additional `ProjectSettingsRegistry` objects may be created for isolated
tooling, tests, or multiple unopened projects. All public static operations are thread-safe; disk and serialization
operations are not suitable for real-time callbacks.

Settings must be registered before typed access. Unknown values loaded from disk remain preserved and become
available when a matching typed setting is later registered. The registry never exposes an untyped value API.

Six non-unregisterable built-in `ProjectSetting<InputActionSettings>` definitions store GUI focus actions under `input/ui_*`. Other actions may be registered with the same value type and `input/<action>` key. After `Load`, call [`InputMap.LoadFromProjectSettings`](InputMap.md#m-electron2d-inputmap-loadfromprojectsettings) during project setup to replace the live map. A settings change alone does not reload it.

Two built-in locale settings select an optional test locale and a fallback catalog locale. Nine further built-in settings configure the main translation domain's pseudolocalization; one setting selects the initial scene-root auto-translation mode. `Engine.Run` samples catalog settings before creating its scene; `Engine.Start` samples them before attaching the supplied loop. `SceneTree` samples the root mode during construction. The locale and pseudolocalization enablement settings are sampled at startup, while [`TranslationServer.ReloadPseudolocalization`](TranslationServer.md#reloadpseudolocalization) reloads the eight transform options. Assign `TranslationServer.Culture` or `TranslationServer.PseudolocalizationEnabled` for an immediate runtime change.

## Examples

The following focused snippet uses the current public static API. Names not declared in the snippet are supplied by the surrounding application or callback context.

```csharp
string resourcePath = ProjectSettings.GlobalizePath("res://levels/intro.scene");
```

## Properties

| Member | Description |
| --- | --- |
| [`public static ProjectSetting<string> AccessibilityDriver { get; }`](#accessibilitydriver) | Selects AT-SPI or disabled native output per display lifetime. |
| [`public static ProjectSetting<int> AccessibilityUpdatesPerSecond { get; }`](#accessibilityupdatespersecond) | Positive wall-clock scene publication ceiling, sampled per SceneTree. |
| [`public static ProjectSetting<AccessibilitySupport> AccessibilitySupport { get; }`](#accessibilitysupport) | Registered Auto/Always/Disabled native output policy, sampled per display lifetime. |
| [`public static ProjectSetting<int> MovieWriterMixRate { get; }`](#moviewritermixrate) | Built-in recording rate; 48000 Hz, supported 1000..200000. |
| [`public static ProjectSetting<AudioServer.SpeakerMode> MovieWriterSpeakerMode { get; }`](#moviewriterspeakermode) | Built-in recording channel mode; Stereo initially. |
| [`public static ProjectSetting<float> MovieWriterVideoQuality { get; }`](#moviewritervideoquality) | AVI/Theora quality, 0.75 initially; finite 0..1. |
| [`public static ProjectSetting<int> MovieWriterAudioBitDepth { get; }`](#moviewriteraudiobitdepth) | AVI PCM depth, 16 initially; accepts 16 or 32. |
| [`public static ProjectSetting<int> NodeNameNumberSeparator { get; }`](#nodenamenumberseparator) | Readable node suffix separator: 0 none, 1 space, 2 underscore, 3 dash; zero initially. |
| [`public static ProjectSetting<int> MovieWriterFPS { get; }`](#moviewriterfps) | Configured recording cadence, 60 initially; positive FPS. |
| [`public static ProjectSetting<string> MovieWriterFile { get; }`](#moviewriterfile) | Configured recording output, empty initially. |
| [`public static ProjectSetting<bool> MovieWriterDisableVSync { get; }`](#moviewriterdisablevsync) | Request immediate movie presentation, false initially. |
| [`public static ProjectSetting<float> MovieWriterOGVAudioQuality { get; }`](#moviewriterogvaudioquality) | Vorbis quality, 0.5 initially; finite -0.1..1. |
| [`public static ProjectSetting<int> MovieWriterOGVEncodingSpeed { get; }`](#moviewriterogvencodingspeed) | Theora speed, 4 initially; 1..4. |
| [`public static ProjectSetting<int> MovieWriterOGVKeyframeInterval { get; }`](#moviewriterogvkeyframeinterval) | Maximum keyframe spacing, 64 initially; 1..1024 frames. |
| [`public static ProjectSetting<Color> DebugPathsColor { get; }`](#diagnostics-debugpathscolor) | Defines the color of path curves and tangent markers when scene path diagnostics are enabled. |
| [`public static ProjectSetting<string> ApplicationName { get; }`](#p-electron2d-projectsettings-applicationname) | Defines the human-readable application name. |
| `public static ProjectSetting<Color> BootSplashBackgroundColor { get; }` | Sets the startup background. Defaults to opaque dark gray. |
| `public static ProjectSetting<string> BootSplashImage { get; }` | Selects a PNG path. An empty path selects the bundled image. |
| `public static ProjectSetting<int> BootSplashMinimumDisplayTimeMSEC { get; }` | Sets the minimum display time in milliseconds. Defaults to zero. |
| `public static ProjectSetting<bool> BootSplashShowImage { get; }` | Selects an image over the background. Defaults to true. |
| `public static ProjectSetting<RenderingServer.SplashStretchMode> BootSplashStretchMode { get; }` | Fits the custom image in the native client. Defaults to Keep. |
| `public static ProjectSetting<bool> BootSplashUseFilter { get; }` | Selects linear sampling where available. Defaults to true. |
| `public static ProjectSetting<string> ProjectSettingsOverride { get; }` | Selects an optional file after the conventional project override. Empty by default. |
| `public static ProjectSetting<bool> DisableProjectSettingsOverride { get; }` | Skips automatic override loading when true. False by default. |
| `public static ProjectSetting<bool> UseCustomUserDir { get; }` | Selects application-owned automatic user storage. Defaults to false. |
| `public static ProjectSetting<string> CustomUserDirName { get; }` | Selects the custom user directory or relative subpath. Empty uses the application name. |
| [`public static ProjectSetting<string> ApplicationIcon { get; }`](../components/window-runtime.md#application-image-icons) | Defines the image path used for the default window icon. Defaults to empty. |
| `public static ProjectSetting<bool> EnableAltSpaceMenu { get; }` | Enables the [Windows system menu shortcut](../components/window-runtime.md#windows-system-menu) at startup. Defaults to false. |
| [`public static ProjectSetting<string> WindowsNativeIcon { get; }`](../components/window-runtime.md#windows-native-icons) | Defines the Windows ICO path loaded before scene entry. Defaults to empty. |
| [`public static ProjectSetting<bool> AutoAcceptQuit { get; }`](#autoacceptquit) | application/config/auto_accept_quit; true. |
| [`public static ProjectSetting<bool> QuitOnGoBack { get; }`](#quitongoback) | application/config/quit_on_go_back; true. |
| [`public static ProjectSetting<string> ApplicationVersion { get; }`](#p-electron2d-projectsettings-applicationversion) | Defines the application version string. |
| [`public static ProjectSetting<int> PhysicsTicksPerSecond { get; }`](#p-electron2d-projectsettings-physicstickspersecond) | Defines the fixed-step callback frequency used by [`Engine`](Engine.md). |
| [`public static ProjectSetting<string> Physics2DEngine { get; }`](#physics2dengine) | Captured implicit scene-world implementation name; default DEFAULT. |
| [`public static ProjectSetting<bool> Physics2DAllowCPUFallback { get; }`](#physics2dallowcpufallback) | Opt-in implicit GPU startup fallback; default false. |
| [`public static ProjectSetting<bool> Physics2DRunOnSeparateThread { get; }`](#physics2drunonseparatethread) | Captured separate numerical thread selection; default false. |
| [`public static ProjectSetting<float> Physics2DDefaultGravity { get; }`](#p-electron2d-projectsettings-physics2ddefaultgravity) | Default 2D gravity strength, 980 scene units/s². |
| [`public static ProjectSetting<Vector2> Physics2DDefaultGravityVector { get; }`](#p-electron2d-projectsettings-physics2ddefaultgravityvector) | Default 2D gravity direction, (0, 1) without normalization. |
| [`public static ProjectSetting<float> Physics2DDefaultLinearDamp { get; }`](#p-electron2d-projectsettings-physics2ddefaultlineardamp) | Default 2D linear damping, 0.1/s. |
| [`public static ProjectSetting<float> Physics2DDefaultConstraintBias { get; }`](#physics2ddefaultconstraintbias) | Default joint positional correction fraction, 0.2. |
| [`public static ProjectSetting<float> Physics2DSleepThresholdLinear { get; }`](#physics2dsleepthresholdlinear) | World linear sleep threshold, 2 scene units/s. |
| [`public static ProjectSetting<float> Physics2DSleepThresholdAngular { get; }`](#physics2dsleepthresholdangular) | World angular sleep threshold, 0.13962634 rad/s. |
| [`public static ProjectSetting<float> Physics2DTimeBeforeSleep { get; }`](#physics2dtimebeforesleep) | World quiet duration, 0.5 s. |
| [`public static ProjectSetting<float> Physics2DDefaultAngularDamp { get; }`](#p-electron2d-projectsettings-physics2ddefaultangulardamp) | Default 2D angular damping, 1/s. |
| [`public static ProjectSetting<int> MaxPhysicsStepsPerFrame { get; }`](#p-electron2d-projectsettings-maxphysicsstepsperframe) | Defines the maximum fixed-step callbacks processed during one frame. |
| [`public static ProjectSetting<double> PhysicsJitterFix { get; }`](#p-electron2d-projectsettings-physicsjitterfix) | Defines the finite non-negative fixed-step boundary tolerance. |
| [`public static ProjectSetting<string> RenderingMethod { get; }`](#p-electron2d-projectsettings-renderingmethod) | Selects `gpu` or `compatibility` at renderer startup. |
| [`public static ProjectSetting<double> RenderingTimeRolloverSeconds { get; }`](#renderingtimerolloverseconds) | Sets the render-clock wrap period, default 3600 seconds. |
| [`public static ProjectSetting<bool> RenderingFallback { get; }`](#p-electron2d-projectsettings-renderingfallback) | Allows compatibility rendering if GPU initialization fails. |
| [`public static ProjectSetting<int> WorkerPoolMaxThreads { get; }`](#workerpoolmaxthreads) | Worker count sampled on first submission; -1 selects processor count minus one, minimum one. |
| [`public static ProjectSetting<float> WorkerPoolLowPriorityThreadRatio { get; }`](#workerpoollowprioritythreadratio) | Ordinary worker fraction; default .5, at least one slot and one reserved high-priority worker when possible. |
| [`public static ProjectSetting<int> WorkerPoolMaxPendingTasks { get; }`](#workerpoolmaxpendingtasks) | Positive startup preparation capacity, default 1024 pending regular/group records. |
| [`public static ProjectSetting<bool> SnapTransformsToPixel { get; }`](#snaptransformstopixel) | Initial transform snapping for a new root Window; false. |
| [`public static ProjectSetting<bool> SnapVerticesToPixel { get; }`](#snapverticestopixel) | Initial vertex snapping for a new root Window; false. |
| [`public static ProjectSetting<bool> UseNearestMIPMapFilter { get; }`](#usenearestmipmapfilter) | Selects canvas mip interpolation at GPU startup; false by default. |
| [`public static ProjectSetting<int> AnisotropicFilteringLevel { get; }`](#anisotropicfilteringlevel) | Initializes new viewports; exponent 0..4, default 2. |
| [`public static ProjectSetting<Color> DefaultClearColor { get; }`](#p-electron2d-projectsettings-defaultclearcolor) | Defines the initial root-framebuffer clear color. |
| [`public static ProjectSetting<ResourceLocaleRemap[]> LocaleResourceRemaps { get; }`](#localeresourceremaps) | Ordered localized file candidates; copied empty array by default. |
| [`public static ProjectSetting<string> LocaleTest { get; }`](#localetest) | Optional startup locale override; empty by default. |
| [`public static ProjectSetting<string> LocaleFallback { get; }`](#localefallback) | Fallback catalog locale; `en` by default. |
| [`public static ProjectSetting<bool> RootNodeAutoTranslate { get; }`](#rootnodeautotranslate) | Initial scene-root automatic translation; true by default. |
| [`public static ProjectSetting<bool> PhysicsInterpolation { get; }`](#physicsinterpolation) | Initializes scene-wide 2D physics presentation interpolation; false by default. |
| [`public static ProjectSetting<bool> PseudolocalizationEnabled { get; }`](#pseudolocalizationenabled) | Startup enablement; false by default. |
| [`public static ProjectSetting<bool> PseudolocalizationReplaceWithAccents { get; }`](#pseudolocalizationreplacewithaccents) | Accent substitution; true by default. |
| [`public static ProjectSetting<bool> PseudolocalizationDoubleVowels { get; }`](#pseudolocalizationdoublevowels) | Vowel doubling; false by default. |
| [`public static ProjectSetting<bool> PseudolocalizationFakeBIDI { get; }`](#pseudolocalizationfakebidi) | Direction controls; false by default. |
| [`public static ProjectSetting<bool> PseudolocalizationOverride { get; }`](#pseudolocalizationoverride) | Character masking; false by default. |
| [`public static ProjectSetting<float> PseudolocalizationExpansionRatio { get; }`](#pseudolocalizationexpansionratio) | Non-negative finite expansion; zero by default. |
| [`public static ProjectSetting<string> PseudolocalizationPrefix { get; }`](#pseudolocalizationprefix) | Text prefix; `[` by default. |
| [`public static ProjectSetting<string> PseudolocalizationSuffix { get; }`](#pseudolocalizationsuffix) | Text suffix; `]` by default. |
| [`public static ProjectSetting<bool> PseudolocalizationSkipPlaceholders { get; }`](#pseudolocalizationskipplaceholders) | Placeholder preservation; true by default. |
| [`public static ProjectSetting<bool> IgnoreJoypadOnUnfocusedApplication { get; }`](#ignorejoypadonunfocusedapplication) | Initial native controller focus policy; false by default. |
| [`public static ProjectSetting<InputActionSettings> InputUIFocusNext { get; }`](#inputuifocusnext) | Defines Tab focus navigation. |
| [`public static ProjectSetting<InputActionSettings> InputUIFocusPrev { get; }`](#inputuifocusprev) | Defines Shift+Tab focus navigation. |
| [`public static ProjectSetting<InputActionSettings> InputUILeft { get; }`](#inputuileft) | Defines left-arrow, D-pad left and left-stick-left focus navigation. |
| [`public static ProjectSetting<InputActionSettings> InputUIUp { get; }`](#inputuiup) | Defines up-arrow, D-pad up and left-stick-up focus navigation. |
| [`public static ProjectSetting<InputActionSettings> InputUIRight { get; }`](#inputuiright) | Defines right-arrow, D-pad right and left-stick-right focus navigation. |
| [`public static ProjectSetting<InputActionSettings> InputUIDown { get; }`](#inputuidown) | Defines down-arrow, D-pad down and left-stick-down focus navigation. |
| [`public static ProjectSetting<InputActionSettings> InputUIHome { get; }`](#inputuihome) | Defines the Home endpoint action. |
| [`public static ProjectSetting<InputActionSettings> InputUIEnd { get; }`](#inputuiend) | Defines the End endpoint action. |
| [`public static string ProjectRoot { get; }`](#p-electron2d-projectsettings-projectroot) | Gets the current absolute project resource directory. |
| [`public static string UserDataRoot { get; }`](#p-electron2d-projectsettings-userdataroot) | Gets the current absolute user-data directory. |
| [`public static string ProjectFilePath { get; }`](#p-electron2d-projectsettings-projectfilepath) | Gets the absolute path of the current project settings file. |
| [`public static string OverrideFilePath { get; }`](#p-electron2d-projectsettings-overridefilepath) | Gets the absolute path of the optional runtime override file. |
| [`public static string ProjectDataPath { get; }`](#p-electron2d-projectsettings-projectdatapath) | Gets the absolute path reserved for generated project-local engine data. |
| [`public static ulong Version { get; }`](#p-electron2d-projectsettings-version) | Gets a monotonically increasing in-process registry version. |

## Methods

| Member | Description |
| --- | --- |
| `public static void ConfigurePaths(string projectRoot)` | Resets the project and selects [automatic user-data resolution](../components/project-settings.md#user-data-directory). |
| [`public static void ConfigurePaths(string projectRoot, string userDataRoot)`](#m-electron2d-projectsettings-configurepaths-system-string-system-string) | Changes the project and user-data roots and clears all loaded or explicitly stored values. |
| [`public static void Register<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-register-1-electron2d-projectsetting-0) | Registers a setting definition for typed access and tooling discovery. |
| [`public static void Unregister<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-unregister-1-electron2d-projectsetting-0) | Unregisters a setting and removes its stored base value and feature overrides. |
| [`public static bool HasSetting<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-hassetting-1-electron2d-projectsetting-0) | Determines whether the exact setting definition is registered. |
| [`public static IReadOnlyList<string> GetSettingNames(bool includeInternal = true)`](#m-electron2d-projectsettings-getsettingnames-system-boolean) | Gets registered setting names ordered by explicit order and then by name. |
| [`public static T Get<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-get-1-electron2d-projectsetting-0) | Gets a setting value without applying feature overrides. |
| [`public static T GetWithOverride<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-getwithoverride-1-electron2d-projectsetting-0) | Gets a setting after applying the first override matching an active platform, build, or custom feature. |
| [`public static T GetWithOverride<T>(ProjectSetting<T> setting, IEnumerable<string> features)`](#m-electron2d-projectsettings-getwithoverride-1-electron2d-projectsetting-0-system-collections-generic-ienumerable-system-string) | Gets a setting after applying overrides against caller-supplied feature tags. |
| [`public static void Set<T>(ProjectSetting<T> setting, T value)`](#m-electron2d-projectsettings-set-1-electron2d-projectsetting-0-0) | Stores a base value for a registered setting. |
| [`public static void Reset<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-reset-1-electron2d-projectsetting-0) | Removes an explicit base value so the setting returns its current initial value. |
| [`public static void SetInitialValue<T>(ProjectSetting<T> setting, T value)`](#m-electron2d-projectsettings-setinitialvalue-1-electron2d-projectsetting-0-0) | Changes the value used by [`ProjectSettings.Reset``1(ProjectSetting{``0})`](ProjectSettings.md#m-electron2d-projectsettings-reset-1-electron2d-projectsetting-0) and typed property reversion. |
| [`public static void SetFeatureOverride<T>(ProjectSetting<T> setting, string feature, T value)`](#m-electron2d-projectsettings-setfeatureoverride-1-electron2d-projectsetting-0-system-string-0) | Stores a value selected when the named feature is active. |
| [`public static bool ClearFeatureOverride<T>(ProjectSetting<T> setting, string feature)`](#m-electron2d-projectsettings-clearfeatureoverride-1-electron2d-projectsetting-0-system-string) | Removes one stored feature override. |
| [`public static IReadOnlyList<string> GetFeatureOverrides<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-getfeatureoverrides-1-electron2d-projectsetting-0) | Gets the stored feature tags for one setting in override precedence order. |
| [`public static bool AddCustomFeature(string feature)`](#m-electron2d-projectsettings-addcustomfeature-system-string) | Adds a custom feature to the process feature set. |
| [`public static bool RemoveCustomFeature(string feature)`](#m-electron2d-projectsettings-removecustomfeature-system-string) | Removes a custom feature from the process feature set. |
| [`public static bool HasFeature(string feature)`](#m-electron2d-projectsettings-hasfeature-system-string) | Determines whether a platform, build, architecture, or custom feature is active. |
| [`public static IReadOnlyList<string> GetActiveFeatures()`](#m-electron2d-projectsettings-getactivefeatures) | Gets all active platform, build, architecture, and custom features. |
| [`public static int GetOrder<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-getorder-1-electron2d-projectsetting-0) | Gets the persistence order assigned to a registered setting. |
| [`public static void SetOrder<T>(ProjectSetting<T> setting, int order)`](#m-electron2d-projectsettings-setorder-1-electron2d-projectsetting-0-system-int32) | Changes the persistence and tooling order of a registered setting. |
| [`public static void AddPropertyInfo<T>(ProjectSetting<T> setting, PropertyHint hint, string hintString = "")`](#m-electron2d-projectsettings-addpropertyinfo-1-electron2d-projectsetting-0-electron2d-propertyhint-system-string) | Sets the advisory hint for a registered runtime setting. |
| [`public static bool IsBasic<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-isbasic-1-electron2d-projectsetting-0) | Gets whether a setting should appear in a reduced basic-settings view. |
| [`public static void SetAsBasic<T>(ProjectSetting<T> setting, bool basic)`](#m-electron2d-projectsettings-setasbasic-1-electron2d-projectsetting-0-system-boolean) | Sets whether a setting should appear in a reduced basic-settings view. |
| [`public static bool IsInternal<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-isinternal-1-electron2d-projectsetting-0) | Gets whether a setting is hidden from ordinary tooling discovery. |
| [`public static void SetAsInternal<T>(ProjectSetting<T> setting, bool internalSetting)`](#m-electron2d-projectsettings-setasinternal-1-electron2d-projectsetting-0-system-boolean) | Sets whether a setting is hidden from ordinary tooling discovery. |
| [`public static bool IsRestartRequired<T>(ProjectSetting<T> setting)`](#m-electron2d-projectsettings-isrestartrequired-1-electron2d-projectsetting-0) | Gets whether changing a setting requires the host application to restart. |
| [`public static void SetRestartIfChanged<T>(ProjectSetting<T> setting, bool restart)`](#m-electron2d-projectsettings-setrestartifchanged-1-electron2d-projectsetting-0-system-boolean) | Sets whether changing a setting requires the host application to restart. |
| [`public static IReadOnlyList<string> GetChangedSettings()`](#m-electron2d-projectsettings-getchangedsettings) | Gets setting names included in the pending or currently delivered change notification. |
| [`public static bool CheckChangedSettingsInGroup(string prefix)`](#m-electron2d-projectsettings-checkchangedsettingsingroup-system-string) | Checks whether any changed setting starts with a category prefix. |
| `public static GlobalScriptClass[] GetGlobalClassList()` | Lists registered global C# source classes in the current project. [Compiled class discovery](../components/scripting.md#global-class-discovery). |
| [`public static void Load()`](#m-electron2d-projectsettings-load) | Loads the project file and applies the enabled conventional and configured overrides. |
| [`public static void LoadCustom(string path)`](#m-electron2d-projectsettings-loadcustom-system-string) | Merges a custom configuration file into the current settings after full validation. |
| [`public static void Save()`](#m-electron2d-projectsettings-save) | Saves the current document to [`ProjectSettings.ProjectFilePath`](ProjectSettings.md#p-electron2d-projectsettings-projectfilepath) using atomic replacement. |
| [`public static void SaveCustom(string path)`](#m-electron2d-projectsettings-savecustom-system-string) | Saves the current document to an explicit file using atomic replacement. |
| [`public static bool FlushChanges()`](#m-electron2d-projectsettings-flushchanges) | Raises one coalesced [`ProjectSettings.SettingsChanged`](ProjectSettings.md#e-electron2d-projectsettings-settingschanged) notification when changes are pending. |
| [`public static string GlobalizePath(string path)`](#m-electron2d-projectsettings-globalizepath-system-string) | Converts a virtual or ordinary path to an absolute native operating-system path. |
| [`public static string LocalizePath(string path)`](#m-electron2d-projectsettings-localizepath-system-string) | Converts an ordinary path inside a configured root to a virtual project or user path. |
| [`public static string FindProjectRoot(string startPath)`](#m-electron2d-projectsettings-findprojectroot-system-string) | Searches an existing directory and its parents for [`ProjectSettings.ProjectFileName`](ProjectSettings.md#f-electron2d-projectsettings-projectfilename). |
| [`protected override IEnumerable<PropertyDescriptor> GetPropertyDescriptors()`](#m-electron2d-projectsettings-getpropertydescriptors) | Returns the typed properties exposed to tooling before validation. |
| [`protected override void ValidateDisposal()`](#m-electron2d-projectsettings-validatedisposal) | Validates caller-specific disposal preconditions before this caller attempts the disposal transition. |
| [`protected override void Dispose(bool disposing)`](#m-electron2d-projectsettings-dispose-system-boolean) | Releases resources owned by a derived class. |

## Events

| Member | Description |
| --- | --- |
| [`public static event Action<ProjectSettingsRegistry> SettingsChanged`](#e-electron2d-projectsettings-settingschanged) | Occurs after one or more settings change and [`ProjectSettings.FlushChanges`](ProjectSettings.md#m-electron2d-projectsettings-flushchanges) is called. |

## Constants

| Member | Description |
| --- | --- |
| [`public const string ProjectFileName = "project.e2d"`](#f-electron2d-projectsettings-projectfilename) | Gets the conventional project settings file name. |
| [`public const string OverrideFileName = "override.cfg"`](#f-electron2d-projectsettings-overridefilename) | Gets the conventional optional runtime override file name. |
| [`public const string ProjectDataDirectoryName = ".electron2d"`](#f-electron2d-projectsettings-projectdatadirectoryname) | Gets the project-local directory name reserved for generated engine data. |

## Constructor Descriptions

## Audio settings

| Full signature | Contract |
| --- | --- |
| `public static ProjectSetting<bool> AudioDriverEnableInput { get; }` | Built-in audio/driver/enable_input, default false. |
| `public static ProjectSetting<float> AudioGeneral2DPanningStrength { get; }` | Built-in audio/general/2d_panning_strength, default 0.5; sampled by new spatial players. |

<a id="audiogeneral2dpanningstrength"></a>
### AudioGeneral2DPanningStrength

`audio/general/2d_panning_strength` is a nonnegative finite float, 0.5 by default. Each new [AudioStreamEmitter](AudioStreamEmitter.md) samples the current effective value during construction; later setting changes do not alter an existing player's panning. Invalid values reject before storage. This typed built-in follows the same project load, feature override and persistence rules as other settings.

<a id="audiodriverenableinput"></a>
### AudioDriverEnableInput

Allows AudioServer or AudioStreamMicrophone to activate the recording device. Set it in ProjectSettings before Start/Play/manual activation; feature overrides resolve through GetWithOverride. False rejects a new request before activation, while existing capture continues until explicit stop, last automatic release or engine closure. Merely querying/preparing input frequency or selecting generator Input mode opens a paused device and does not record. OS permission/device failure is separate from this typed setting. Isolated registries register independent values and built-in metadata; normal persistence/default suppression applies. Native recording acceptance is documented in the [audio component](../components/audio-playback.md#recording-input).

## Property Descriptions

<a id="moviewritermixrate"></a>
### `public static ProjectSetting<int> MovieWriterMixRate { get; }`

Projects editor/movie_writer/mix_rate. Registered nonbasic setting, 48000 Hz by default; FAudio rates 1000..200000 are accepted and other values reject before mutation. Supports ordinary registry storage/feature overrides; the built-in PNG/WAV and AVI handlers sample it once at recording preparation.

<a id="moviewriterspeakermode"></a>
### `public static ProjectSetting<AudioServer.SpeakerMode> MovieWriterSpeakerMode { get; }`

Projects editor/movie_writer/speaker_mode. Registered nonbasic typed setting, Stereo by default; undefined enum values reject. All four modes select real 2/4/6/8-channel offline output. Supports registry storage and feature overrides. Does not switch a physical device.


<a id="diagnostics-debugpathscolor"></a>
### `public static ProjectSetting<Color> DebugPathsColor { get; }`

Defines the color of path curves and tangent markers when scene path diagnostics are enabled.

Contract: Defaults to (0.1, 1, 0.7, 0.4). Channels must be finite. Active feature overrides apply at SceneTree construction; existing trees retain their color. Diagnostics draw through the ordinary canvas backends.


<a id="p-electron2d-projectsettings-applicationname"></a>
### `public static ProjectSetting<string> ApplicationName { get; }`

Defines the human-readable application name.

<a id="p-electron2d-projectsettings-applicationversion"></a>
### `public static ProjectSetting<string> ApplicationVersion { get; }`

Defines the application version string.

<a id="p-electron2d-projectsettings-physicstickspersecond"></a>
### `public static ProjectSetting<int> PhysicsTicksPerSecond { get; }`

Defines the fixed-step callback frequency used by [`Engine`](Engine.md).

<a id="physics2ddefaults"></a>
<a id="p-electron2d-projectsettings-physics2ddefaultgravity"></a>
### `Physics2DDefaultGravity`

Defines `physics/2d/default_gravity`, default 980 scene units/s². Finite signed strengths are accepted; a nonfinite value is rejected before registry mutation.

<a id="p-electron2d-projectsettings-physics2ddefaultgravityvector"></a>
### `Physics2DDefaultGravityVector`

Defines `physics/2d/default_gravity_vector`, default (0, 1). Finite components are required; the vector is not normalized before multiplication by the gravity strength.

<a id="p-electron2d-projectsettings-physics2ddefaultlineardamp"></a>
### `Physics2DDefaultLinearDamp`

Defines `physics/2d/default_linear_damp`, default 0.1/s. Finite signed rates are accepted; the body's damping mode can combine or replace this value.

<a id="p-electron2d-projectsettings-physics2ddefaultangulardamp"></a>
### `Physics2DDefaultAngularDamp`

Defines `physics/2d/default_angular_damp`, default 1/s. Finite signed rates are accepted independently of linear damping. A SceneTree physics world samples active feature overrides for all four keys when its first body or area attaches; later setting changes do not retroactively alter that world. Areas can override the sampled values by field and priority. [PhysicsAreaFieldTests](../../tests/Electron2D.Tests/PhysicsAreaFieldTests.cs) checks default identities, world sampling, behavior and restoration.

<a id="p-electron2d-projectsettings-maxphysicsstepsperframe"></a>
### `public static ProjectSetting<int> MaxPhysicsStepsPerFrame { get; }`

Defines the maximum fixed-step callbacks processed during one frame.

<a id="p-electron2d-projectsettings-physicsjitterfix"></a>
### `public static ProjectSetting<double> PhysicsJitterFix { get; }`

Defines the finite non-negative fixed-step boundary tolerance.

The three common frequency, catch-up and jitter keys feed Engine's effective frame settings, including feature overrides. [`PhysicsClockTests`](../../tests/Electron2D.Tests/PhysicsClockTests.cs) checks their real CPU world effects and callback-boundary capture. Positive frequency/catch-up and finite nonnegative tolerance validation remain the typed setting contract.

<a id="p-electron2d-projectsettings-renderingmethod"></a>
### `public static ProjectSetting<string> RenderingMethod { get; }`

Defines `rendering/renderer/rendering_method`, default `gpu`. Only `gpu` and `compatibility` are valid. Engine.Run reads the active feature override when opening the renderer. Changing the setting does not switch an active renderer; the new value applies to the next run. RenderingServer.GetCurrentRenderingMethod reports the method actually selected after startup fallback.

<a id="p-electron2d-projectsettings-renderingfallback"></a>
### `public static ProjectSetting<bool> RenderingFallback { get; }`

Defines `rendering/rendering_device/fallback_to_opengl3`, default `true`. This key controls startup fallback from SDL GPU to SDL_Renderer; the compatibility driver may use a different graphics API. Set `false` to require GPU initialization. Shader materials reject compatibility rendering even if fallback was allowed. This setting provides no live device-loss recovery.

### SnapTransformsToPixel

`public static ProjectSetting<bool> SnapTransformsToPixel { get; }`

Defines `rendering/2d/snap/snap_2d_transforms_to_pixel`, default false. New Window construction reads the active feature override. Load project settings before creating the explicit root window. Existing viewports retain their own value; use Viewport.SnapTransformsToPixel to change them. This is initialization for the typed window host, not a continuously applied global override.

### SnapVerticesToPixel

`public static ProjectSetting<bool> SnapVerticesToPixel { get; }`

Defines `rendering/2d/snap/snap_2d_vertices_to_pixel`, default false. Construction and override timing match SnapTransformsToPixel. Controls final primitive vertices independently of transform rounding.

### UseNearestMIPMapFilter

`public static ProjectSetting<bool> UseNearestMIPMapFilter { get; }`

Defines `rendering/textures/default_filters/use_nearest_mipmap_filter`, default false. The GPU renderer reads the active feature override on construction: false linearly interpolates mip levels for canvas samplers, true chooses the nearest mip. Changes apply to the next renderer run. Non-mipmap filters remain restricted to level zero. Named material samplers use fixed linear filtering and remain restricted to level zero, so this setting does not change their output.

### AnisotropicFilteringLevel

`public static ProjectSetting<int> AnisotropicFilteringLevel { get; }`

Defines `rendering/textures/default_filters/anisotropic_filtering_level`, default 2. Values 0..4 mean disabled, 2, 4, 8 or 16 samples; invalid writes throw ArgumentOutOfRangeException before mutation. New Viewports read the active feature override at construction. Change Viewport.AnisotropicFilteringLevel to update an existing viewport. Only anisotropic canvas filters use the limit.

<a id="p-electron2d-projectsettings-defaultclearcolor"></a>
### `public static ProjectSetting<Color> DefaultClearColor { get; }`

Defines `rendering/environment/defaults/default_clear_color`, default `(0.3, 0.3, 0.3, 1)`. Every channel must be finite; invalid writes fail before mutation. The renderer reads the active feature override during startup. Use RenderingServer.SetDefaultClearColor to change the active renderer's color; it does not change this stored setting. Normalized framebuffer output clamps channels to `[0, 1]`.

<a id="localeresourceremaps"></a>
### `public static ProjectSetting<ResourceLocaleRemap[]> LocaleResourceRemaps { get; }`

Permanent `internationalization/locale/translation_remaps` definition; default empty array. At most 4096 nonnull immutable [`ResourceLocaleRemap`](ResourceLocaleRemap.md) records. Set/Get copy the array. Feature overrides, project save/load and compiled JSON metadata preserve the typed records. Edits affect subsequent loads; refresh live associations by changing Culture or calling ReloadPseudolocalization on the scene owner. See [selection, identity, failures and threading](../components/localized-resources.md). File refresh allocates and may block.

<a id="localetest"></a>
### `public static ProjectSetting<string> LocaleTest { get; }`

Defines `internationalization/locale/test`, default empty. A nonempty supported .NET culture name overrides the managed UI culture at the next Engine startup. Stored text is preserved; startup trims it and normalizes managed casing, separators, catalog aliases and script modifiers. Unsupported names fail validation before storage; changing this setting does not alter a running lookup culture.

<a id="localefallback"></a>
### `public static ProjectSetting<string> LocaleFallback { get; }`

Defines `internationalization/locale/fallback`, default `en`. Engine startup samples the active feature override for resource-catalog and direct-entry fallback after primary locale lookup. Empty disables fallback. The same runtime normalization and validation as `LocaleTest` applies; unsupported cultures fail validation before storage. Changing the setting takes effect on the next Engine startup.

<a id="rootnodeautotranslate"></a>
### `public static ProjectSetting<bool> RootNodeAutoTranslate { get; }`

Defines `internationalization/rendering/root_node_auto_translate`, default true. `SceneTree` samples the active value when constructing a root whose `Node.AutoTranslateMode` is still `Inherit`, assigning `Always` or `Disabled`. Existing roots retain their selected mode when the setting changes.

<a id="physicsinterpolation"></a>
### `public static ProjectSetting<bool> PhysicsInterpolation { get; }`

Defines `physics/common/physics_interpolation`, default false. `SceneTree` samples the active feature override at construction. Existing trees retain their flag when this setting changes; set `SceneTree.PhysicsInterpolation` for an immediate change. The setting affects presentation of 2D canvas and camera transforms after fixed physics ticks, leaving logical coordinates current.

<a id="pseudolocalizationenabled"></a>
### `public static ProjectSetting<bool> PseudolocalizationEnabled { get; }`

Defines `internationalization/pseudolocalization/use_pseudolocalization`, default false. An Engine run samples the active override at startup. A later setting change does not toggle the active domain; assign `TranslationServer.PseudolocalizationEnabled` for an immediate change.

<a id="pseudolocalizationreplacewithaccents"></a>
### `public static ProjectSetting<bool> PseudolocalizationReplaceWithAccents { get; }`

Defines `internationalization/pseudolocalization/replace_with_accents`, default true.

<a id="pseudolocalizationdoublevowels"></a>
### `public static ProjectSetting<bool> PseudolocalizationDoubleVowels { get; }`

Defines `internationalization/pseudolocalization/double_vowels`, default false.

<a id="pseudolocalizationfakebidi"></a>
### `public static ProjectSetting<bool> PseudolocalizationFakeBIDI { get; }`

Defines `internationalization/pseudolocalization/fake_bidi`, default false.

<a id="pseudolocalizationoverride"></a>
### `public static ProjectSetting<bool> PseudolocalizationOverride { get; }`

Defines `internationalization/pseudolocalization/override`, default false.

<a id="pseudolocalizationexpansionratio"></a>
### `public static ProjectSetting<float> PseudolocalizationExpansionRatio { get; }`

Defines `internationalization/pseudolocalization/expansion_ratio`, default zero. Values must be finite and non-negative. A negative value fails with `ArgumentOutOfRangeException`; non-finite values fail during JSON serialization before storage.

<a id="pseudolocalizationprefix"></a>
### `public static ProjectSetting<string> PseudolocalizationPrefix { get; }`

Defines `internationalization/pseudolocalization/prefix`, default `[`. Null values are rejected by the typed setting boundary.

<a id="pseudolocalizationsuffix"></a>
### `public static ProjectSetting<string> PseudolocalizationSuffix { get; }`

Defines `internationalization/pseudolocalization/suffix`, default `]`. Null values are rejected by the typed setting boundary.

<a id="pseudolocalizationskipplaceholders"></a>
### `public static ProjectSetting<bool> PseudolocalizationSkipPlaceholders { get; }`

Defines `internationalization/pseudolocalization/skip_placeholders`, default true. These eight transform settings are read on startup or by `TranslationServer.ReloadPseudolocalization`; setting them alone does not change a running domain.

<a id="ignorejoypadonunfocusedapplication"></a>
### `public static ProjectSetting<bool> IgnoreJoypadOnUnfocusedApplication { get; }`

Defines `input_devices/joypads/ignore_joypad_on_unfocused_application`, false by default. `Engine.Run` samples the active project value before opening the SDL controller host. Runtime changes to [Input.IgnoreJoypadOnUnfocusedApplication](Input.md) take effect immediately; changing only this stored setting requires a later run to be sampled.

<a id="inputuifocusnext"></a>
### `public static ProjectSetting<InputActionSettings> InputUIFocusNext { get; }`

Defines `input/ui_focus_next`, default Tab.

<a id="inputuifocusprev"></a>
### `public static ProjectSetting<InputActionSettings> InputUIFocusPrev { get; }`

Defines `input/ui_focus_prev`, default Shift+Tab.

<a id="inputuileft"></a>
### `public static ProjectSetting<InputActionSettings> InputUILeft { get; }`

Defines `input/ui_left`, default left arrow, D-pad left and left-stick X negative.

<a id="inputuiup"></a>
### `public static ProjectSetting<InputActionSettings> InputUIUp { get; }`

Defines `input/ui_up`, default up arrow, D-pad up and left-stick Y negative.

<a id="inputuiright"></a>
### `public static ProjectSetting<InputActionSettings> InputUIRight { get; }`

Defines `input/ui_right`, default right arrow, D-pad right and left-stick X positive.

<a id="inputuidown"></a>
### `public static ProjectSetting<InputActionSettings> InputUIDown { get; }`

Defines `input/ui_down`, default down arrow, D-pad down and left-stick Y positive. Each directional definition has three ordered bindings; the controller bindings match all devices. These definitions are registered in every registry; an active feature override participates in the next explicit map load. Their `InputActionSettings` values are snapshotted through project-setting serialization.

<a id="p-electron2d-projectsettings-projectroot"></a>
### `public static string ProjectRoot { get; }`

Gets the current absolute project resource directory.

**Value:** The directory to which `res://` resolves.

<a id="p-electron2d-projectsettings-userdataroot"></a>
### `public static string UserDataRoot { get; }`

Gets the current absolute user-data directory.

**Value:** The directory to which `user://` resolves. The directory may not exist yet.

<a id="p-electron2d-projectsettings-projectfilepath"></a>
### `public static string ProjectFilePath { get; }`

Gets the absolute path of the current project settings file.

**Value:** [`ProjectSettings.ProjectFileName`](ProjectSettings.md#f-electron2d-projectsettings-projectfilename) inside [`ProjectSettings.ProjectRoot`](ProjectSettings.md#p-electron2d-projectsettings-projectroot).

<a id="p-electron2d-projectsettings-overridefilepath"></a>
### `public static string OverrideFilePath { get; }`

Gets the absolute path of the optional runtime override file.

**Value:** [`ProjectSettings.OverrideFileName`](ProjectSettings.md#f-electron2d-projectsettings-overridefilename) inside [`ProjectSettings.ProjectRoot`](ProjectSettings.md#p-electron2d-projectsettings-projectroot).

<a id="p-electron2d-projectsettings-projectdatapath"></a>
### `public static string ProjectDataPath { get; }`

Gets the absolute path reserved for generated project-local engine data.

**Value:** [`ProjectSettings.ProjectDataDirectoryName`](ProjectSettings.md#f-electron2d-projectsettings-projectdatadirectoryname) inside [`ProjectSettings.ProjectRoot`](ProjectSettings.md#p-electron2d-projectsettings-projectroot).

<a id="p-electron2d-projectsettings-version"></a>
### `public static ulong Version { get; }`

Gets a monotonically increasing in-process registry version.

**Value:** A value starting at one and incremented after registry, value, or active-feature changes.

### RenderingTimeRolloverSeconds

`public static ProjectSetting<double> RenderingTimeRolloverSeconds { get; }`

Defines `rendering/limits/time/time_rollover_secs`, default 3600 seconds. Finite positive values are accepted; zero, negative or nonserializable values fail before committing a setting change. The active feature override is read on each submitted frame, so changes apply to an existing renderer. The render clock adds the scaled scheduled process step and takes its remainder by this limit. It starts at zero for each Engine.Run, freezes when rendering is disabled/hidden, and continues while the tree is paused.

This setting drives [canvas animation intervals](CanvasItem.md#drawanimationslice) and the optional GPU fragment [TIME built-in](../components/shader-materials.md#render-time). The clock is double precision; shader upload converts it to float32, with the usual loss of precision at large values. A TIME-using shader rejects an out-of-range clock before drawing. CanvasTimingTests checks default/validation; CanvasTimingRenderingTests checks the clock on both Linux backends; ShaderTimeRenderingTests checks actual HLSL/GLSL output, live rollover, pause, time scale and cleanup on Wayland/Vulkan.


## Method Descriptions

<a id="m-electron2d-projectsettings-configurepaths-system-string-system-string"></a>
### `public static void ConfigurePaths(string projectRoot, string userDataRoot)`

Changes the project and user-data roots and clears all loaded or explicitly stored values.

**Parameters**

- `projectRoot`: An existing project directory.
- `userDataRoot`: The user-writable data directory; it is not created automatically.

**Exceptions**

- `ArgumentNullException`: A path is `null`.
- `ArgumentException`: A path is empty or invalid, or both paths resolve to the same directory.
- `IO.DirectoryNotFoundException`: `projectRoot` does not exist.
- `InvalidOperationException`: Unsaved setting changes exist or a load is already running.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** Registered setting definitions and metadata are retained. Call this during host setup before runtime use.

<a id="m-electron2d-projectsettings-register-1-electron2d-projectsetting-0"></a>
### `public static void Register<T>(ProjectSetting<T> setting)`

Registers a setting definition for typed access and tooling discovery.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The definition to register.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `InvalidOperationException`: The name is already registered or a load or registration is being validated.
- `IO.InvalidDataException`: A loaded value cannot be decoded as `T`.
- `ArgumentOutOfRangeException`: The setting validator rejects a loaded value.
- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: A property-list listener throws after registration has completed.

**Remarks:** If a matching value was loaded before registration, it and all matching feature overrides are validated before
the registry changes. Validators may inspect the registry during registration. The registry rejects reentrant mutations. Registration does not mark a setting as modified.

<a id="m-electron2d-projectsettings-unregister-1-electron2d-projectsetting-0"></a>
### `public static void Unregister<T>(ProjectSetting<T> setting)`

Unregisters a setting and removes its stored base value and feature overrides.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: The setting is built in, a different definition owns its name, or a load or registration is being validated.
- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: A property-list listener throws after removal has completed.

**Remarks:** Built-in settings cannot be unregistered. The removal is tracked as an unsaved change.

<a id="m-electron2d-projectsettings-hassetting-1-electron2d-projectsetting-0"></a>
### `public static bool HasSetting<T>(ProjectSetting<T> setting)`

Determines whether the exact setting definition is registered.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The definition to inspect.

**Returns:** `true` only when this exact definition owns its name in this registry.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-getsettingnames-system-boolean"></a>
### `public static IReadOnlyList<string> GetSettingNames(bool includeInternal = true)`

Gets registered setting names ordered by explicit order and then by name.

**Parameters**

- `includeInternal`: Whether settings marked as internal are included.

**Returns:** An immutable snapshot of full case-sensitive setting paths.

**Exceptions**

- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-get-1-electron2d-projectsetting-0"></a>
### `public static T Get<T>(ProjectSetting<T> setting)`

Gets a setting value without applying feature overrides.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** An independent snapshot of the explicit value, or the current initial value when no explicit value exists.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-getwithoverride-1-electron2d-projectsetting-0"></a>
### `public static T GetWithOverride<T>(ProjectSetting<T> setting)`

Gets a setting after applying the first override matching an active platform, build, or custom feature.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** An independent value snapshot.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** Override precedence follows the insertion order of override entries in the loaded or modified document.

<a id="m-electron2d-projectsettings-getwithoverride-1-electron2d-projectsetting-0-system-collections-generic-ienumerable-system-string"></a>
### `public static T GetWithOverride<T>(ProjectSetting<T> setting, IEnumerable<string> features)`

Gets a setting after applying overrides against caller-supplied feature tags.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `features`: Feature tags replacing the registry's current active feature set for this lookup.

**Returns:** An independent value snapshot.

**Exceptions**

- `ArgumentNullException`: `setting`, `features`, or one of its items is `null`.
- `ArgumentException`: A feature tag is invalid.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** Tags are normalized to lowercase. Override precedence follows stored override insertion order.

<a id="m-electron2d-projectsettings-set-1-electron2d-projectsetting-0-0"></a>
### `public static void Set<T>(ProjectSetting<T> setting, T value)`

Stores a base value for a registered setting.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `value`: The non-null value to validate and snapshot.

**Exceptions**

- `ArgumentNullException`: `setting` or `value` is `null`.
- `ArgumentOutOfRangeException`: The setting validator rejects `value`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `Text.Json.JsonException`: `value` cannot be serialized.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** An equal serialized value is a no-op and does not update change tracking or [`ProjectSettings.Version`](ProjectSettings.md#p-electron2d-projectsettings-version).

<a id="m-electron2d-projectsettings-reset-1-electron2d-projectsetting-0"></a>
### `public static void Reset<T>(ProjectSetting<T> setting)`

Removes an explicit base value so the setting returns its current initial value.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load or registration is being validated.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** Feature overrides are retained. The initial value becomes implicit and is not persisted.

<a id="m-electron2d-projectsettings-setinitialvalue-1-electron2d-projectsetting-0-0"></a>
### `public static void SetInitialValue<T>(ProjectSetting<T> setting, T value)`

Changes the value used by [`ProjectSettings.Reset``1(ProjectSetting{``0})`](ProjectSettings.md#m-electron2d-projectsettings-reset-1-electron2d-projectsetting-0) and typed property reversion.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `value`: The new non-null validated initial value.

**Exceptions**

- `ArgumentNullException`: `setting` or `value` is `null`.
- `ArgumentOutOfRangeException`: The setting validator rejects `value`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** The current value and unsaved state do not change. If necessary, the previous current value becomes explicit so
changing the implicit value cannot change what callers observe.

<a id="m-electron2d-projectsettings-setfeatureoverride-1-electron2d-projectsetting-0-system-string-0"></a>
### `public static void SetFeatureOverride<T>(ProjectSetting<T> setting, string feature, T value)`

Stores a value selected when the named feature is active.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `feature`: The platform, build, architecture, or custom feature tag.
- `value`: The non-null value to validate and snapshot.

**Exceptions**

- `ArgumentNullException`: An argument is `null`.
- `ArgumentException`: `feature` is invalid.
- `ArgumentOutOfRangeException`: The setting validator rejects `value`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** New overrides have lower priority than existing overrides for the same setting.

<a id="m-electron2d-projectsettings-clearfeatureoverride-1-electron2d-projectsetting-0-system-string"></a>
### `public static bool ClearFeatureOverride<T>(ProjectSetting<T> setting, string feature)`

Removes one stored feature override.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `feature`: The feature tag to remove.

**Returns:** `true` when an override was removed; otherwise `false`.

**Exceptions**

- `ArgumentNullException`: `setting` or `feature` is `null`.
- `ArgumentException`: `feature` is invalid.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-getfeatureoverrides-1-electron2d-projectsetting-0"></a>
### `public static IReadOnlyList<string> GetFeatureOverrides<T>(ProjectSetting<T> setting)`

Gets the stored feature tags for one setting in override precedence order.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** An immutable snapshot of normalized feature tags.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-addcustomfeature-system-string"></a>
### `public static bool AddCustomFeature(string feature)`

Adds a custom feature to the process feature set.

**Parameters**

- `feature`: The feature tag to add.

**Returns:** `true` when the active set changed; otherwise `false`.

**Exceptions**

- `ArgumentNullException`: `feature` is `null`.
- `ArgumentException`: `feature` is invalid.
- `InvalidOperationException`: A load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-removecustomfeature-system-string"></a>
### `public static bool RemoveCustomFeature(string feature)`

Removes a custom feature from the process feature set.

**Parameters**

- `feature`: The feature tag to remove.

**Returns:** `true` when the active set changed; otherwise `false`.

**Exceptions**

- `ArgumentNullException`: `feature` is `null`.
- `ArgumentException`: `feature` is invalid.
- `InvalidOperationException`: A load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-hasfeature-system-string"></a>
### `public static bool HasFeature(string feature)`

Determines whether a platform, build, architecture, or custom feature is active.

**Parameters**

- `feature`: The feature tag to inspect.

**Returns:** `true` when the normalized feature is active.

**Exceptions**

- `ArgumentNullException`: `feature` is `null`.
- `ArgumentException`: `feature` is invalid.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-getactivefeatures"></a>
### `public static IReadOnlyList<string> GetActiveFeatures()`

Gets all active platform, build, architecture, and custom features.

**Returns:** An immutable ordinally sorted snapshot of normalized feature tags.

**Exceptions**

- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-getorder-1-electron2d-projectsetting-0"></a>
### `public static int GetOrder<T>(ProjectSetting<T> setting)`

Gets the persistence order assigned to a registered setting.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** The signed ordering value; lower values appear first.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-setorder-1-electron2d-projectsetting-0-system-int32"></a>
### `public static void SetOrder<T>(ProjectSetting<T> setting, int order)`

Changes the persistence and tooling order of a registered setting.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `order`: The signed ordering value.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: A property-list listener throws after the order has changed.

<a id="m-electron2d-projectsettings-addpropertyinfo-1-electron2d-projectsetting-0-electron2d-propertyhint-system-string"></a>
### `public static void AddPropertyInfo<T>(ProjectSetting<T> setting, PropertyHint hint, string hintString = "")`

Sets or replaces the advisory hint for an exact definition registered with the runtime service. Inspect the retained registry's `GetPropertyList()` for the updated descriptor. The [registry method](ProjectSettingsRegistry.md#member-c90d141bb7ea) documents the parameters and errors.

<a id="m-electron2d-projectsettings-isbasic-1-electron2d-projectsetting-0"></a>
### `public static bool IsBasic<T>(ProjectSetting<T> setting)`

Gets whether a setting should appear in a reduced basic-settings view.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** The current basic-view flag.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-setasbasic-1-electron2d-projectsetting-0-system-boolean"></a>
### `public static void SetAsBasic<T>(ProjectSetting<T> setting, bool basic)`

Sets whether a setting should appear in a reduced basic-settings view.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `basic`: The new basic-view flag.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: A property-list listener throws after the flag has changed.

<a id="m-electron2d-projectsettings-isinternal-1-electron2d-projectsetting-0"></a>
### `public static bool IsInternal<T>(ProjectSetting<T> setting)`

Gets whether a setting is hidden from ordinary tooling discovery.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** The current internal flag.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-setasinternal-1-electron2d-projectsetting-0-system-boolean"></a>
### `public static void SetAsInternal<T>(ProjectSetting<T> setting, bool internalSetting)`

Sets whether a setting is hidden from ordinary tooling discovery.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `internalSetting`: The new internal flag.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: A property-list listener throws after the flag has changed.

<a id="m-electron2d-projectsettings-isrestartrequired-1-electron2d-projectsetting-0"></a>
### `public static bool IsRestartRequired<T>(ProjectSetting<T> setting)`

Gets whether changing a setting requires the host application to restart.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.

**Returns:** The current restart-required flag.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-setrestartifchanged-1-electron2d-projectsetting-0-system-boolean"></a>
### `public static void SetRestartIfChanged<T>(ProjectSetting<T> setting, bool restart)`

Sets whether changing a setting requires the host application to restart.

**Type parameters**

- `T`: The non-null setting value type.

**Parameters**

- `setting`: The exact registered definition.
- `restart`: The new restart-required flag.

**Exceptions**

- `ArgumentNullException`: `setting` is `null`.
- `Collections.Generic.KeyNotFoundException`: `setting` is not registered.
- `InvalidOperationException`: A different definition owns the same name or a load is running.
- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: A property-list listener throws after the flag has changed.

<a id="m-electron2d-projectsettings-getchangedsettings"></a>
### `public static IReadOnlyList<string> GetChangedSettings()`

Gets setting names included in the pending or currently delivered change notification.

**Returns:** An immutable, distinct, ordinally sorted snapshot of pending and in-flight names. Delivered names without a new edit disappear from later queries when the flush finishes.

**Exceptions**

- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-checkchangedsettingsingroup-system-string"></a>
### `public static bool CheckChangedSettingsInGroup(string prefix)`

Checks whether any changed setting starts with a category prefix.

**Parameters**

- `prefix`: The ordinal, case-sensitive prefix to inspect. An empty prefix matches any changed name.

**Returns:** `true` when at least one changed setting starts with `prefix`.

**Exceptions**

- `ArgumentNullException`: `prefix` is `null`.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-load"></a>
### `public static void Load()`

Loads the project file and applies the enabled conventional and configured overrides. The effective disable policy and configured path are evaluated from the candidate document. See [automatic overrides](../components/project-settings.md#automatic-override-files).

**Exceptions**

- `IO.FileNotFoundException`: The project file does not exist.
- `IO.IOException`: A file cannot be read.
- `UnauthorizedAccessException`: A file cannot be read by the caller.
- `Text.DecoderFallbackException`: A file contains invalid UTF-8 bytes.
- `FormatException`: A document is malformed.
- `IO.InvalidDataException`: A registered value has the wrong type.
- `ArgumentOutOfRangeException`: A registered validator rejects a loaded value.
- `InvalidOperationException`: A re-entrant load or setting mutation is attempted.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** The complete candidate document and every registered typed value are validated before current state is replaced.
Successful loading clears unsaved-value tracking and any pending change notification.

<a id="m-electron2d-projectsettings-loadcustom-system-string"></a>
### `public static void LoadCustom(string path)`

Merges a custom configuration file into the current settings after full validation.

**Parameters**

- `path`: An operating-system, `res://`, or `user://` file path.

**Exceptions**

- `ArgumentNullException`: `path` is `null`.
- `ArgumentException`: `path` is empty or invalid.
- `IO.IOException`: The file cannot be read.
- `UnauthorizedAccessException`: The file cannot be read by the caller.
- `Text.DecoderFallbackException`: The file contains invalid UTF-8 bytes.
- `FormatException`: The document is malformed.
- `IO.InvalidDataException`: A registered value has the wrong type.
- `ArgumentOutOfRangeException`: A registered validator rejects a loaded value.
- `InvalidOperationException`: A re-entrant load or setting mutation is attempted.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** Values already unsaved before the merge remain unsaved because loading another document does not persist them.
Values supplied only by the loaded file are treated as persisted and do not add unsaved names.

<a id="m-electron2d-projectsettings-save"></a>
### `public static void Save()`

Saves the current document to [`ProjectSettings.ProjectFilePath`](ProjectSettings.md#p-electron2d-projectsettings-projectfilepath) using atomic replacement.

**Exceptions**

- `IO.IOException`: The file cannot be written or replaced.
- `UnauthorizedAccessException`: The caller cannot write the file.
- `IO.DirectoryNotFoundException`: The project directory no longer exists.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** A successful save applies the saved document and clears internal unsaved-value tracking. Change-notification names remain until
[`ProjectSettings.FlushChanges`](ProjectSettings.md#m-electron2d-projectsettings-flushchanges) completes; a failed save preserves both states.

<a id="m-electron2d-projectsettings-savecustom-system-string"></a>
### `public static void SaveCustom(string path)`

Saves the current document to an explicit file using atomic replacement.

**Parameters**

- `path`: An operating-system, `res://`, or `user://` file path.

**Exceptions**

- `ArgumentNullException`: `path` is `null`.
- `ArgumentException`: `path` is empty or invalid.
- `IO.IOException`: The file cannot be written or replaced.
- `UnauthorizedAccessException`: The caller cannot write the file.
- `IO.DirectoryNotFoundException`: The destination directory does not exist.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** A successful save applies the saved document and clears internal unsaved-value tracking. Change-notification names remain until
[`ProjectSettings.FlushChanges`](ProjectSettings.md#m-electron2d-projectsettings-flushchanges) completes; a failed save preserves both states.

<a id="m-electron2d-projectsettings-flushchanges"></a>
### `public static bool FlushChanges()`

Raises one coalesced [`ProjectSettings.SettingsChanged`](ProjectSettings.md#e-electron2d-projectsettings-settingschanged) notification when changes are pending.

**Returns:** `true` when a pending batch was consumed, even without listeners; otherwise `false`.

**Exceptions**

- `ObjectDisposedException`: The registry is disposing or disposed.
- `Exception`: An event handler throws.

**Remarks:** Callbacks run outside the registry lock. A flush during delivery returns false and leaves new edits queued. A validator cannot consume a pending batch while validating a load or registration.

<a id="m-electron2d-projectsettings-globalizepath-system-string"></a>
### `public static string GlobalizePath(string path)`

Converts a virtual or ordinary path to an absolute native operating-system path.

**Parameters**

- `path`: A nonempty path, optionally beginning with `res://` or `user://`.

**Returns:** An absolute normalized path.

**Exceptions**

- `ArgumentNullException`: `path` is `null`.
- `ArgumentException`: `path` is empty or invalid.
- `UnauthorizedAccessException`: A virtual path escapes its configured root.
- `NotSupportedException`: `path` uses an unknown virtual-path scheme.
- `ObjectDisposedException`: The registry is disposing or disposed.

**Remarks:** Virtual paths are lexically confined to their configured roots and reject parent traversal. This method does not
resolve symbolic links and is not a filesystem security sandbox.

<a id="m-electron2d-projectsettings-localizepath-system-string"></a>
### `public static string LocalizePath(string path)`

Converts an ordinary path inside a configured root to a virtual project or user path.

**Parameters**

- `path`: A nonempty operating-system or already virtual path.

**Returns:** A `res://` or `user://` path when contained by a configured root; otherwise an absolute native path.

**Exceptions**

- `ArgumentNullException`: `path` is `null`.
- `ArgumentException`: `path` is empty or invalid.
- `NotSupportedException`: `path` uses an unknown virtual-path scheme.
- `ObjectDisposedException`: The registry is disposing or disposed.

<a id="m-electron2d-projectsettings-findprojectroot-system-string"></a>
### `public static string FindProjectRoot(string startPath)`

Searches an existing directory and its parents for [`ProjectSettings.ProjectFileName`](ProjectSettings.md#f-electron2d-projectsettings-projectfilename).

**Parameters**

- `startPath`: An existing directory or file-system entry whose containing directory starts the search.

**Returns:** The absolute directory containing the nearest project file.

**Exceptions**

- `ArgumentNullException`: `startPath` is `null`.
- `ArgumentException`: `startPath` is empty or invalid.
- `IO.DirectoryNotFoundException`: The starting location does not exist.
- `IO.FileNotFoundException`: No project file exists at or above the starting location.

<a id="m-electron2d-projectsettings-getpropertydescriptors"></a>
### `protected override IEnumerable<PropertyDescriptor> GetPropertyDescriptors()`

Returns the typed properties exposed to tooling before validation.

**Returns:** The descriptor sequence. The base sequence exposes identity, lifetime, and translation state.

**Remarks:** Overrides append or replace descriptors; they must not yield null entries.

<a id="m-electron2d-projectsettings-validatedisposal"></a>
### `protected override void ValidateDisposal()`

Validates caller-specific disposal preconditions before this caller attempts the disposal transition.

**Remarks:** This method can run concurrently in multiple callers and can race with another caller starting disposal.
Overrides must therefore be side-effect-free and tolerate repeated execution.

<a id="m-electron2d-projectsettings-dispose-system-boolean"></a>
### `protected override void Dispose(bool disposing)`

Releases resources owned by a derived class.

**Parameters**

- `disposing`: `true` when called from [`ElectronObject.Dispose`](ElectronObject.md#m-electron2d-electronobject-dispose).

**Remarks:** Overrides release managed resources when `disposing` is true and then call the base implementation.

## Event Descriptions

<a id="e-electron2d-projectsettings-settingschanged"></a>
### `public static event Action<ProjectSettingsRegistry> SettingsChanged`

Occurs when this registry flushes a batch of setting changes.

**Remarks:** Delivery is synchronous on the flushing thread. Changes queued during delivery are retained for the next flush. Engine flushes the process-wide registry after a successful process callback. Handler exceptions propagate and consume only the batch being delivered.

## Constant Descriptions

<a id="f-electron2d-projectsettings-projectfilename"></a>
### `public const string ProjectFileName = "project.e2d"`

Gets the conventional project settings file name.

<a id="f-electron2d-projectsettings-overridefilename"></a>
### `public const string OverrideFileName = "override.cfg"`

Gets the conventional optional runtime override file name.

<a id="f-electron2d-projectsettings-projectdatadirectoryname"></a>
### `public const string ProjectDataDirectoryName = ".electron2d"`

Gets the project-local directory name reserved for generated engine data.

## Inherited API

Public and protected members inherited from [ElectronObject](ElectronObject.md). Their lifecycle and error contracts remain applicable unless this page states an override.

## Lifecycle and threading

All public static registry operations preserve internal state under concurrency. Value/metadata transitions and document swaps are linearized by one lock. User validators run synchronously on caller threads and must themselves be deterministic, thread-safe, and free of registry mutations. Serialization, validators, file I/O, snapshots, and path operations may allocate/block and are not frame-hot APIs. Scalar/string setting definitions cache their most recently decoded representation; Engine timing reads therefore remain allocation-free after warm-up. Mutable reference values are never returned from that cache.

Isolated instances dispose their owned document and clear subscribers/state. The process singleton rejects disposal. Disposal during an active load validator is rejected so the transaction cannot be invalidated re-entrantly.

## Verification and known limitations

The executable harness covers malformed definitions/features/paths, exact registration identity, built-ins, mutable snapshot isolation, validators and rollback, initial/revert behavior, metadata/property discovery and post-commit callback failure, override precedence/current/custom features, changed groups/version/no-op writes, event coalescing/re-entry/failure, OS/virtual path round trips/traversal, root discovery, save/load/override/late registration, failed I/O preservation, re-entrant validator rejection, concurrency, reconfiguration, disposal, Engine feature lookup/event flushing, and warmed zero-allocation Engine frames. `LocalizationProjectSettingsTests` checks locale and pseudolocalization defaults, persistence, validation, startup sampling, fallback selection and live transform reload.

`PhysicsInterpolationTests` verifies the typed interpolation setting's key/default, exact registration, isolated project-file round trip and SceneTree startup sampling. Native canvas and camera pixels run through the same setting on Linux dummy compatibility and Wayland compatibility/GPU.

Tests do not prove crash durability on every filesystem, symbolic-link confinement, editor presentation, packed exports, or unavailable domain settings.

<a id="inputuihome"></a><a id="inputuiend"></a>
### `InputUIHome` and `InputUIEnd`

Permanent typed `input/ui_home` and `input/ui_end` definitions use one default binding each, Key.Home and Key.End. They participate in every registry, explicit InputMap loading and typed project-file round trips; live actions remain ordinary rebindable InputMap data. Slider consumes exact matching presses as MinValue/MaxValue requests through Range. Adding these defaults does not claim an implemented text caret or Font renderer.

## Button and tooltip settings

| Definition | Stored key and default |
| --- | --- |
| `public static ProjectSetting<InputActionSettings> InputUIAccept { get; }` | input/ui_accept: Enter, keypad Enter, Space and gamepad A on every device. |
| `public static ProjectSetting<InputActionSettings> InputUIColorPickerDeletePreset { get; }` | input/ui_colorpicker_delete_preset: Delete and gamepad X on every device; focused color swatch removal. |
| `public static ProjectSetting<InputActionSettings> InputUICancel { get; }` | input/ui_cancel: Escape and gamepad B on every device. |
| `public static ProjectSetting<InputActionSettings> InputUISelect { get; }` | input/ui_select: Space and gamepad Y on every device. |
| `public static ProjectSetting<InputActionSettings> InputUIPageUp { get; }` | input/ui_page_up: Page Up. |
| `public static ProjectSetting<InputActionSettings> InputUIPageDown { get; }` | input/ui_page_down: Page Down. |
| `public static ProjectSetting<InputActionSettings> InputUIMenu { get; }` | input/ui_menu: Menu key. |
| `public static ProjectSetting<int> IncrementalSearchMaxIntervalMsec { get; }` | gui/timers/incremental_search_max_interval_msec: 2000 ms, nonnegative; ItemList reads the active override for incremental search. |
| `public static ProjectSetting<double> ButtonShortcutFeedbackHighlightTime { get; }` | gui/timers/button_shortcut_feedback_highlight_time: 0.2 seconds, finite and positive. |
| `public static ProjectSetting<double> TooltipDelaySeconds { get; }` | gui/timers/tooltip_delay_sec: 0.5 seconds, finite and nonnegative. |
| `public static ProjectSetting<Vector2> TooltipPositionOffset { get; }` | display/mouse_cursor/tooltip_position_offset: (10,10), finite. |
| `public static ProjectSetting<int> DefaultScrollDeadzone { get; }` | gui/common/default_scroll_deadzone: 0 logical pixels, signed values retained; sampled by each new ScrollContainer. |
| `public static ProjectSetting<int> DefaultGUIDragThreshold { get; }` | gui/common/drag_threshold: 10 logical pixels, signed values retained; sampled by each new Viewport. |

These definitions are permanently registered alongside other built-in typed settings. InputUIAccept participates in initial InputMap construction and explicit project-action reload. A button samples its feedback duration on first shortcut activation; the tooltip host samples delay when scheduling and offset when placing content, using active feature overrides. Durations are unscaled frame seconds, and offset is in root viewport pixels. Invalid values fail before replacing the stored setting.


<a id="audiobusactivity"></a>
## Audio bus activity settings

| Signature | Key and default |
| --- | --- |
| `public static ProjectSetting<float> AudioBusesChannelDisableThresholdDB { get; }` | audio/buses/channel_disable_threshold_db; -60 dB. |
| `public static ProjectSetting<float> AudioBusesChannelDisableTime { get; }` | audio/buses/channel_disable_time; 2 seconds. |
| `public static ProjectSetting<string> AudioBusesDefaultBusLayout { get; }` | audio/buses/default_bus_layout; res://default_bus_layout.e2dres, applied before startup/autoplay. |

<a id="audiobuseschanneldisablethresholddb"></a>
### AudioBusesChannelDisableThresholdDB

Typed built-in threshold for unused stereo bus activity. Registry validation accepts finite decibels. The actual native output preparation converts it to a linear peak threshold; unused pairs below it stop normal effects after the timeout. Active sources and upstream sends retain usage. Capture and other ProcessSilence hooks continue to execute on inactive buses.

<a id="audiobuseschanneldisabletime"></a>
### AudioBusesChannelDisableTime

Typed built-in nonnegative finite timeout in seconds, read during output preparation and counted using actual mix frames. Zero permits expiry on the next unused silent quantum. Values that cannot produce a representable native frame duration reject at preparation. Edits apply after native output closes/reopens; existing prepared state retains its settings. AudioEffectTests checks defaults, invalid registry values, native silent-source usage, tail expiry and configuration restoration.


## AudioGeneralDefaultPlaybackType

`public static ProjectSetting<AudioDefaultPlaybackType> AudioGeneralDefaultPlaybackType { get; }` registers `audio/general/default_playback_type`, default Stream=0. Sample=1 selects native finite buffers for sample-capable streams and falls back to streaming otherwise. Undefined values reject; .web overrides retain the existing feature-override mechanism/platform gate. [AudioDefaultPlaybackType](AudioDefaultPlaybackType.md) has a distinct value set from the per-request server selector.

## Multiline undo timeout

`TextEditIdleDetectSeconds` registers `gui/timers/text_edit_idle_detect_sec` as a `ProjectSetting<double>`. Each new TextEdit or CodeEdit samples the effective value on construction. The default is three seconds and the value must be finite and positive. See [interactive undo](../components/multiline-editing.md#undo-for-interactive-edits).

## Text editing actions

The `InputUIText*`, `InputUICopy`, `InputUICut`, `InputUIPaste`, `InputUIUndo`, `InputUIRedo` and `InputUISwapInputDirection` permanent typed InputActionSettings entries provide the default [LineEdit](LineEdit.md) keyboard actions. Their stored definitions participate in the existing InputMap transaction and can be remapped by a project. Shift extends caret movement after matching without Shift. LineEditTests exercises submission, movement, deletion and history on the prepared scene GUI path.

## Native stream connection timeouts

`public static ProjectSetting<int> TCPConnectTimeoutSeconds { get; }` maps `network/limits/tcp/connect_timeout_seconds`; `public static ProjectSetting<int> UDSConnectTimeoutSeconds { get; }` maps `network/limits/unix/connect_timeout_seconds`. Both start at 30 seconds, reject negative values and are permanent typed settings sampled on a new ConnectToHost attempt. StreamPeerSocket.Poll enforces the captured deadline; later registry changes do not retime an active attempt. NetworkingTests verifies actual connection/poll behavior. Full I/O blocking is separate from this connection deadline.

## Default audio bus layout

`public static ProjectSetting<string> AudioBusesDefaultBusLayout { get; }` defines audio/buses/default_bus_layout, initially `res://default_bus_layout.e2dres`. The retained registry registers it as a built-in basic setting. Empty or missing paths preserve existing buses; Engine.Start/Run apply a valid typed AudioBusLayout archive before initialization/autoplay, including active feature overrides. Invalid/corrupt files report startup failure. File-owned effects remain retained by the applied configuration. See [saved bus layouts](../components/audio-playback.md#saved-bus-layouts).

`public static ProjectSetting<InputActionSettings> InputUICloseDialog { get; }` permanently defines input/ui_close_dialog independently of input/ui_cancel. Its typed InputMap definition defaults to Escape and adds Command-W on macOS; project reload and feature overrides follow the existing input-action contracts. AcceptDialog uses exact, non-echo activation.

`public static ProjectSetting<System.Int32> SwapCancelOK { get; }` defines gui/common/swap_cancel_ok with validated values Auto (0, default), Cancel First (1) and OK First (2). AddCancelButton samples the effective definition when creating each button; explicit settings override the DisplayServer platform convention.

Six typed InputUIFileDialog definitions supply independently rebindable file browser actions through the existing runtime registry and InputMap builtin loader. See the [file-dialog component](../components/file-dialogs.md) for its exercised flow and limits.

## File-browser input definitions

| Complete declaration | Contract |
| --- | --- |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUIFileDialogDelete { get;  }` | Defines Delete for the file browser's recoverable trash command. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUIFileDialogFind { get;  }` | Defines Command/Control-F for the filename filter. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUIFileDialogFocusPath { get;  }` | Defines Command/Control-L for the current path field. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUIFileDialogRefresh { get;  }` | Defines F5 for file-browser refresh. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUIFileDialogShowHidden { get;  }` | Defines H for toggling hidden files. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUIFileDialogUpOneLevel { get;  }` | Defines Backspace for file-browser parent navigation. |

The [code-authoring slice](../components/code-authoring.md) registers typed InputUITextCompletionQuery (Ctrl+Space), InputUITextCompletionAccept (Tab/Enter/keypad Enter), InputUITextCompletionReplace (Shift variants), InputUITextIndent/InputUITextDedent (Tab/Shift+Tab), InputUITextNewlineBlank (command+Enter) and InputUITextNewlineAbove (command+Shift+Enter). InputUITextNewline additionally accepts Shift+Enter and Shift+keypad Enter. Commands execute through InputMap remapping.

## Code-authoring input definitions

| Complete declaration | Contract |
| --- | --- |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextCompletionAccept { get;  }` | Defines the default ui_text_completion_accept keyboard action. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextCompletionQuery { get;  }` | Defines the default ui_text_completion_query keyboard action. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextCompletionReplace { get;  }` | Defines the default ui_text_completion_replace keyboard action. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextDedent { get;  }` | Defines the default ui_text_dedent keyboard action. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextIndent { get;  }` | Defines the default ui_text_indent keyboard action. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextNewlineAbove { get;  }` | Defines the default ui_text_newline_above keyboard action. |
| `public static Electron2D.ProjectSetting<Electron2D.InputActionSettings> InputUITextNewlineBlank { get;  }` | Defines the default ui_text_newline_blank keyboard action. |

Graph controls consume the permanent `InputUIGraphDuplicate`, `InputUIGraphDelete`, `InputUIGraphFollowLeft` and `InputUIGraphFollowRight` settings through InputMap. The registry is initialized after all typed definitions, including definitions in partial source files. Follow shortcuts use Alt on macOS and CommandOrControl elsewhere; feature overrides retain the existing registry protocol.

| Graph action declaration | Default |
| --- | --- |
| `public static ProjectSetting<InputActionSettings> InputUIGraphDuplicate { get; }` | CommandOrControl+D |
| `public static ProjectSetting<InputActionSettings> InputUIGraphDelete { get; }` | Delete |
| `public static ProjectSetting<InputActionSettings> InputUIGraphFollowLeft { get; }` | Alt+Left on macOS; CommandOrControl+Left elsewhere |
| `public static ProjectSetting<InputActionSettings> InputUIGraphFollowRight { get; }` | Alt+Right on macOS; CommandOrControl+Right elsewhere |


### `Physics2DDefaultConstraintBias`

`public static ProjectSetting<float> Physics2DDefaultConstraintBias { get; }` exposes physics/2d/solver/default_constraint_bias, initial 0.2, accepting only finite [0,1]. Each new physics space samples its current feature override. Existing spaces retain their captured value; PhysicsServer.SpaceSetConstraintDefaultBias changes one live space. Joint.Bias=0 inherits that space value. The registry includes the setting as a built-in key and preserves it through project settings storage.

<a id="physics2dsleepthresholdlinear"></a>
<a id="physics2dsleepthresholdangular"></a>
<a id="physics2dtimebeforesleep"></a>
### Physics2DSleepThresholdLinear, Physics2DSleepThresholdAngular and Physics2DTimeBeforeSleep

Each is a `public static ProjectSetting<float>` get-only key:

| Key | Storage name | Default / units |
| --- | --- | --- |
| `Physics2DSleepThresholdLinear` | `physics/2d/sleep_threshold_linear` | 2 scene units/s |
| `Physics2DSleepThresholdAngular` | `physics/2d/sleep_threshold_angular` | 0.13962634 rad/s |
| `Physics2DTimeBeforeSleep` | `physics/2d/time_before_sleep` | 0.5 s |

Values must be finite and nonnegative; positive linear values must remain nonzero
after backend unit conversion. New worlds sample current feature overrides. Existing
worlds preserve captured values; use the corresponding PhysicsServer.SpaceSetBody...
operations to change them. Zero speed thresholds disable automatic sleep, while
zero time permits it after a positive quiet interval. CPU and independent resident
GPU creation share the same capture helper. PhysicsSleepPolicyTests verifies capture,
new/existing world distinction and live behavior.

## Contact correction defaults

<a id="physics2ddefaultcontactbias"></a>
`public static ProjectSetting<float> Physics2DDefaultContactBias { get; }` defines
`physics/2d/solver/default_contact_bias`, default 0.8, finite in [0,1].

<a id="physics2dcontactmaxallowedpenetration"></a>
`public static ProjectSetting<float> Physics2DContactMaxAllowedPenetration { get; }`
defines `physics/2d/solver/contact_max_allowed_penetration`, default 0.3 scene units.
It accepts finite nonnegative distances within the backend range; nonzero values
must survive conversion. Both are registered built-ins and support feature overrides.
Each world captures current values at construction. Existing worlds use the typed
[PhysicsServer](PhysicsServer.md#world-contact-correction) setters instead. Shape zero
bias inherits the world; slack controls correction only, not contact creation.

<a id="physics2dsolveriterations"></a>
## `Physics2DSolverIterations`

`public static ProjectSetting<int> Physics2DSolverIterations { get; }` is the
registered built-in `physics/2d/solver/solver_iterations`, default sixteen. It accepts
positive integers and supports feature overrides. New CPU and independent GPU worlds
capture it; existing worlds retain their count until their typed world setter is
called. The count controls contact/joint sweeps, not time substeps. See
[PhysicsServer](PhysicsServer.md#solver-iteration-count) for semantics and errors.

## Contact history defaults

<a id="physics2dcontactrecycleradius"></a>
`public static ProjectSetting<float> Physics2DContactRecycleRadius { get; }` defines
`physics/2d/solver/contact_recycle_radius`, default one scene unit.

<a id="physics2dcontactmaxseparation"></a>
`public static ProjectSetting<float> Physics2DContactMaxSeparation { get; }` defines
`physics/2d/solver/contact_max_separation`, default 1.5 scene units.

Both registered built-ins support feature overrides and are sampled by new CPU and
independent GPU worlds. Existing worlds retain their values until changed through
[PhysicsServer](PhysicsServer.md#contact-history-limits). Values must be finite and
nonnegative with representable squared distances; positive backend squares cannot
underflow to zero. Zero radius disables history reuse; zero maximum separation
retains only cached contacts without positive normal gap or tangential drift.


## Root physics picking

`public static ProjectSetting<bool> PhysicsObjectPicking { get; }` represents
`physics/common/enable_object_picking`, default true. SceneTree activation samples
its feature-resolved value for a root Viewport whose picking property has not been
explicitly authored. The supplied root object's explicit value takes precedence.
Already active roots and ordinary child viewports are unaffected by later project
edits. Each registry registers the definition with ordinary typed metadata and
persistence. See [Physics picking](../components/physics-picking.md).

## Physics diagnostic keys

| Key | Typed member | Default and consumer |
| --- | --- | --- |
| `debug/shapes/collision/shape_color` | `ProjectSetting<Color> DebugCollisionShapeColor` | Finite `(0, .6, .7, .42)`, sampled by new CollisionShape nodes and SceneTree instances with feature overrides. |
| `debug/shapes/collision/draw_2d_outlines` | `ProjectSetting<bool> DebugCollisionDrawOutlines` | `true`; filled Shape drawing adds opaque one-pixel outlines. Applies on next recording, requiring redraw for existing commands. |

| `debug/shapes/collision/contact_color` | `ProjectSetting<Color> DebugCollisionContactColor` | Finite `(1, .2, .1, .8)`, sampled by each new SceneTree with feature overrides. |
| `debug/shapes/collision/max_contacts_displayed` | `ProjectSetting<int> DebugCollisionMaxContacts` | Nonnegative, default `10000`; sampled by each new tree. Counts boundary-point markers per space, with zero disabling capture. |

All four keys use the existing typed persistence/override registry and are not basic
settings. [Physics diagnostics](../components/physics-debug.md) documents their
consumers and native verification. Each penetrating manifold contributes up to two
points. Storage is prepared when diagnostics are enabled; addressability or memory
limits reject preparation. Editing these two settings does not alter existing trees.

<a id="workerpoolmaxthreads"></a>
### `public static ProjectSetting<int> WorkerPoolMaxThreads { get; }`

Defines `threading/worker_pool/max_threads`, default -1. Positive values explicitly select a worker count. The first WorkerThreadPool submission samples feature overrides; later setting changes do not resize a running pool.

<a id="workerpoollowprioritythreadratio"></a>
### `public static ProjectSetting<float> WorkerPoolLowPriorityThreadRatio { get; }`

Defines `threading/worker_pool/low_priority_thread_ratio`, default .5, finite zero through one. Ordinary slots are clamp(floor(workers * ratio), 1, max(1, workers - 1)). High-priority work may use every worker; callbacks already running are not interrupted.

<a id="workerpoolmaxpendingtasks"></a>
### `public static ProjectSetting<int> WorkerPoolMaxPendingTasks { get; }`

Defines `threading/worker_pool/max_pending_tasks`, default 1024, positive only. The pool prepares this many reusable task/group records and worker-count times this capacity in each queue before dispatch. Completed IDs retain capacity until waited. Excess submissions reject atomically; checked queue-size overflow rejects startup. This is the preparation extension under ADR 0014/0104.

## Navigation worker defaults

The named Boolean keys navigation/world/map_use_async_iterations and navigation/world/region_use_async_iterations default true. New navigation identities sample them with feature overrides; existing identities retain their selected policies until changed through NavigationServer. Threaded browser prerequisites remain explicit.

The permanent `ProjectSettings.RootNodeLayoutDirection` integer selector accepts only 0 application locale, 1 LTR, 2 RTL and 3 system UI locale (default 0). `ForceRightToLeftLayoutDirection` is a permanent boolean, default false. Both support save/load and feature overrides and are sampled independently for each SceneTree before entry. Explicit node LTR/RTL choices override forced policy; other modes are forced RTL when enabled. Global project edits affect subsequent trees, while detached nodes read current settings. [ProjectLayoutDirectionTests](../../tests/Electron2D.Tests/ProjectLayoutDirectionTests.cs) and native [ProjectLayoutDirectionNativeTests](../../tests/Electron2D.Tests/ProjectLayoutDirectionNativeTests.cs) verify the executable profile.

<a id="physics2dengine"></a>
### `public static ProjectSetting<string> Physics2DEngine { get; }`

Defines `physics/2d/physics_engine`, default `DEFAULT`. Nonempty, non-whitespace exact names are persisted and may be loaded before a provider registers. Resolution occurs when an implicit world is captured; an unknown name rejects then. `DEFAULT` captures the manager's current priority-selected implementation. Names are case-sensitive and not trimmed. Caller parameterless World/SpaceCreate remain CPU; explicit selections remain independent.

<a id="physics2dallowcpufallback"></a>
### `public static ProjectSetting<bool> Physics2DAllowCPUFallback { get; }`

Defines `physics/2d/allow_cpu_fallback`, default false. Implicit worlds capture its active feature override with their implementation. It permits only built-in GPU capability/native-load startup fallback, exposes requested/actual identity and the cause, and never replays a begun GPU step or catches registered-provider errors. Later project changes do not reconfigure existing worlds. [Selection checks](../components/physics-backends.md#project-physics-selection) cover persistence, feature capture, startup and native rendering.

<a id="physics2drunonseparatethread"></a>
### `public static ProjectSetting<bool> Physics2DRunOnSeparateThread { get; }`

Defines `physics/2d/run_on_separate_thread`, default false. New World runtimes capture feature overrides before lazy startup; raw spaces capture them at creation. True selects one retained numerical thread with a join before owner publication. Queries, authoring, factories, lifecycle and gameplay callbacks retain their owner. Hosts without this thread capability reject true. The [complete setting contract](../components/physics-thread.md#complete-setting-contract-2026-10-21) verifies both policies/features, aliases, independent NVIDIA GPU, strict denied-GPU/observable CPU fallback, public-provider dispatch, failures, joined retirement and zero warmed managed bytes in current CLR/strict NativeAOT profiles. Full numerical, native allocation, foreign and performance acceptance remain separate.


Built-in MSAA and LCD subpixel settings retain compiled JSON metadata for hosts
with JSON reflection disabled. The public PhysicsNetwork startup check initializes
the complete registry and round-trips both enum schemas before its process run.
This verifies ordinary reflection-disabled managed execution, not a NativeAOT publish.

## WebP codec settings

The built-in `ProjectSettings.WebPCompressionMethod` and `WebPLosslessCompressionFactor` definitions default to 2 and 25, with ranges 0–6 and finite 0–100. Every independent registry registers them too. They control executable cold image saving and support ordinary typed persistence and feature overrides. See [WebP saving](../components/image-webp.md).


Mounted res:// resources now share [resource pack resolution](../components/resource-packs.md). PCK/ZIP overlays, synthetic directories, read-only packed metadata, relative scene dependencies and bitmap-font pages use the mounted bytes. Ordinary absolute paths and user:// retain physical access. Cached resources keep their normal cache-mode policy.

`LoadResourcePack(string pack, bool replaceFiles = true, long offset = 0)` and `LoadResourcePack(string pack, ReadOnlySpan<byte> decryptionKey, bool replaceFiles = true, long offset = 0)` mount process-wide overlays transactionally. The default key is 32 zero bytes; explicit keys are copied. False means invalid/unreadable/unsupported pack; invalid arguments throw. Sparse/delta export formats remain unsupported.

<a id="moviewritervideoquality"></a>
### `public static ProjectSetting<float> MovieWriterVideoQuality { get; }`

Projects editor/movie_writer/video_quality. Nonbasic, default 0.75, finite 0..1 inclusive; invalid values reject before mutation. Supports registry serialization and feature overrides. AVI samples it at Begin, clamps values below 0.01 to the JPEG encoder's minimum quality, and remains lossy at 1. OGV maps the complete range to Theora quality 0..63. PNG is lossless and ignores it.

<a id="moviewriteraudiobitdepth"></a>
### `public static ProjectSetting<int> MovieWriterAudioBitDepth { get; }`

Projects editor/movie_writer/audio_bit_depth. Nonbasic, default 16; only 16 or 32 is accepted. Supports registry serialization and feature overrides. AVI samples it at Begin; 16-bit output uses signed Int32 high bits and 32-bit output preserves the full mixed PCM. PNG/WAV always writes 32-bit PCM. Invalid values throw ArgumentOutOfRangeException without mutation.

<a id="moviewriterogvaudioquality"></a>
### `public static ProjectSetting<float> MovieWriterOGVAudioQuality { get; }`

Projects editor/movie_writer/ogv/audio_quality. Nonbasic, finite -0.1..1 inclusive, default 0.5. Invalid values reject before mutation (nonfinite JSON values throw ArgumentException). Normal serialization and feature overrides apply. Sampled at OGV Begin; controls Vorbis VBR quality and is independent of AVI PCM depth.

<a id="moviewriterogvencodingspeed"></a>
### `public static ProjectSetting<int> MovieWriterOGVEncodingSpeed { get; }`

Projects editor/movie_writer/ogv/encoding_speed. Nonbasic, default 4, range 1..4 inclusive. Higher values encode faster with less efficient compression; the selected level is capped at the codec's queried maximum. Invalid values throw ArgumentOutOfRangeException before mutation. Serialization and feature overrides apply; OGV samples it at Begin.

<a id="moviewriterogvkeyframeinterval"></a>
### `public static ProjectSetting<int> MovieWriterOGVKeyframeInterval { get; }`

Projects editor/movie_writer/ogv/keyframe_interval. Nonbasic, default 64, range 1..1024 inclusive, measured in recorded video frames. OGV sets the actual maximum forced interval, including non-powers of two; spontaneous earlier keyframes are allowed. Invalid values throw ArgumentOutOfRangeException before mutation. Serialization and feature overrides apply; sampled at Begin.

<a id="moviewriterfps"></a>
### `public static ProjectSetting<int> MovieWriterFPS { get; }`

Nonbasic editor/movie_writer/fps setting, default 60 and positive Int32 values. Engine.RunMovie/RunMovieAsync sample its active feature override before startup. Explicit recording Run, RunAsync, RunProject and RunProjectAsync FPS arguments retain precedence, including their optional 60 FPS default. Invalid nonpositive assignments reject.

<a id="moviewriterfile"></a>
### `public static ProjectSetting<string> MovieWriterFile { get; }`

Nonbasic editor/movie_writer/movie_file setting, default empty. Configured movie entry points sample its active feature override; a blank value fails before reservation/ownership. Paths use the existing recording output resolution and GetWriteMoviePath retains the requested string. Explicit recording paths retain precedence. Setting this value alone does not turn an ordinary window run into a recording.

<a id="moviewriterdisablevsync"></a>
### `public static ProjectSetting<bool> MovieWriterDisableVSync { get; }`

Nonbasic editor/movie_writer/disable_vsync setting, default false. Every recording entry point samples its feature override before startup. True retains the Disabled presentation request before renderer creation; unsupported native presentation follows DisplayServer fallback. False leaves the backend default. This request is scoped to the recording's display lifetime and does not change persisted settings or a later ordinary window. Scene code can subsequently request another mode through DisplayServer. This is a presentation request, not a guarantee about physical compositor timing.

<a id="nodenamenumberseparator"></a>
### `public static ProjectSetting<int> NodeNameNumberSeparator { get; }`

Defines `editor/naming/node_name_num_separator` with default 0 and accepted values
0 through 3: none, space, underscore and dash. Node insertion with readable names
and collision renaming sample active feature overrides when resolving the next
collision. Existing names stay unchanged. Every independent project registry
registers the same built-in definition; invalid values reject before mutation.
The setting participates in ordinary project persistence. See [child names](../components/scene-hierarchy.md#child-name-collisions).

AudioVideoDelayCompensationMSEC registers audio/video/video_delay_compensation_ms as an advanced stored Int32 key, default zero. Video Play samples its active feature override; positive values delay picture presentation relative to embedded audio.

Registered `shader_globals/name` definitions use [GlobalShaderParameterSettings<T>](GlobalShaderParameterSettings.Generic.md) with exact numeric carriers, copied matrices or image-path strings. Rendering-session preparation samples active features before scene Ready and owns loaded images through shutdown; later setting edits apply to the next session. Headless configuration authoring remains independent of a renderer. See [project global behavior](../components/global-shader-parameters.md#project-authored-globals).

## Low-processor startup settings

| Complete declaration | Key and default |
| --- | --- |
| `public static ProjectSetting<bool> LowProcessorMode { get; }` | application/run/low_processor_mode; false. |
| `public static ProjectSetting<int> LowProcessorModeSleepUsec { get; }` | application/run/low_processor_mode_sleep_usec; 6900 microseconds. |

<a id="lowprocessormode"></a>
### LowProcessorMode

Effective feature overrides are sampled before each owned window becomes ready, initializing OS.LowProcessorUsageMode. Later project edits configure the next session; change the OS property to affect the current loop.

<a id="lowprocessormodesleepusec"></a>
### LowProcessorModeSleepUsec

Effective nonnegative microseconds initialize OS.LowProcessorUsageModeSleepUsec before readiness. Negative project values fail validation; zero is valid. Ordinary typed persistence and feature overrides apply. See [the executing renderer and host workflow](../components/low-processor-rendering.md).

## Navigation agent diagnostic keys

All three definitions are nonbasic typed settings with restart-if-changed metadata, registered by every ProjectSettingsRegistry. The retained navigation service samples their effective feature overrides on first agent diagnostics use. Later project edits require process restart to affect that retained configuration. Existing source/project persistence applies.

| Key | Typed static definition | Default and validation |
| --- | --- | --- |
| `debug/shapes/navigation/2d/enable_agent_paths` | `ProjectSetting<bool> NavigationDebugAgentPaths` | True; permits explicitly enabled agents to draw. |
| `debug/shapes/navigation/2d/agent_path_color` | `ProjectSetting<Color> NavigationDebugAgentPathColor` | Opaque red; finite components. |
| `debug/shapes/navigation/2d/agent_path_point_size` | `ProjectSetting<float> NavigationDebugAgentPathPointSize` | Four canvas units; finite and nonnegative. |

These settings drive [agent path drawing](NavigationAgent.md#path-diagnostics), independently of global map diagnostics and SceneTree.DebugNavigationHint. Custom agent style selection retains its own line/point rules. Fresh-process tests load saved base values and feature overrides into real retained drawing. Source: [ProjectSettings.NavigationDebug.cs](../../src/Core/Config/ProjectSettings.NavigationDebug.cs).

The nine pseudolocalization keys feed the verified [Unicode pseudolocalization](../components/localization.md#unicode-pseudolocalization) policy: startup samples enablement and eight transforms; explicit reload preserves the runtime switch and publishes one notification after applying the transforms. Cached outputs are valid only for their actual transform values.

<a id="autoacceptquit"></a>
<a id="quitongoback"></a>
## Initial window quit policies

`public static ProjectSetting<bool> AutoAcceptQuit { get; }` and `public static ProjectSetting<bool> QuitOnGoBack { get; }` register independent basic boolean settings under `application/config/auto_accept_quit` and `application/config/quit_on_go_back`. Both default to true. Current feature overrides are sampled at SceneTree construction before scene Ready; edits affect subsequent trees. Live tree policies remain independently writable. Neither setting immediately closes a window. See [system back navigation](../components/window-runtime.md#system-back-navigation).

## Frame-delta startup setting

| Complete declaration | Key and default |
| --- | --- |
| `public static ProjectSetting<bool> DeltaSmoothing { get; }` | application/run/delta_smoothing; true. |

### DeltaSmoothing

Advanced stored Boolean registered in each project registry. Ordinary save/load/reset and feature overrides apply. Engine.Run/RunAsync sample its effective value into OS.DeltaSmoothing before readiness on every startup. Later project edits configure the next run; change the OS property for the current loop. Manual embedding does not reset OS policy from project configuration. See [host delta smoothing](../components/host-delta-smoothing.md).

## Native line-breaking startup setting

| Complete declaration | Key and default |
| --- | --- |
| `public static ProjectSetting<int> LineBreakingStrictness { get; }` | internationalization/locale/line_breaking_strictness; 0 Auto, 1 Loose, 2 Normal, 3 Strict. |

### LineBreakingStrictness

Advanced stored definition, registered with restart-required metadata in every independent project registry. Invalid values reject before base/feature mutation; ordinary persistence and reset apply. The process registry's effective feature value is captured on the first nonempty native line-boundary request. Later changes require process restart. Supplied option-bearing language tags retain their native options instead of receiving the default. Auto forwards the locale unchanged. [The executing text component](../components/line-breaking-strictness.md) records source lifetime, native cache, consumers, tests and platform limits.

## Host platform integration

Host feature tags now share OS.AddHostFeatures: platform and device family, pointer bitness, process architecture/family, managed runtime/scalar precision, template build role and supported thread profile. Query matching and override precedence retain the existing normalized case-insensitive policy. Runtime custom activation remains explicit after settings save/load. OS adds live service observations to its own query; default registry overrides remain host/custom and an explicit feature list retains full caller control.

## AccessibilitySupport

<a id="accessibilitysupport"></a>
`public static ProjectSetting<AccessibilitySupport> AccessibilitySupport { get; }` defines `accessibility/general/accessibility_support`, default Auto, valid values Auto/Always/Disabled. The [enum](AccessibilitySupport.md) and [native accessibility component](../components/accessibility.md) describe actual display-startup consumption and support limits. Registry serialization preserves the typed setting; changing it affects the next display lifetime.

## Keyboard drag action

`public static ProjectSetting<InputActionSettings> InputUIAccessibilityDragAndDrop { get; }` registers the permanent `input/ui_accessibility_drag_and_drop` definition with an empty initial binding list. Independent registries save/restore it through the existing version-one schema and cannot unregister the built-in key. Assign a typed binding and call InputMap.LoadFromProjectSettings to activate it. [Accessible drag](AccessibilityServer.md#custom-actions-and-accessible-drag) uses the focused control after ordinary unhandled GUI input.

<a id="global-navigation-diagnostics"></a>
## Global navigation diagnostics

See the [simulation controls, producer settings and verification boundary](../components/navigation-diagnostics.md).

| Declaration | Contract |
| --- | --- |
| [`public static Electron2D.ProjectSetting<System.Boolean> AvoidanceDebugAgentsRadius { get;  }`](#member-4e532c22cd03) | Configures enable agents radius for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugAgentsRadiusColor { get;  }`](#member-697ae336d48b) | Configures agents radius color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<System.Boolean> AvoidanceDebugObstaclesRadius { get;  }`](#member-612d0decd014) | Configures enable obstacles radius for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugObstaclesRadiusColor { get;  }`](#member-da01ce08a4db) | Configures obstacles radius color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<System.Boolean> AvoidanceDebugObstaclesStatic { get;  }`](#member-f12a343d9457) | Configures enable obstacles static for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticEdgePushInColor { get;  }`](#member-a63cec883f15) | Configures obstacles static edge pushin color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticEdgePushOutColor { get;  }`](#member-151dd5b30853) | Configures obstacles static edge pushout color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticFacePushInColor { get;  }`](#member-d427f3655131) | Configures obstacles static face pushin color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticFacePushOutColor { get;  }`](#member-56cca3b37f9d) | Configures obstacles static face pushout color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugEdgeConnectionColor { get;  }`](#member-ec4e3163b4f9) | Configures edge connection color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugEdgeConnections { get;  }`](#member-644d6a331641) | Configures enable edge connections for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugEdgeLines { get;  }`](#member-a06962b346fa) | Configures enable edge lines for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryEdgeColor { get;  }`](#member-71fc2b519647) | Configures geometry edge color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryEdgeDisabledColor { get;  }`](#member-19b5577a39bb) | Configures geometry edge disabled color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryFaceColor { get;  }`](#member-bf652e4e55ee) | Configures geometry face color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryFaceDisabledColor { get;  }`](#member-d178103f2ce7) | Configures geometry face disabled color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugGeometryFaceRandomColor { get;  }`](#member-0dc3c5dbec57) | Configures enable geometry face random color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugLinkConnectionColor { get;  }`](#member-16e391742935) | Configures link connection color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugLinkConnectionDisabledColor { get;  }`](#member-9e7560fe1a29) | Configures link connection disabled color for retained navigation diagnostics. |
| [`public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugLinkConnections { get;  }`](#member-1d22f897e8cb) | Configures enable link connections for retained navigation diagnostics. |

<a id="member-4e532c22cd03"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> AvoidanceDebugAgentsRadius { get;  }`

Configures enable agents radius for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-697ae336d48b"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugAgentsRadiusColor { get;  }`

Configures agents radius color for retained navigation diagnostics.

RGBA new(1, 1, 0, .25f) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-612d0decd014"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> AvoidanceDebugObstaclesRadius { get;  }`

Configures enable obstacles radius for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-da01ce08a4db"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugObstaclesRadiusColor { get;  }`

Configures obstacles radius color for retained navigation diagnostics.

RGBA new(1, .5f, 0, .25f) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-f12a343d9457"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> AvoidanceDebugObstaclesStatic { get;  }`

Configures enable obstacles static for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-a63cec883f15"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticEdgePushInColor { get;  }`

Configures obstacles static edge pushin color for retained navigation diagnostics.

RGBA new(1, 0, 0, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-151dd5b30853"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticEdgePushOutColor { get;  }`

Configures obstacles static edge pushout color for retained navigation diagnostics.

RGBA new(1, 1, 0, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-d427f3655131"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticFacePushInColor { get;  }`

Configures obstacles static face pushin color for retained navigation diagnostics.

RGBA new(1, 0, 0, 0) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-56cca3b37f9d"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> AvoidanceDebugStaticFacePushOutColor { get;  }`

Configures obstacles static face pushout color for retained navigation diagnostics.

RGBA new(1, 1, 0, .5f) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-ec4e3163b4f9"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugEdgeConnectionColor { get;  }`

Configures edge connection color for retained navigation diagnostics.

RGBA new(1, 0, 1, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-644d6a331641"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugEdgeConnections { get;  }`

Configures enable edge connections for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-a06962b346fa"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugEdgeLines { get;  }`

Configures enable edge lines for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-71fc2b519647"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryEdgeColor { get;  }`

Configures geometry edge color for retained navigation diagnostics.

RGBA new(.5f, 1, 1, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-19b5577a39bb"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryEdgeDisabledColor { get;  }`

Configures geometry edge disabled color for retained navigation diagnostics.

RGBA new(.5f, .5f, .5f, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-bf652e4e55ee"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryFaceColor { get;  }`

Configures geometry face color for retained navigation diagnostics.

RGBA new(.5f, 1, 1, .4f) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-d178103f2ce7"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugGeometryFaceDisabledColor { get;  }`

Configures geometry face disabled color for retained navigation diagnostics.

RGBA new(.5f, .5f, .5f, .4f) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-0dc3c5dbec57"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugGeometryFaceRandomColor { get;  }`

Configures enable geometry face random color for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-16e391742935"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugLinkConnectionColor { get;  }`

Configures link connection color for retained navigation diagnostics.

RGBA new(1, .5f, 1, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-9e7560fe1a29"></a>
### `public static Electron2D.ProjectSetting<Electron2D.Color> NavigationDebugLinkConnectionDisabledColor { get;  }`

Configures link connection disabled color for retained navigation diagnostics.

RGBA new(.5f, .5f, .5f, 1) by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

<a id="member-1d22f897e8cb"></a>
### `public static Electron2D.ProjectSetting<System.Boolean> NavigationDebugLinkConnections { get;  }`

Configures enable link connections for retained navigation diagnostics.

True by default; sampled with feature overrides on first global geometry diagnostics use. Restart to resample.

## MaxTimestampQueryElements

`public static ProjectSetting<int> MaxTimestampQueryElements { get; }` registers `debug/settings/profiler/max_timestamp_query_elements`, default 256, with positive-value validation and feature overrides. Each RenderingDevice captures its effective value at creation. Existing devices retain their pool limit when the project value changes. See [device timestamps](../components/gpu-timestamps.md).


<a id="accessibilitydriver"></a>
## AccessibilityDriver

`public static ProjectSetting<string> AccessibilityDriver { get; }` defines the
permanent nonbasic `accessibility/general/accessibility_driver` key. Default
`atspi` selects the native bridge; `dummy` disables it. Other spellings reject.
Effective feature overrides are captured when a display opens; live changes wait
for reopening. Missing native prerequisites still report unavailable.

<a id="accessibilityupdatespersecond"></a>
## AccessibilityUpdatesPerSecond

`public static ProjectSetting<int> AccessibilityUpdatesPerSecond { get; }`
defines permanent nonbasic `accessibility/general/updates_per_second`, default
60. Positive integers are valid; zero and negative values reject. A SceneTree
captures its effective value at construction. First publication is immediate,
then monotonic wall-clock intervals coalesce automatic source updates without
catch-up bursts. Requests, explicit writes and retirement stay immediate. Both
settings have restart-required metadata and survive independent project-file
round trips. See [native scheduling](../components/accessibility.md#native-driver-and-scene-scheduling).

## CanvasShadowAtlasSize

`public static ProjectSetting<int> CanvasShadowAtlasSize { get; }` identifies `rendering/2d/shadow_atlas/size`: default 2048, valid requests 1 through 16384, registered nonbasic restart policy with ordinary feature overrides. The next rendering session rounds the effective request upward to a power of two. [RenderingServer.CanvasSetShadowTextureSize](RenderingServer.md#canvassetshadowtexturesize) changes active rendering independently of stored project configuration. See [the atlas contract](../components/canvas-shadow-atlas.md).

[Native speech](../components/text-to-speech.md) uses AudioGeneralTextToSpeech, a basic restart-required bool at audio/general/text_to_speech, initially false. The opening display samples it; later edits apply to its next lifetime.

Path conversion normalizes native and directory virtual paths without requiring files to exist. Localization selects the deeper containing root from one configured pair. See [the path contract](../components/project-settings.md#path-conversion) for validation, UID handling and platform limits.

## Feature query contract

Both `GetWithOverride<T>` overloads require the exact registered definition and return independent typed snapshots. The first stored matching override wins; updating its value preserves its position, while removal and reinsertion move it behind surviving entries. With no stored match, `FlushSTDOUTOnPrint` returns `true` when `debug` is active or explicitly supplied, even when its base value is `false`. Other lookups return the base value, or the current initial value when no base exists. A matching stored override takes precedence over this built-in fallback. The query itself leaves version and change notifications untouched.

The active query uses built-in host/build tags and the registry's live custom tags. The explicit query replaces that set entirely: an empty list selects the base/default. Tags normalize to lowercase; request order and duplicates do not change precedence. Invalid or null tags fail, and enumerator exceptions propagate. Enumeration completes before the locked value selection, so reentrant enumeration can publish changes observed by that selection. Side effects performed by an enumerator are not rolled back if it throws; its committed writes, version changes and pending notifications remain. Each concurrent query returns one complete serialized snapshot; separate calls are not a transaction.

`ProjectFeatureQueryTests` exercises selection, mutable copies, registry isolation, save/load order, failures, reentry, concurrent reads/writes and the Engine timing consumer on Windows CLR. Other runtime targets and NativeAOT were not exercised by this check.

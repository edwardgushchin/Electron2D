# Input domain

Keyboard event, InputMap and Shortcut matching share logical, physical, then
label-only identity precedence. Location restricts the selected physical identity;
it does not constrain a logical binding that also stores a physical code.

Last updated: 2026-11-16

[MIDI input](../components/midi-input.md) provides OS-owned MIDI sessions through ALSA Sequencer on desktop Linux, WinMM on Windows and CoreMIDI on macOS, with typed events and owner-thread scene delivery.

[Device sensor values](../components/device-sensors.md) add eight typed operations for manual acceleration, gravity, gyroscope and magnetic-field simulation. Four raw values feed ordinary scene callbacks; automatic mobile acquisition remains a separate missing producer.

[Controller motion sensors](../components/gamepad-motion.md) supply actual accelerometer, gravity and calibrated gyroscope data, native enable/rate reporting and typed calibration values through the public Input API.

[Handheld vibration](../classes/Input.md#handheld-vibration) sends timed pulses through the Android host when the consumer declares the vibrator permission.

## Responsibility

Process-wide service operations and events use static access to retained objects under [ADR 0095](../decisions/singleton-services.md#adr-0095). Native availability remains explicit through DisplayServer.IsAvailable and RenderingServer.IsAvailable. Independent project registries use ProjectSettingsRegistry; static ProjectSettings operations address only the runtime registry.

Input owns typed input-event values, the process-wide action map, raw and mapped input state, frame-latched transitions, and delivery into the active node hierarchy. Its pointer controls delegate to the active Display domain, which provides the SDL native event source and owns native cursor/window state. Input itself does not call SDL. See [custom cursor images](../components/display-server.md) for frame selection, ownership and validation.

## Component inventory

| Component | Responsibility | State |
| --- | --- | --- |
| [Input runtime](../components/input-runtime.md) | Typed events, action bindings/state, raw device state, frame transitions, [SDL pen input](../components/input-runtime.md#sdl-pen-input), and SceneTree propagation | Implemented and verified; hardware-host gaps have exact triggers |

Production types are [`Input`](../classes/Input.md), [`InputMap`](../classes/InputMap.md), [`JoypadInfo`](../classes/JoypadInfo.md), [`InputActionSettings`](../classes/InputActionSettings.md), [`InputBindingSettings`](../classes/InputBindingSettings.md), [`InputBindingKind`](../classes/InputBindingKind.md), [`DragPayload`](../classes/DragPayload.md) and [`DragPayload<T>`](../classes/DragPayload.Generic.md), the [`InputEvent`](../classes/InputEvent.md) hierarchy, and the seven input enums listed in the inventory.

## Public surface

The display-owned [per-window observation phase](../components/input-runtime.md#native-window-observation) observes committed input before scene dispatch, including manual parsing and emulation, with native ID selection, untagged broadcast and failure/lifetime isolation.

- `Input`: raw key/mouse/controller queries, named action queries and injection, axes/vectors, event parsing, pointer accumulation and flush, mouse/touch emulation policy, native mouse mode/cursor controls and warp, connected controller metadata, mapping, vibration/LED requests, focus policy, and release-all.
- `InputMap`: case-sensitive action registration, default `ui_*` focus navigation bindings, typed project-action loading and its loaded event, validated deadzones, immutable collection snapshots of borrowed binding references, binding management, matching, and descriptions.
- `InputEvent` hierarchy: typed stored property discovery, action matching, text, duplication, accumulation, coordinate transforms, device/window/modifier data, and concrete keyboard, pointer, touch, gesture, controller, and direct-action payloads. Direct action events retain four typed values, use a device/index source for presses and releases, and choose the first concrete binding for their description. Gesture and mouse payloads retain source values; native magnify/pan recognition remains absent. GUI mouse copies in root and nested viewports use receiving canvas coordinates for GlobalPosition.
- Mouse-button and motion source values are retained; the SDL adapter validates native pointer coordinates and wheel amounts before dispatch. Native stylus fields and some viewport/mode paths still need their named integrations and checks.
- Touch and drag source values are retained; SDL touch input validates native coordinates and movement before contact tracking. Nested viewport touch drag follows the same coordinate transforms during capture. Native double-tap recognition and pen data remain open.
- Base event state uses independent pressed/canceled flags; canceled matching events can report an action release through the map. Non-positional transforms return the original event, while positional conversions own disposable copies.
- Touch and drag events store signed contact indexes; the native display source generates indexes for physical contacts.
- Input enums: complete key identifiers/modifier masks, key location, mouse buttons/mask, and standardized/raw controller axes/buttons.
- `Node`/`SceneTree` integration: explicit opt-in callbacks, viewport-local Control targeting by canvas layer and scene order independently of draw Z/Y order, local HasPoint clipping, hover, focus ownership/notification, action navigation and handled propagation.
- Native committed text and IME composition: DisplayServer supplies the independent full-string/preedit stream; Window bridges it to root SceneTree; focused Control virtual hooks/events consume it after scene-wide composition notification, without altering key/action state.
- `Control`/`Viewport` GUI drag: typed payload production/acceptance/delivery and forwarding, threshold and forced starts, temporary preview ownership, cancel/drop result, drag notifications and native cursor feedback in the root viewport.

Viewport.PushTextInput supplies programmatic complete-text replacement independently of the native committed stream. Focused embedded windows take priority; direct native windows and SubViewports use their own focus. The receiving editor applies its Text rules without TextChanged or Control.TextInput; TextEdit.TextSet remains synchronous. Paused, read-only and GUI-input-disabled scenes remain authorable.

## Dependency direction

Input depends on Core object/resource lifecycle, math and typed ProjectSettings snapshots. `Engine` registers the two process singletons and `MainLoop` owns transition-window completion. Scene consumes Input events for node delivery. Pointer controls query `DisplayServer` and use its owner-thread native operations; Input stores the default cursor policy while DisplayServer owns the current native cursor. Input has no direct SDL, renderer, audio, physics, networking, or editor dependency.

## Domain-wide invariants

- Parsing is serialized and non-reentrant; mapping is resolved before state mutation.
- Direct viewport injection bypasses its receiving window's WindowInput event, while popup actions still run on the final localized receiver. Native/forwarded reception precedes that policy; nested popup actions do not close ancestor popups.
- Raw and action state is committed before scene callbacks and is not rolled back when callbacks fail.
- Emulated events use device ID `-1`, precede their source events, and do not recursively generate input. Their active press is paired with a release when the setting changes during contact.
- Action names are ordinal; strengths/deadzones are finite and bounded.
- Project-action reload applies active typed feature overrides, rejects unidentified key bindings and over-capacity record lists, and validates the whole candidate before replacing the map or notifying listeners.
- Public event comparison and exact action-binding lookup have distinct rules for synthetic action events; the map never collapses a physical binding into a synthetic one solely because it triggers the named action.
- Key display uses defined key names, platform modifier labels, localized unset/physical markers and lowercase locations. The action map localizes the no-input message and separator while concrete binding text remains owned by each event family.
- Mouse-button display uses nine localized names, an arbitrary numeric fallback and a localized double-click suffix; mouse motion uses a translated position/velocity template, with float-precision rounding checked against the pinned Linux algorithm. Controller events retain source button/pressure/axis values; raw axis presses use the fixed 0.5 toggle threshold while mapped actions use their own deadzones. Controller text and signed raw per-device queries have managed checks; project bindings retain their stricter version-one limits, and negative physical-device queries fail explicitly. Touch and gesture source sentences, states, signed indexes and translation now execute; shared float formatting has a 41,514-value deterministic comparison; other platforms remain unverified.
- Process and physics transition windows are independent and clear even after a frame callback fails.
- Scene input is owner-thread, pause-aware, reverse depth-first for Node stages, and stoppable through handled state. Root viewport Control targeting uses geometry and focus between the Node stages.
- Binding configuration and queries are lock-serialized. Registered binding resources remain live caller-owned references and cannot be disposed or mutated concurrently with matching.
- The warmed non-emulated mapped event and scene traversal path performs no steady-state managed allocation; generated pointer events and positional viewport-conversion copies allocate short-lived resources.

## Current limitations

The [action state and delivery contract](../components/input-runtime.md#action-state-and-delivery) describes manual and parsed releases, virtual controls, raw strength, transitions and the native buffer.

The Display domain implements native cursor/window operations and direct SDL event pumping, including mouse-motion accumulation, explicit input flush, mouse/touch emulation, and deduplication of SDL-generated pointer counterparts. Input exposes mouse modes, 17 cursor shapes, custom image slots and warp via that domain. The cursor-default call retains a separate default and root-viewport Control hover overrides it; synthetic motion refresh remains absent. Wayland rejects pointer warp; supported backend movement is unverified. Root viewport Control pointer/touch/gesture and shortcut routing, hover, keyboard focus and managed Tab/arrow/D-pad/left-stick navigation are implemented; exact directional ranking, scroll clipping and exact drawing order retain separate coverage obligations. Container-connected viewport motion uses the [nested viewport coordinate path](../components/input-runtime.md#nested-viewport-motion). Virtual SDL gamepad and raw joystick delivery, lifecycle, vibration and LED requests run on dummy and Linux Wayland; physical devices and platform-specific info remain unverified; MIDI device delivery and controller motion have separate verification in their owning components. Typed project action definitions load explicitly; project file loading does not automatically replace the live map. [ADR 0038](../decisions/input.md#adr-0038) names the exact implementation trigger and actionability rule for every gap. MIDI input scope and host boundaries are accepted in its [MIDI contract](../decisions/input.md#midi-input-scope-and-platform-contract), with source ownership and scene delivery implemented for ALSA, WinMM and macOS CoreMIDI in [MIDI input](../components/midi-input.md). Remaining producers and full platform parity are tracked under ADR 0021.

Native keyboard events supply separate logical, physical and label identities. Left and right modifier scancodes set the corresponding `KeyLocation`. Wayland uses live compositor XKB groups and masks for labels and keypad symbols and retains held identities through group changes. Native events leave `Unicode` at zero. Text input delivers complete strings and IME composition separately. A native association between individual keys and produced text remains required for the scalar. Caller-created key events can carry a Unicode scalar.

On native key events, a modifier key excludes its own family from the modifier mask and retains other held families. The inherited modifier-event device default is 16; mouse and gesture descendants override it through their typed descriptors. Targeted SDL dummy and Wayland checks verify both sides of the four modifier families, while physical keyboard behavior is unverified.

The API has executable verification on Linux as managed code, including emulation state, event order, release pairing, and callback failures. Separate SDL dummy-driver tests cover synthetic keyboard delivery and native pointer modifier translation into Input; no physical keyboard/mouse/touch/controller test, mobile sensor test, physical MIDI device, or complete native-host matrix has been exercised. Virtual controller rumble and LED callbacks passed on dummy and Wayland.

The dummy suite verifies independent scancode labels and logical keycodes, release of label state, non-Latin label conversion, and `KeyLocation` on press and release for eight modifier scancodes plus an ordinary key. This is synthetic input and does not establish behavior for a physical keyboard or every host layout.

## Relevant decisions

- [0001: Typed C# without Variant](../decisions/product.md#adr-0001)
- [0002: C# events for signals](../decisions/product.md#adr-0002)
- [0014: Managed Resource lifetime and realtime allocation](../decisions/resources.md#adr-0014)
- [0015: Main-loop lifecycle and host boundary](../decisions/core-object-runtime.md#adr-0015)
- [0038: Typed input events, action state, and scene propagation](../decisions/input.md#adr-0038)

SceneTree root-viewport localization occurs after raw Input state is committed and preserves the original by-event identity. CanvasItem local conversion is an explicit scene query; positional copies have distinct identities and ownership. See [canvas coordinates](../components/canvas-rendering.md#viewport-coordinates) for native verification and failure behavior.

The permanent typed ui_home/ui_end defaults use Key.Home/Key.End and the existing project-setting reload path. [Slider](../classes/Slider.md) consumes them as range endpoint requests, alongside matching-axis direction actions; unhandled opposite-axis input remains available to GUI focus traversal. These actions remain rebindable. Slider repeat uses the existing internal scene-processing lane and controller action state.

The [GUI buttons and shortcuts component](../components/gui-buttons.md) connects the existing theme/text canvas with button actions, groups, texture masks, shortcut resources and tooltip presentation. Its verification section records the measured input-copy allocation boundary and current native gates.

[File dialogs](../components/file-dialogs.md) now execute scoped browsing, five selection modes, typed custom options, filters, menus, overwrite/folder workflows and recoverable desktop Linux trash. The shared FileDialogMode identity spans the custom browser and DisplayServer; native-file-extra and foreign platform gates remain explicit. Six permanent ui_filedialog actions use the existing InputMap settings loader.

[Numeric input](../components/numeric-input.md) adds SpinBox formula/text/arrow/repeat/relative-drag authoring through shared Range and LineEdit, fresh scene factories and generated numeral localization. Current Wayland GPU/compatibility capture/input/pixels and prepared active rendering are exercised; precise pointer warp, inherited semantic/editor and foreign target gates remain separate.

[Color authoring](../components/color-authoring.md) connects spatial/numeric color editing, local swatches, typed palette files, owned popup buttons and completed application-viewport sampling. Native external capture and semantic/foreign-target gates remain separate.

## Physical pointer delivery

Unhandled viewport mouse/touch/drag events can enter the optional physics picking
queue. Delivery occurs at the next physics-frame boundary before node callbacks;
GUI/ordinary handled input and pointer capture suppress it. Hover shares viewport
lifetime and native exit routing. See [Physics picking](../components/physics-picking.md)
for the CPU/GPU, embedded-view and callback/error contracts.

Changed default cursor policy synthesizes internal mouse motion from the last parsed client pointer position. GUI routing and passive physics hover execute, while Node user input callbacks omit internal events. Same defaults are no-ops; active scene requests coalesce at a safe point. Viewport.UpdateMouseCursorState uses the current native pointer through the containing Window. See [input runtime](../components/input-runtime.md).

Control pointer capture transfers now connect deferred internal button transitions to ordinary GUI motion/release routing. Control local pointer warping shares viewport/window validation and embedded transforms. See [Control](../classes/Control.md#pointer-capture-transfer-and-coordinates).

## Touch game consumers

[Touch game controls](../components/touch-game-controls.md) connects TouchScreenButton scene-space masks/textures with VirtualJoystick themed analog gestures. Independent action contributions, queued button event delivery, lifecycle cancellation, typed fresh-process scenes and Linux rendered input checks are documented in the component. Physical mobile, foreign backend, inherited semantic accessibility and native allocation acceptance remain separate.

## Automatic typed callbacks (2026-10-14)

Ready notification now enables each overridden process, physics, input, shortcut,
unhandled-key and unhandled-input callback before OnReady. Detached defaults are
false; OnReady and later setters can disable the lanes. Consumed ready does not
repeat on ordinary reentry; RequestReady re-arms it. Manual ready notification
runs the same preparation without consuming managed readiness. Inherited overrides
participate, while hidden non-virtual methods and plain nodes stay disabled.

The runtime inspects only six strongly bound virtual delegate targets on cold
first-type preparation and caches a bit mask under weak CLR Type keys. It retains
no node/delegate, performs no name lookup/assembly scan/reflection invocation and
adds no frame work. Ordinary typed dispatch, pause/membership/owner/error guards,
internal lanes and selected CPU/GPU numerical ownership stay in place.

PhysicsAutomaticCallbackTests uses real public character motion and all input
stages, detached/ready flags, inherited/individual/hidden overrides, live disabling,
reentry, requested/manual ready, packed reconstruction, pause and weak retirement.
A complete physics/idle/input bracket warms 128 and measures 128 at strict zero
owner/all-thread managed bytes. A public-only standalone consumer supports the
same compiled test in ordinary and NativeAOT hosts. Evidence and exact limits are
retained under bin/physics-auto-callbacks/2026-10-14; full inherited, native/foreign
and hardware/window/performance acceptance remains open.

The [complete Node processing contract](../components/scene-tree.md#complete-processing-metadata-and-callbacks) joins local metadata, worker configuration, six stored callback switches, signed priorities, typed frame/input delivery and retained worker schedule sorting. Public managed/NativeAOT CPU/software-Vulkan/registered checks include actual selected motion and zero warmed owner/all-thread bytes; broader native/hardware/inherited acceptance remains open.


[Keyboard name conversion](../components/input-runtime.md#keyboard-name-conversion) now
connects the retained OS service, InputEventKey text and persisted InputMap bindings.
Formatting, named parsing and character capability execute independently of native input.

## Collapsed pointer-query canvases

[Physics picking](../components/physics-picking.md#collapsed-canvas-mappings) now skips only a noninvertible or numerically unusable canvas map before CPU/GPU point queries. Other canvases, queued event disposal, hover departure/reentry and scene processing continue through the existing owner/lifetime path. Authored zero-scale CanvasLayer/follow states remain valid scene values.

[Accessible GUI drag and custom native actions](../classes/AccessibilityServer.md#custom-actions-and-accessible-drag) connect focused keyboard commands, typed source/target payloads, preview ownership, source context and native callbacks. LineEdit rejects incomplete capacity before consuming data; text caret/history and intrinsic read-only guards remain active.

[Contextual native navigation](../classes/AccessibilityServer.md#contextual-navigation) connects custom container position/help, direct keybinding metadata from real button/menu sources, class names and role descriptions. The owning contract defines override, lifecycle and verification boundaries.

[Native hyperlink destinations](../classes/AccessibilityServer.md#native-hyperlinks) connect LinkButton URI authoring and generic producers to external AT-SPI consumers, retaining internal targets and the existing activation pipeline.

Keyboard polling semantics and Windows SDL queue verification are recorded in [keyboard state queries](../components/input-runtime.md#keyboard-state-queries). Physical keyboard acceptance remains separate.

# Input runtime component

Last updated: 2026-10-29

[MIDI input](midi-input.md) provides OS-owned MIDI sessions through ALSA Sequencer on desktop Linux, WinMM on Windows and CoreMIDI on macOS, with typed events and owner-thread scene delivery.

[Manual device sensor values](device-sensors.md) retain four independent Vector3 snapshots under the Input lock. Their setters are callable from any thread and their values feed headless scene execution; hardware acquisition remains absent.

[Controller motion](gamepad-motion.md) adds native sampling, manual bias calibration and gravity filtering to the retained Input service. Vector3 carries numeric channels; mapped device lifetime, owner mutations and allocation-free snapshots share existing SDL ownership.

## Scope

Keyboard bindings select logical identity before physical identity and a label-only
identity last. A stored location restricts physical matching only; storing a physical
code beside a logical code does not add a location requirement to that logical
binding. Event, action-map and Shortcut matching share this selection rule.

Process-wide service operations and events use static access to retained objects under [ADR 0095](../decisions/singleton-services.md#adr-0095). Native availability remains explicit through DisplayServer.IsAvailable and RenderingServer.IsAvailable. Independent project registries use ProjectSettingsRegistry; static ProjectSettings operations address only the runtime registry.

This component converts caller-supplied typed events into raw device state, named action state, per-process/per-physics transitions, and synchronous scene callbacks. Its pointer-control facade delegates to the active display; it owns no native device or pump.

`InputMap` initializes ordinary, rebindable `ui_focus_next`/`ui_focus_prev` and `ui_left`/`ui_up`/`ui_right`/`ui_down` actions from typed `ProjectSettings` defaults. The first two use Tab and Shift+Tab; each directional action uses its arrow key, D-pad button and signed left-stick axis on any controller. Explicit `LoadFromProjectSettings` validates registered version-one `input/<action>` definitions and replaces the map after project settings load. An unhandled root viewport action can move Control focus after the focused Control receives GUI input. A left-stick transition moves focus once while held and can move again after returning to neutral. Automatic traversal requires `FocusMode.All`; an explicit path may select `Click`. Nested viewport ownership, scroll clipping and exact spatial ranking remain open.

ItemList also consumes typed `ui_select`, `ui_page_up`, `ui_page_down` and `ui_menu` defaults for focused selection, paging and menu input. These actions are ordinary rebindable InputMap entries. Incremental Unicode-key search uses the nonnegative project search interval.

Native text now follows a separate owner-thread route from key and action events. The root Window subscribes to DisplayServer's committed-string and preedit events during its native lifetime. After DisplayServer commits composition state, SceneTree propagates `NotificationOsImeUpdate` to live nodes and delivers the text plus Unicode-codepoint selection to the eligible focused Control's virtual hook and typed event. One SDL commit remains one string, even when it has multiple scalars. This path neither changes Input polling nor fabricates an `InputEventKey` or key attribution. A derived text widget enables native input with `Window.SetIMEActive` while focused and owns its caret, undo and focus-loss preedit cleanup. [TextDeliveryTests](../../tests/Electron2D.Tests/TextDeliveryTests.cs) covers focus, process gates, phase ordering, failures and reentry; [TextDeliveryNativeTests](../../tests/Electron2D.Tests/TextDeliveryNativeTests.cs) verifies queued SDL editing/commit events on Linux Wayland GPU and compatibility. Native per-key Unicode and an actual input-method candidate popup remain unverified.

The public `InputMap.LoadFromProjectSettings()` reads the process registry; the isolated registry overload uses the same candidate preparation. Active typed feature overrides, all five bindable event families and built-in UI defaults are included. A malformed later binding, unidentified key, unsupported version or 33rd serialized record fails before the live map changes; a successful swap invalidates old pressed contributions before `ProjectSettingsLoaded`.

Viewport.PushTextInput is a separate owner-thread authoring operation: it replaces the focused editor text without parsing an InputEvent or delivering a native text commit. It respects focused embedded-window priority and independent native/SubViewport focus. It does not gate on GUI input or processing policy, and does not change global Input state.

## Owned types

`Input`, `InputMap`, `JoypadInfo`, `InputActionSettings`, `InputBindingSettings`, `InputBindingKind`, `InputEvent`, `InputEventAction`, `InputEventFromWindow`, `InputEventWithModifiers`, `InputEventKey`, `InputEventMouse`, `InputEventMouseButton`, `InputEventMouseMotion`, `InputEventJoypadButton`, `InputEventJoypadMotion`, `InputEventScreenTouch`, `InputEventScreenDrag`, `InputEventGesture`, `InputEventMagnifyGesture`, `InputEventPanGesture`, `DragPayload`, `DragPayload<T>`, `Key`, `KeyModifierMask`, `KeyLocation`, `MouseButton`, `MouseButtonMask`, `JoyAxis`, and `JoyButton`.

Root-viewport GUI drag/drop uses typed `DragPayload<T>` values rather than a dynamic container. A left-held mouse motion crosses the Viewport threshold before asking the captured Control and eligible ancestors for data. Active motion checks the hit Control and pass-through ancestors, moves the tree-owned preview and selects CanDrop or Forbidden cursor. Left release or a left press during a forced drag attempts a drop; right press and `ui_cancel` cancel. Source removal, failed scene activation and tree teardown release preview ownership. Begin/end Node notifications bracket the active payload and report callback failures after required cleanup. [GUIDragTests](../../tests/Electron2D.Tests/GUIDragTests.cs) verifies managed routes and [GUIDragRenderingTests](../../tests/Electron2D.Tests/GUIDragRenderingTests.cs) checks actual preview/target pixels and cursor on Linux Wayland GPU/compatibility. Nested viewport and cross-window drag routing, native allocation and owner acceptance remain unverified.

## Runtime flow

1. A host constructs a live `InputEvent` and calls `Input.ParseInputEvent`.
2. An active MainLoop validates owner-thread and idle-running eligibility before mutation.
3. InputMap validates all relevant live bindings and collects matches under its configuration lock.
4. Input commits raw state and per-binding action contributions under its state lock.
5. Optional pointer emulation creates one device-`-1` event: the first active touch contact generates mouse input, while a left-button mouse press/drag/release can generate scene-only touch input. The generated event is dispatched before its source and is never emulated again. Generated mouse input also commits raw and mapped state; a generated touch does not.
6. If an Engine loop is active, the source event is synchronously forwarded to it, even if a generated-event callback failed. Callback failures from both events are combined.
7. For a Viewport root, SceneTree removes the final transform from window input before callbacks; temporary positional copies are disposed after synchronous dispatch, even on failure. Node-root input retains its original identity except for calibrated touch drags, whose temporary owned copy is retired after delivery. SceneTree captures nodes, walks the snapshot in reverse depth-first order through Node input, then routes root viewport GUI pointer/focused keyboard input, then unhandled `ui_*` focus actions, then unhandled-key and unhandled Node stages. It revalidates membership before ordinary Node callbacks.
8. Each process/physics frame clears only its own just-transition lane in `finally`.

## Keyboard state queries

`IsKeyPressed`, `IsPhysicalKeyPressed` and `IsKeyLabelPressed` poll three independent process-wide sets: logical layout identity, physical position and localized label. Codes are exact, including caller-supplied modifier bits; Shift/Control/Alt/Meta properties do not synthesize separate held keys. Modifier keys themselves are ordinary identities. `Key.None` and echo events never change the sets. Repeated non-echo presses are idempotent and one matching release removes the identity. InputEventKey has no cancellation payload; pointer cancellation leaves keyboard state alone. `ReleasePressedEvents` clears all three sets without callbacks.

State commits before native-window and scene callbacks and survives their failures. Native Windows delivery retains press identities through layout changes, releases them on focus loss and clears state across display shutdown/reopen. The keyboard-state managed profile checks public queries and zero managed bytes across 16,384 warmed triples. Its Windows profile uses synthetic SDL queue events, including focus loss and two native window sessions. These checks do not establish physical keyboard, IME, foreign-host or native-allocator acceptance.

## Mouse velocity sampling

Both velocity queries share one monotonic-time accumulator fed by parsed mouse Relative and ScreenRelative displacement, including generated mouse motion. Samples publish after at least 0.1 seconds; each getter advances the accumulator with zero displacement, so idle reads publish zero. A gap over three seconds clears the sample and starts a new displacement window. Local values use content-scaled pixels per second; screen values use unscaled pixels per second. Caller-owned event velocity fields remain unchanged and do not supply these queries. Cursor refresh clears the complete sample while preserving held buttons under ADR 0038. Mouse source event velocity payloads retain their separate producer calculation. Touch drags use the same sampling algorithm in a per-device/contact record reset on press and removed on release/cancellation/reset. Parsing leaves the caller-owned touch event unchanged and delivers an owned copy carrying calibrated velocity to source callbacks and generated mouse motion. Mouse-to-touch generated drags use the shared mouse sample. These owned touch copies allocate; scalar polling and warmed non-emulated mouse/key matching retain their existing zero-byte gates. Public managed checks cover defaults, device union, cancellation, wheel exclusion, motion masks, independent displacement spaces, idle reset and zero managed bytes for 16,384 warmed query pairs. Windows checks exercise real native warp motion, the event pump, queued focus loss and two display sessions. The existing emulation/action/control profiles also execute. Both directions also pass combined callback failure, reentry, cancellation after policy changes, reset/stale-motion/reacquisition, calibrated source/generated payloads and owned-copy cleanup. The native queue suppresses SDL pointer counterparts and exercises software touch. These six Input rows are closed for the accepted contract; physical touch/multi-mouse hardware, foreign hosts, NativeAOT and native heap totals remain separate qualification limits.

## Dependencies and interactions

The component reads typed versioned action records from `ProjectSettings` only during explicit map loading; it validates before replacement and raises the loaded event after pressed-state invalidation. The component uses `Resource` for event duplication/change reporting, `PropertyDescriptor` for inherited stored event fields, `ElectronObject` for singleton lifecycle/property discovery, `Vector2`/`Transform`/`Mathf` for value operations, Engine/MainLoop for host integration, and Node/SceneTree for dispatch. Pointer mode, shape, custom image and warp methods delegate to the active `DisplayServer`, which owns SDL state and native errors. Input itself has no direct SDL dependency.

## Invariants

- No partially applied action mapping: loop eligibility and matching finish before raw/action mutation.
- No parse re-entry; state remains committed if later user callbacks fail.
- An emulated press owns a matching release even if its setting is disabled while held. Mouse-button masks remain per device so an emulated release cannot clear a physical hold.
- SDL-originated touch-to-mouse and mouse-to-touch duplicates are filtered before `Input`, so each native source produces one configured emulation path.
- Multiple bindings contribute independently; action strength is the maximum live contribution.
- Editing or copying a registered binding synchronously invalidates cached manual and parsed contributions for every action using that reference before fallible public change observers run.
- Disposing a registered binding outside matching removes it from every affected action and clears their manual and parsed contributions before public disposal observers run.
- Exact matching filters extra modifiers and analog direction. A release removes or updates its parsed source.
- Synthetic action descriptions skip synthetic bindings during lookup and fall back to the action name, so cyclic description lookup cannot recurse.
- Node ordering and handled semantics are deterministic; callback exceptions are aggregated.
- Event resources remain caller-owned. Input neither disposes nor stores submitted event objects after transition identity expires.
- Every event value has a validated stored typed property descriptor, and constructor-specific device defaults are the corresponding revert values.
- Touch and drag contact indexes retain the full signed `int` value supplied by a caller; the native display adapter assigns its own non-negative contact indexes.
- Native pointer controls require an active display on its owner thread. `Input` retains only the viewport default cursor policy; `DisplayServer` owns the current native shape and mouse mode. Closing the display removes native pointer capability without disposing the singleton.
- Warmed non-emulated matching and traversal reuse bounded collections. Emulated events and positional viewport-conversion copies are short-lived owned resources and allocate.

## Current implementation status and exclusions

The shared GUI target selector uses canvas layers and reverse scene order within ordered GUI roots, independently of drawing Z/Y order. TopLevel creates an independent root and ends clipping/bubbling inheritance. Clipping invokes the ancestor's local HasPoint contract. Mouse, touch, gestures, hover and drag use this selector in their own viewport.

Process-frame completion reevaluates known pointer positions after tweens and deferred layout. Embedded cursor queries use the containing window's coordinates converted separately for each eligible ancestor; property changes update that native cursor immediately. Reentrant cursor lookup queues another hover refresh instead of recursing. Native system-cursor caching and Windows artwork ownership follow [the display adapter](display-server.md).

`Control.ClipContents` excludes pointer targets outside any direct canvas ancestor's local HasPoint result, which defaults to its rectangle, and refreshes hover when toggled. It does not alter a pressed control's normal outside-release capture. [ControlClipTests](../../tests/Electron2D.Tests/ControlClipTests.cs) and the public ControlTargetContracts verify ordinary, custom-shape and TopLevel clipping; nested input and cursor geometry also execute in the native profile.

Wheel events hit-test independently and never claim mouse-button capture; their momentary press therefore cannot redirect a later click. Touch-style left-button presses and motion can reach a ScrollContainer above a stopping child without delivering the event to intervening controls. After the configured deadzone, the container sends scroll-begin notification through its subtree so BaseButton cancels a pending press. [ScrollBarTests](../../tests/Electron2D.Tests/ScrollBarTests.cs) and [ScrollContainerTests](../../tests/Electron2D.Tests/ScrollContainerTests.cs) cover both routing paths. Native source touch emulation still follows the existing Input and DisplayServer policies.

Keyboard, mouse buttons/motion, touch/drag, magnify/pan gestures, controller buttons/axes, direct action and shortcut events, action maps, raw key/mouse/controller and action queries, vector composition, transition latches, release-all, and Node propagation are implemented.

The separate [Display server](display-server.md) supplies native keyboard, mouse, wheel, and touch input and basic cursor/window control through this component's typed event surface. `Input.MouseMode`, current cursor shape, shape selection, custom image and warp use that native display path. Mouse-motion accumulation, explicit flush, mouse/touch emulation, and SDL-origin duplicate filtering are implemented. `SetDefaultCursorShape` retains the root-viewport default and immediately reapplies a hovered Control override; it does not synthesize the pinned mouse-motion event. Wayland rejects pointer warping; supported backend movement is unverified. Root viewport Control mouse/touch/gesture routing, hover, keyboard focus and managed Tab/arrow/D-pad/left-stick navigation run between input and unhandled stages. The viewport exposes the focus owner and release, while focus change, enter and exit notifications run on the scene owner thread; [ControlInputTests](../../tests/Electron2D.Tests/ControlInputTests.cs), [ControlFocusNavigationTests](../../tests/Electron2D.Tests/ControlFocusNavigationTests.cs) and [ControlHoverTests](../../tests/Electron2D.Tests/ControlHoverTests.cs) check these managed paths. Controller motion sampling now executes through SDL virtual sources; complete GUI/nested viewport routing retains its separate prerequisites under [ADR 0038](../decisions/input.md#deferred-coverage-and-exact-implementation-triggers). [MIDI input](midi-input.md) supplies ALSA, WinMM and macOS CoreMIDI source lifetime and typed scene delivery. The component records the remaining adapters and qualification under ADR 0021.

`InputEventFromWindow.WindowID` is a signed 64-bit stored event value. The SDL host filters foreign/retired native events and writes the originating public window ID to keyboard, mouse and touch events. Main is zero; active native children have positive lifetime IDs. Motion accumulation flushes across window/device boundaries. Scene input and native text/IME route through that Window viewport, while caller-created events may retain any signed ID. Contact indexes use one session pool, and retiring a native pressed-input source clears its held state.

Gesture resources retain source `Position`, `Factor` and `Delta` values, including zero, negative or non-finite values where applicable. `InputEventGesture` uses the inherited `Device` property with revert default zero. A positional `XformedBy` call still rejects non-finite coordinates before making a copy. The current SDL adapter delivers finger touch/drag and wheel-button input but does not synthesize magnify or pan gesture events; gesture delivery from native input needs the first touch/trackpad recognition slice.

Mouse events use inherited `Device` default 32 and retain caller-supplied button-mask bits and coordinate components. Native SDL mouse events supply known buttons and client positions; caller-created payloads are copied without narrowing. `XformedBy` validates local coordinates before copying. Root viewport input keeps its own coordinate space, while Control GUI delivery converts `GlobalPosition` on each temporary copy into the receiving CanvasLayer's coordinates and rejects derived overflow before callback delivery. Container-connected viewports use the same scene and GUI coordinate rules.

Mouse button and motion resources retain source `ButtonIndex`, `Factor`, pressure, tilt, local and screen movement values without validation. Cancellation controls effective pressed/released queries. Mouse-motion accumulation adopts the latest positions and velocities and sums both relative vectors, including arithmetic overflow. The SDL host validates finite derived coordinates, velocity and wheel amounts before publishing events; malformed queued input is reported while later events continue. On tested Wayland input, fractional wheel factors and physical client-pixel motion survive, and captured mode keeps relative movement while reporting zero velocities. Stylus identity/pressure/tilt, fractional Wayland density and physical devices retain their own integration and verification limits.

Mouse-button `AsText` localizes the nine known button/wheel names, `Button #n` fallback and double-click suffix after the platform modifier prefix. Mouse-motion `AsText` localizes its two-slot position/velocity sentence, formats integral and non-finite components as `.0` and `nan`/`inf`, and uses source wording when a translation has the wrong placeholder count. `VerifyInputText` checks ordinary, unknown, translated, decimal-power and large-integral values. The shared float formatter matches 41,514 deterministic values against the pinned Linux algorithm; other-platform numeric behavior remains unverified.

`InputEventJoypadButton` retains arbitrary signed button IDs and pressure, including non-finite values; only button identity emits `Changed`. `InputEventJoypadMotion.Axis` accepts `Invalid` (-1) through `Max` (10), and `AxisValue` retains arbitrary floats while updating raw `IsPressed` at magnitude 0.5; action matching still applies each action's deadzone. Version-one project bindings separately require button IDs 0..127, axis IDs 0..9 and finite nonzero directions in [-1,1]. Button text uses 21 known control descriptions and safe numeric fallback for all other IDs; axis text uses ten known descriptions and safe unknown/non-finite fallback. Both use translated templates with source fallback. A 41,514-value Linux/.NET 8 comparison of public axis AsText against the pinned fixed-two-decimal formatter found no mismatches, including signed NaN and infinity. VerifyControllerValues and VerifyControllerText cover the managed state and translation contracts. `Input.IsJoyButtonPressed` and `Input.GetJoyAxis` query signed raw IDs and preserve per-device submitted state; negative physical-device IDs fail with typed argument errors. Native controller lifecycle and delivery remain separate backend work.

A Linux/.NET 8 owner-thread probe warmed 8,192 controller-setter cycles, then measured three 4,096-cycle passes of axis value and button index/press/pressure assignments. Active alternating values with one `Changed` listener per resource and idle repeated defaults without listeners each used 1,976 managed bytes in the first measured pass while tiered JIT work completed, then zero bytes in both later passes. Native, callback-external and other-platform allocations were not measured.

Screen touch and drag resources likewise retain caller-supplied positions, pressure, tilt and motion vectors. A canceled contact is neither pressed nor released; drag accumulation is indexed and preserves floating overflow. The SDL touch adapter validates finite client-pixel position, relative motion, velocity and pressure before contact/index/timestamp mutation. Duplicate downs reject, invalid motion or cancellation leaves the active contact usable, and valid cancellation frees its index for the next contact. A focused Wayland synthetic queue check verifies this ordering. Native double-tap recognition and pen eraser/tilt delivery remain open.

`InputEventScreenTouch.AsText` selects canceled/touched/released status from the stored flags, then prints local position and signed index; drag text prints signed index, local position and velocity. Magnify/pan gesture text prints the local position with source factor or pan delta. These four descriptions use translated source templates and fall back after malformed translation. `VerifyTouchGestureText` checks numeric, non-finite, large-integral and status cases; the shared 41,514-value Linux comparison covers vector and promoted-float formatting.

Base InputEvent predicates use independent press/cancel flags. `IsActionReleased` queries InputMap even for a canceled event, so a matching canceled press reports a released action status and an unknown action still fails validation. Base `Accumulate` returns false for non-motion events; mouse motion and screen drag use their pinned indexed/compatible merge rules. Non-positional `XformedBy` returns the same borrowed event; positional overrides return validated caller-owned copies. InputMap registration and deadzones are case-sensitive and validated before mutation; action and binding collections are immutable snapshots of live binding references. Removing an existing binding or erasing all bindings invalidates pressed contributions; removing an absent binding is a no-op. Exact InputMap binding lookup now uses the same family-specific action matching as event queries, including modifier release rules, controller direction/deadzone and first-binding order. Public synthetic `IsMatch` can recognize a physical source through another action, but map registration, lookup and removal keep those event families distinct. Known key names, origin markers, unset text and the action-map separator/fallback now use their audited display and translation rules. Concrete event wording is audited in managed code; native platform verification retains separate coverage rows.

`InputEventAction` stores an ordinal action name, any signed index (negative values select the slot after mapped bindings), a pressed flag and finite clamped strength. Parsing rejects a resolved index beyond 31 before mutation. It tracks contributions by action, device and selected index: a zero-strength press stays pressed, and releasing one explicit index preserves the others. Changing a registered synthetic binding invalidates cached contributions before public change handlers. `AsText` skips synthetic bindings, uses the first concrete binding, and falls back to the action name. Concrete localized wording has a completed managed audit; native and other-platform limits remain on their owning rows.

A temporary allocation probe on Linux/.NET 8 warmed one active Control under one CanvasLayer for 32 dispatches, then measured 134,144 managed bytes over 128 `Viewport.PushInput` mouse deliveries. The diagnostic print was removed after measurement; the normal GUI ownership test remains. This path already creates disposable positional copies and does not meet ADR 0014's zero-allocation hot-path gate. No native or callback-external allocation claim follows from this measurement. Input dispatch needs a contract-preserving ownership design and an active/idle allocation check before the full mouse type can be marked complete.

For native SDL key events, the display adapter records the event's logical key, maps its scancode to a physical key, and derives the unmodified layout label from that scancode separately. The label may be a non-Latin printable key and need not equal the logical key; non-Latin printable scalars are normalized to invariant uppercase key identities. Left/right control, shift, alt, and GUI scancodes produce the matching `KeyLocation` on press and release; other scancodes use `Unspecified`. The adapter currently leaves `InputEventKey.Unicode` at zero; committed text uses a separate event. SDL key events have no produced text scalar, while text-input events may contain multiple scalars or an IME commit without a key-event identifier. A native per-key Unicode source with verified IME/composition semantics is required in the first native keyboard/text adapter slice. Caller-created `InputEventKey` values may supply a Unicode scalar directly.

## Native controller host

`DisplayServer` initializes SDL gamepad and joystick handling alongside video, opens each device, and maps native instance IDs to reusable logical IDs. The first event pump announces controllers already present; later hotplug and removal change metadata before callbacks. Recognized gamepads use standardized button/axis events; unmapped joysticks use raw values without double delivery. A removal clears only that device's raw and mapped contributions. `Input.GetConnectedJoypads`, identity/capability queries and the typed [`JoypadInfo`](../classes/JoypadInfo.md) snapshot are lock-serialized. Mapping overrides persist in Input, upgrade current devices only on request, apply on a future connection and can restore raw delivery on removal. SDL binding syntax beyond GUID/name, global database precedence and platform-specific Steam/XInput info remain Partial.

Native rumble and LED calls use device capabilities. Weak/strong magnitudes are retained after a timed effect expires, while active-state queries count down from the requested duration capped to about 65 seconds. The project setting supplies the startup unfocused policy; changing Input's property while unfocused releases pressed state and stops rumble. The host asks SDL to deliver controller events in the background, then applies this policy itself. Physical controllers and native driver allocations remain unverified. A warmed Linux/.NET 8 probe measured 28,672 managed bytes for 128 active virtual-button events (224 per event) and zero bytes for 128 idle event pumps on both dummy and Wayland; the temporary typed event ownership path remains an ADR 0014 allocation gap.

[InputGamepadNativeTests](../../tests/Electron2D.Tests/InputGamepadNativeTests.cs) uses SDL virtual gamepad and raw joystick devices on dummy and Linux Wayland. It verifies initial and later connection callbacks, failure continuation, mapping transitions, raw/standardized button and axis values, device isolation, action and SceneTree delivery, rumble/LED callbacks, ignored vendor/product IDs, focus suppression and Engine.Run project settings.

SDL keys mapping writes by GUID. An immediate update or removal uses one native write for the group. The host commits the process-local override and refreshes connected devices only after SDL accepts the write. If SDL refuses the write, the API throws `InvalidOperationException` and keeps the previous overlay, device IDs and held input. A deferred override is tried at discovery before choosing standardized or raw delivery. On refusal, the host discards the pending override, retains the last accepted policy and continues discovery. The shared-GUID test covers both refusal paths, retry and raw delivery after reconnect.

## Handheld vibration

The Android window host resolves the default device vibrator from the application context, using `VibratorManager` from API 31 and the vibrator service on earlier versions. API 26 and later use a one-shot effect. Supported explicit strengths are rounded to the Android 1–255 range. Earlier APIs use the timed vibrator call at system strength. Requests hold no activity reference or gamepad state. See [Input](../classes/Input.md#handheld-vibration) for the manifest entry and argument rules.

On an API 35 emulator, the Android vibration service recorded the default 500 ms request at system strength and a 173 ms request at half strength from a public API consumer. This verifies system delivery. Physical output and the legacy Android paths require separate verification.

## Native window observation

[DisplayWindowEvents.Input](../classes/DisplayWindowEvents.md) adds a native-window observation phase to the existing parser. It sees committed raw/action state before scene dispatch for native, manually parsed and emulated events. Tagged events select their ID; untagged events broadcast to the captured live cohort. Active native-window observers require the display owner thread before mutation. A failing observer cannot suppress other publishers or scene delivery; stopping the loop skips stale scene input. Source disposal and registration affect subsequent recipient snapshots. Prepared success-path dispatch retains zero managed allocation; native SDL event construction remains a separate allocation gap.

## Action state and delivery

Action polling aggregates the strongest effective and raw contributions independently. An analog sample below the action deadzone retains raw strength without pressing the action. GetAxis subtracts effective strengths. GetVector subtracts raw strengths and applies one circular deadzone, using the mean of the four action deadzones by default. Each event updates the first matching binding per action in registration order. A later binding can qualify the action for exact polling without changing the first binding's status. Programmatically submitted axis magnitudes can produce raw strengths greater than one.

ActionPress sets a finite clamped manual contribution without invoking callbacks. A mapped event whose first binding reports a release clears the manual contribution. ActionRelease clears manual and parsed action state while preserving raw device polling and independent virtual control holds. It records a release with no event identity when the action is no longer held. A virtual control retires only its own hold. Binding edits invalidate manual and parsed contributions even when an observer throws. Removing the action or replacing the entire project map discards the previous state.

An action records one aggregate press or release edge. Process and physics each consume their window at completion, including callback failures. The latest mapped input supplies exact eligibility for manual and parsed action state, and an explicit manual press or release is exact. Exact transition queries qualify the same edge as permissive queries. An exact match that arrives during a hold can expose the original press edge in a still-open window. By-event queries keep its original object identity. Virtual holds remain exact independently of mapped input.

ParseInputEvent resolves mapping and owner/lifecycle eligibility, commits state, then delivers synchronously under ADR 0038. Native window observers precede scene routing. UseAccumulatedInput defaults to true and combines consecutive SDL mouse motions from the same window and device. The display drains motion at queue boundaries and pump completion. FlushBufferedEvents drains pending native motion and pumps MIDI on the eligible owner. Calls during input delivery fail before draining. Pointer emulation and positional viewport localization allocate temporary resources.

## SDL pen input

The display pump keeps position, pressure, tilt and tip state by SDL pen ID and window. Hover delivers an [InputEventMouseMotion](../classes/InputEventMouseMotion.md). The tip starts an InputEventScreenTouch contact with its own index. Movement and axis changes during contact deliver an [InputEventScreenDrag](../classes/InputEventScreenDrag.md) on that index. Pressure is clamped to 0–1. Each tilt component is the sine of the SDL tilt angle. The eraser flag follows the SDL tool state. Consecutive motion and axis updates for the same pen and timestamp produce one movement sample.

Tip up releases the contact. Proximity exit cancels that pen's contact and clears its samples. Focus loss and a window close request cancel the window's pen contacts and clear its samples. Programmatic disposal retires the window's pen holds and any mouse emulation owned by those contacts without dispatching input from the retiring window. The adapter drops SDL's pen-derived mouse and finger copies. With `Input.EmulateMouseFromTouch` enabled, the existing first-contact policy can produce one mouse stream from the contact, carrying the drag metadata on its mouse motion. SDL pen button events use SDL's mouse assignments (right, middle, X1, X2). They publish mouse button events with the pen's device ID, and hover motion carries that pen's held button mask across native windows. A release clears the hold by pen ID and button and is delivered with the SDL event window's ID and coordinates.

`ELECTRON2D_TEST_PEN_INPUT=1` exercises the public display pump and nested viewport with events injected into the SDL queue. Physical tablet drivers and tool switching require separate verification.

## Verification

`tests/Electron2D.Tests/Program.cs` covers validation, complete stored event-property discovery/defaults, duplicate bindings, the 32-source ceiling, modifier exactness, pre-mutation owner/execution rejection, state-before-callback ordering, reverse stage order, handled input, independent process/physics transitions, callback failure aggregation, parse re-entry, failure-safe binding invalidation, raw-strength vector composition, direct actions, mouse/controller state, atomic event accumulation, event transforms including unchanged pan delta, release-all, permanent singleton registration, and zero warmed non-emulated managed allocation. Emulation checks cover defaults, first-touch ownership across devices, pairing across setting changes, mapped synthetic mouse state, mouse-to-touch scene delivery, recursive suppression, and callback failure continuation. The optional SDL dummy-driver suite checks native pointer modifier translation. `InputActionSettingsTests` verifies typed project-file round-trip, map replacement and rollback, event families, and warmed matching allocation in managed code.

The SDL dummy-driver suite also checks that a key's scancode label is independent of its logical keycode, that release clears label state, that non-Latin label code points retain their key identity in the mapper, and that all eight side-specific modifier scancodes plus an ordinary key carry the expected location on press and release. The [Windows layout suite](display-server.md#native-keyboard-layouts) switches two real input locales and checks that a held key's SDL release retires its original label and bound action. The [X11 layout suite](display-server.md#x11-keyboard-layouts) exercises native XKB switching and XTEST delivery on an isolated X server. Physical keyboard input still requires a separate check.

The modifier-bearing event base uses the inherited `Device` descriptor with keyboard default 16; mouse and gesture descendants override the default through their concrete type. Autoremap chooses Meta on macOS or Control elsewhere, clears those bits when disabled, and prevents direct writes while enabled. `SetModifiersFromEvent` copies that policy atomically and notifies property-list observers when the policy changes. Native SDL key events omit their own modifier bit while keeping other held bits; injected dummy and Wayland events verify both sides of Shift, Control, Alt and GUI on press and release. Physical keyboard behavior remains unverified.

The `ELECTRON2D_TEST_INPUT_POINTER=1` profile also tests the [animated cursor snapshot](display-server.md) by comparing RGBA pixels, dimensions and hotspot at SDL color cursor creation. It checks frame changes, source disposal, failed requests and system cursor reset.

The optional `ELECTRON2D_TEST_INPUT_POINTER=1` Wayland run opens one display, verifies five native mouse modes, all 17 cursor shapes, a copied custom cursor image, direct DisplayServer shape readback, unsupported warp and cleanup after closing the display. The focused `ELECTRON2D_TEST_INPUT_MODIFIERS=1` run passes on Wayland. A full Wayland display-suite run on 2026-09-24 stopped at the DisplayServer feature-capability assertion before modifier checks; an earlier run also encountered `Surface already associated with window` in its window-mode path. These remain separate display-suite issues.

The targeted `ELECTRON2D_TEST_CONTROL_HOVER=1` Wayland run verifies native Control cursor precedence, immediate refresh on default/filter/property changes and display cleanup. This synthetic input check does not establish physical pointer behavior or other-platform semantics.

### Nested viewport motion

SDL supplies window-client positions and motion for mouse and touch. Native dispatch and root PushInput with client coordinates first remove the window final transform, including content stretch. Each SubViewportContainer removes its canvas/control transform and authored StretchShrink, then the child removes its final transform. Position uses the full affine inverse, while Relative and Velocity use its basis. ScreenRelative and ScreenVelocity retain the input values through all stages.

Mouse GlobalPosition is the child viewport point in scene callbacks and the receiving canvas point in a Control callback. Local PushInput borrows the original event for the scene stage. Viewport forwarding and GUI localization use temporary events, which expire when the synchronous dispatch completes. Touch capture selects a receiver even outside its bounds and applies the same coordinate transforms. [ViewportMotionTests](../../tests/Electron2D.Tests/ViewportMotionTests.cs) checks these boundaries with hand-computed vectors and an SDL queue fixture whose public Control draws a marker at the received point.

Viewport localization preserves raw Input state and the original by-event transition identity; a positional copy has a distinct InstanceID. All six positional XformedBy implementations validate derived finite coordinates before Duplicate, preventing unowned partial event copies on overflow. [CanvasCoordinateTests](../../tests/Electron2D.Tests/CanvasCoordinateTests.cs) verify this boundary, disposal on callback failure and local-coordinate borrowing; native injection is covered by CanvasCoordinateRenderingTests.

The permanent typed ui_home/ui_end defaults use Key.Home/Key.End and the existing project-setting reload path. [Slider](../classes/Slider.md) consumes them as range endpoint requests, alongside matching-axis direction actions; unhandled opposite-axis input remains available to GUI focus traversal. These actions remain rebindable. Slider repeat uses the existing internal scene-processing lane and controller action state.

[Shortcut](../classes/Shortcut.md) and [InputEventShortcut](../classes/InputEventShortcut.md) execute through the Node shortcut stage after GUI handling and before unhandled-key/general input. Button contexts, groups and tooltip presentation use the [button component](gui-buttons.md). Contact capture, multiple mouse buttons, transformation, cancellation, pause and callback ownership are covered by GUIButtonRoutingTests; this does not add native pan/magnify recognition.


## Stationary cursor refresh

Viewport.UpdateMouseCursorState routes a temporary internal mouse-motion event through its containing Window, using native pointer coordinates and the global canvas inverse. Parent GUI overlap is evaluated before nested viewport forwarding. Node input/unhandled callbacks omit internal events; GUI motion and passive physics hover still execute. Active frame/input/lifecycle requests coalesce at a safe point and refresh callbacks cannot recursively refresh. Detached viewports without a Window are unchanged; inactive Window and off-owner access fail explicitly.

Input.SetDefaultCursorShape preserves immediate Control cursor precedence and, for a changed default, emits internal motion from the last parsed client pointer position. An identical default is a no-op. Synthetic motion clears mouse velocity while preserving real button polling, and never emulates a physical press/touch. Both paths use the existing scene GUI workflow and temporary event ownership.

## Control click capture transfer

Control.GrabClickFocus transfers current viewport mouse capture at a coalesced deferred boundary. Held primary buttons release the old control directly and press the new control in the next deferred batch with internal device identity. Keyboard focus, global Input state, parent bubbling and ordinary scene input stages are unaffected. Removal/disposal, real releases and retargeting cancel stale work; callback failures retain cleanup and continuation. Control pointer coordinates use the existing canvas/viewport/window transformations, including embedded native warp. See [Control](../classes/Control.md#pointer-capture-transfer-and-coordinates).

ControlPointerTests checks coalescing, two deferred batches, primary buttons, transformed coordinates, keyboard-focus isolation, disposal/viewport removal, singular transforms, exceptions, physical-release cancellation and 64 warmed same-target requests with zero managed bytes. Native Wayland GPU/compatibility tests verify actual capture-driven pixels and explicit unavailable warp/desktop-position boundaries. Dummy compatibility uses nearest sampling for executable embedded warp coordinates. Other platform/hardware verification remains separate.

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

The [complete processing metadata contract](scene-tree.md#complete-processing-metadata-and-callbacks) permits coordinated stored-value reads and current-group writes for all callback switches and priorities. All six public callback switches are stored; internal switches are runtime-only. Actual input remains owner-delivered, and this metadata grants no physical/render/hierarchy mutation.


## Keyboard name conversion

OS.GetKeycodeString and OS.FindKeycodeFromString connect stable key labels with typed
key identities. InputEventKey uses the same internal formatter. To persist a parsed
chord as InputBindingSettings, split its CodeMask into Keycode and ModifierMask into
Modifiers. Store it in an InputActionSettings project definition, load the project in
a fresh process and call InputMap.LoadFromProjectSettings. Ordinary Input.ParseInputEvent
then drives the same exact action matching and press/release state.

The named parser deliberately accepts the known table only: an unnamed character may
format as a Unicode scalar while parsing that text still returns None. The literal
Unknown is the named sentinel. Unknown prefixes are ignored and whitespace is not
trimmed. IsKeycodeUnicode classifies unmodified key identities, including keypad
characters; it is not a produced-text or scalar-validity predicate. Native per-key text
still requires its documented producer and is not inferred from these names.

The current Linux managed/JIT/NativeAOT checks require no display or renderer. The
independent C++ table/classifier fixtures include Linux, Windows and macOS vocabularies;
foreign runtime execution and actual keyboard layouts remain separate platform checks.

[Accessible GUI drag and custom native actions](../classes/AccessibilityServer.md#custom-actions-and-accessible-drag) connect focused keyboard commands, typed source/target payloads, preview ownership, source context and native callbacks. LineEdit rejects incomplete capacity before consuming data; text caret/history and intrinsic read-only guards remain active.

[Contextual native navigation](../classes/AccessibilityServer.md#contextual-navigation) connects custom container position/help, direct keybinding metadata from real button/menu sources, class names and role descriptions. The owning contract defines override, lifecycle and verification boundaries.

Windows native-menu accelerators share the display logical-key conversion. Browser, media, application and system-key aliases resolve to the existing Key identities before accelerator matching. The modal adapter uses the pinned SDL Windows scancode map and current SDL layout rather than a second virtual-key identity policy; see [native menus](native-menus.md#keyboard-producer).

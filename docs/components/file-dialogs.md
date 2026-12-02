# File dialogs and operating-system file actions

Last updated: 2026-10-28

FileDialog : ConfirmationDialog provides an executable file/directory browser through the current embedded Window host. It composes DirAccess, ItemList, HSplitContainer/VBoxContainer, LineEdit, OptionButton and MenuButton. OS is a retained permanent static service registered as `OS`; callers cannot dispose or unregister it. No public Instance accessor exists.

## Browser flow and invariants

Resources, UserData and FileSystem select a real directory owner. Access changes reset root/history/filename. CurrentDir navigates relative to the current directory; CurrentPath splits virtual roots without corrupting `res://` or `user://`. RootSubfolder retains the authored string and applies a canonical lexical directory boundary. DirAccess supplies virtual-root and symbolic-link policy; this UI boundary is not a filesystem security sandbox. Failed navigation restores the prior directory.

The unrestricted filesystem browser refreshes its Drives menu from one platform snapshot each time the menu opens. Selection follows the displayed path. If the volume disappears while the menu is open, the usual navigation error leaves the current directory intact. Android exposes the menu from API 30, when the system provides volume root paths.

The list places directories first, applies case-insensitive glob file-type patterns and filename substring filtering, and supports natural name/type or modified-time ordering in both directions. Hidden-file listing uses DirAccess.IncludeHidden. Thumbnail/list arrangements use the exact FileDialog theme icon/color/size keys and shared path-to-borrowed-texture providers. Favorites and recents are copied shared scoped lists, with normalized trailing separators and toggle/reorder/activation and a 20-entry recent history per access scope, preserving other scopes; stale matching directories are pruned. Shared configuration reads/writes belong to the first authoring thread; tree-attached operations also require the scene owner.

The cross-platform file-dialog regression creates an actual hidden entry for the
host: a leading-dot name on Unix and the Hidden filesystem attribute on Windows.
Its strict filtered-count, hidden-toggle, multi-selection and root guards remain
unchanged. The Windows diagnostic runs the complete existing file-dialog selector
before the long full-runtime suite, requiring raw exit 0 and its completion marker.
Selection assertions compare canonical filesystem paths so Windows accepts both
separator spellings while retaining exact destinations, order and hide checks.
These fixture corrections do not change file-dialog runtime behavior.

The filename-filter toggle controls its input; turning it off clears filtering. Changed programmatic filter values show the input and emit the committed string. Required listing refresh continues after a failed observer. This corrects the pinned comparison source's erroneous filter-control event payload to the documented string. Icon callbacks may change filters during refresh; bounded retries settle against the final state or fail explicitly. Filtering, enumeration, option reconstruction and native OS actions are cold blocking operations; they are not zero-allocation real-time operations.

OpenFile/OpenFiles return existing scoped files; OpenDirectory returns the selected directory or the current directory; OpenAny accepts either kind. SaveFile validates the parent and selected extension, and optionally opens the owned overwrite confirmation. Acceptance emits a destination and never writes/replaces its contents. Cancellation of overwrite retains the browser and original file. Folder creation accepts one leaf name, creates it through DirAccess, then navigates into it. Context and independently rebindable shortcuts support refresh, parent navigation, hidden files, filter/path focus and trash. Context copy uses DisplayServer's clipboard; show-in-file-manager uses OS.

Custom options recreate real CheckBox or OptionButton controls. Values/defaults/names are copied and indexed fields are stored after OptionCount. Defaults clamp to checkbox 0/1 or choice bounds. GetSelectedOptions returns an owned read-only dictionary snapshot of FileDialogOptionValue; duplicate keys use the last configured option. Returned controls/textures are borrowed, owned children and directory handles are disposed with the dialog. Current selection/path, callbacks, shared lists, transient dialogs and filter-input toggle are runtime-only. PackedScene/file factories reconstruct the complete control graph.

## Native and platform boundary

UseNativeDialog intercepts inherited Show/Visible/Popup/centered variants and PopupFileDialog. A supported filesystem request uses DisplayServer's asynchronous chooser: the Linux FileChooser portal or the existing SDL path on other hosts. Pending ownership prevents disposal; copied native results are delivered during owner pumping and update the current path before selection/cancel events. Request mode/filters are captured at presentation. OpenAny and unsupported extension patterns fail explicitly; MIME-only filters execute through the Linux portal and remain unavailable on extension-only backends. Native checkbox/choice options execute through FileDialogWithOptionsShow when NativeDialogFileExtra is present. Resource/user access, RootSubfolder and empty native labels/captions retain the custom browser; the standard portal cannot constrain a root. Inherited independent native child windows and semantic/scaling facilities retain their owner prerequisites. Automatic sandbox-native preference requires an OS sandbox probe and is not claimed here.

`OS.MoveToTrash()` calls desktop Linux GIO, the [Windows Shell recycle adapter](windows-trash.md) or the [macOS Foundation trash service](#macos-trash). GIO owns mount policies, collision names, metadata and symbolic-link handling. An unsupported request reports an exception; there is no permanent-deletion fallback. Multi-selection trash refreshes the listing even after a later operation fails. System internal mounts such as the current `/tmp` can refuse trash. Mobile and browser profiles require their own trash backends. Windows supplies per-request STA ownership, recycle-only veto/completion checks and native recovery metadata. OS.ShellOpen delegates default URI/path opening to SDL. [ShellShowInFileManager](file-manager.md) uses native Windows Shell and Linux FileManager1 navigation, with a folder-only fallback on Linux when the service is unavailable. macOS native selection requires its backend.

### macOS trash

`OS.MoveToTrash()` accepts ordinary paths and resolves `res://` and `user://` before calling [Foundation FileManager](https://developer.apple.com/documentation/foundation/filemanager/trashitem(at:resultingitemurl:)). The file URL names the entry itself, including a symbolic link to a directory. Foundation owns the trash location and collision naming. A failed request raises `IOException` and leaves the source in place. An unavailable service raises `NotSupportedException`.

The [macOS trash workflow](../../.github/workflows/macos-trash.yml) defines the public Release consumer checks on hosted macOS arm64 and x64. The consumer checks the system Trash, restores the file, populated directory and symlinks, and compares their contents or link target. It also checks absence, permission refusal and invalid arguments. Use the run's checked-out SHA and job results as evidence for each architecture. This profile covers the managed source build and the runner's home volume. Finder restoration UI, app sandbox entitlements and release packages have separate verification gates.

The [first hosted run](https://github.com/edwardgushchin/Electron2D/actions/runs/46890655975) verified native recovery on arm64. Its x64 job reached the 20-minute limit during the cold build. The [workflow history](https://github.com/edwardgushchin/Electron2D/actions/workflows/macos-trash.yml) shows both architecture results by commit.

## Verification

The [Android drive-menu profile](../../tests/Electron2D.AndroidTests/DriveMenuChecks.cs) opens the same embedded FileDialog before mounting, after mounting and after unmounting a virtual disk on API 35. It checks the displayed rows, navigation to the mounted root and the path-specific error when a row outlives its mount.

FileDialogTests exercises all five selection modes, filters/hidden files, root rollback and virtual-root identity, copied options and current result types, overwrite cancellation/confirmation, invalid save parents, folder creation, built-in shortcut gates, failed/reentrant filter/icon observers, favorites and fresh-process saved scenes. An isolated child on the home filesystem sets XDG_DATA_HOME to its owned temporary directory, verifies recoverable content/metadata and preservation of a symlink target, then removes only that fixture.

DisplayServerDialogTests verifies all native presentation guards, custom-option fallback, pending disposal and copied callback/cancellation lifecycle. It injects completion data and does not establish physical native chooser acceptance. FileDialogRenderingTests drives real SDL keyboard/pointer events and verifies browser pixels on current Linux Wayland GPU and compatibility. PNGs are visually inspected. Nested context anchors use their actual embedder once; teardown with an active nested tooltip no longer submits deletion to a closed tree queue. The retained-render fixture temporarily uses zero tooltip delay so any initial pointer tooltip is prepared before measurement, then restores the setting. Each backend renders 64 retained frames after 32 warmup frames with zero measured owner-thread managed allocation at a fixed target size. Cold listing, pointer copies, OS/native memory, other platforms and owner acceptance remain separate limits.

Owned public types: [FileDialog](../classes/FileDialog.md), [FileDialogAccess](../classes/FileDialogAccess.md), [FileDialogMode](../classes/FileDialogMode.md), [FileDialogOption](../classes/FileDialogOption.md), [FileDialogOptionValue](../classes/FileDialogOptionValue.md), [OS](../classes/OS.md). Decisions: [0004](../decisions/product.md#adr-0004), [0008](../decisions/scene.md#adr-0008), [0038](../decisions/input.md#adr-0038), [0040](../decisions/display.md#adr-0040), [0051](../decisions/enum-identities.md#adr-0051), [0083](../decisions/rendering.md#adr-0083), [0095](../decisions/singleton-services.md#adr-0095).

## Native popup integration

Native dropdown/context anchors now resolve through the containing viewport into the actual embedded or native popup parent. Native custom menus remain canvas-rendered menus; system menus retain the separate NativeMenu prerequisite. Transparent native popups require compatibility; for the GPU backend configure the borrowed popup's `Transparent=false` while hidden before opening. Owned internal-popup runtime configuration is reapplied after scene restoration; explicit authored PopupMenu nodes retain their own stored Window properties. See [native popup presentation](popup-windows.md#native-popup-presentation) for geometry, lifecycle and verification limits.

Native message boxes and pre-startup OS.Alert use [the native alert contract](native-alerts.md); chooser callbacks and lifetimes remain the asynchronous path described here.

[Linux native FileChooser](native-file-portal.md) now consumes combined and MIME-only filters through the existing native presentation path. All Recognized combines both extension and MIME rules while preserving the synthetic/original filter indices. Actual GPU/Compatibility scene consumers receive the copied result; the installed Wayland portal also passes native file selection, selected-filter identity and cancellation. Native options now use the [typed checkbox/choice path](native-file-portal.md#native-checkbox-and-choice-controls); root and unrepresentable captions retain the custom browser.

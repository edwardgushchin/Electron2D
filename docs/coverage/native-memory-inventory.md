# Native memory ownership inventory

Last updated: 2026-11-05

This routes the remaining allocation work required by
[ADR 0016](../decisions/core-object-runtime.md#adr-0016). A qualified allocation
domain is not a qualified library, process or composed memory monitor. Every
unqualified boundary below stays open; this inventory introduces no exclusions
from the required managed/native contract.

## Recorded boundary

The baseline `6f49a25a9` runtime assembly declares **2124 P/Invoke imports in
38 library-name families**, including internal bindings and platform-specific
imports that are not necessarily exercised on Linux. The Release test consumer
contains **66 ELF payload files**, including duplicate aliases. Its native
dependency records expose closures hidden by the top-level bridge names.
These are metadata and dependency counts, not allocation counts or proof of
execution. The mesh allocator registration adds one private import; the
hash-bound refreshed snapshot records **2125 imports in the same 38 families**. The shaping refusal epoch and actual shaping/auto-hinting version queries add three more. The video allocator installation and shared callback query add two; that compiled snapshot recorded **2130 imports in 38 families** at `bin/ogv-bridge-allocation/2026-10-29/compiled-imports.json`. The later TLS source profile adds provider-version/verification imports and the framework cryptography PAL family beyond that baseline; its provider/runtime ownership remains open.

The reflection exporter, assembly identities, complete import records and
`readelf -d` payload records are retained under
`bin/native-memory-inventory/2026-10-29/`. The export inspects compiled
DllImport metadata, including generated LibraryImport thunks. Source review also
starts at [NativeLibraries](../../src/Properties/NativeLibraries.cs), native
producer recipes and dynamic loading sites. BCL/runtime imports, runtime-loaded
OS plugins and target-specific static closures require their own audit; they
are not silently covered by this assembly snapshot.

## Engine and codec families

| Import family | Owned producer / closure | Current qualification and remaining work |
| --- | --- | --- |
| `Electron2DENet` | [shared C ledger](../../tools/enet-native/memory.c), ENet, FastLZ, zlib and Zstandard | Direct native payload, host/packet/file/streaming-codec domains have allocation-boundary evidence. This does not instrument unrelated libc/runtime storage. |
| `FAudio` | [audio producer](../../tools/audio-native/CMakeLists.txt), FAPO/effects and platform output | Engine/effect callbacks are tracked. SDL output also allocates device/staging storage through SDL_malloc in `FAudio_platform_sdl3.c`; it follows the open SDL boundary. Decoder and platform closures need complete allocation routing evidence. |
| `freetype` | [private font producer](../../tools/font-native/CMakeLists.txt), PNG/zlib, WOFF2/Brotli and auto-hinter HarfBuzz | FT_Memory and the qualified WOFF2/private auto-hinter domains are tracked. Preserve actual source/profile identity and do not transfer that result to desktop shaping. |
| `HarfBuzzSharp` | Separate desktop shaping library, selected by NativeLibraries | The selected [source producer](../../tools/shaping-native/README.md) routes original face/font/buffer/table/cache allocations to the shared C ledger, including native exit. Native-thread refusal detection and checked lazy construction protect publication/retry. It shares the single upstream source/version pin with the private FreeType auto-hinter. Runtime preparation rejects mixed versions. Foreign targets, final package qualification and C++/OS provider closure remain open. |
| `Electron2DTextBreak` | [text producer](../../src/Servers/Text/Native/CMakeLists.txt), private ICU, PCRE2 and MSDF | Qualified owned callbacks and generated overrides cover their documented domains. Managed/runtime/module composition and delivery remain separate. |
| `Electron2DWebP` | [WebP/SharpYUV](../../tools/webp-native/CMakeLists.txt), static codec/demux/animation | Both utility allocator variants and SharpYUV use the immutable caller allocator. See [WebP evidence](performance-producers.md#webp-owned-allocation-domain-2026-10-29). |
| `Electron2DMesh` | [meshoptimizer](../../tools/mesh-native/CMakeLists.txt), allocator.cpp and simplifier.cpp | The connected mesh allocation slice uses the pinned library's allocator hook. Preserve throwing-new semantics, typed failure, full scratch retirement, pristine topology and public all-surface atomic publication. |
| `Electron2DOGV` | [OGV producer](../../tools/ogv-native/CMakeLists.txt), one Ogg/Vorbis/Theora closure | The [complete portable codec domain](performance-producers.md#complete-ogv-codec-allocation-domain-2026-10-29) covers every original codec allocation, direct context/frame/packet storage and real owner-table capacity through immutable pure-C callbacks. Native C abort/rollback protects unchecked allocation paths; callbacks suspend the jump frame. Startup/runtime refusal, terminal state, full drain/retry, independent lifetime and prepared replay are checked. Managed/runtime composition, release and foreign-host qualification remain open. |
| `Electron2DKTX` | [KTX/Basis producer](../../tools/ktx-native/CMakeLists.txt), libktx, BasisU, detex and C++ containers | The [checked source profile](performance-producers.md#ktx-allocation-refusal-2026-11-05) routes codec C/aligned storage, returned buffers, bridge/transcoder vectors, Basis standard containers/queued captures and selected ASTC context/working arrays to the common core. Resampler failures retire partial channels before row use. Static bridge tests reject default C++ allocation on exercised Linux/Windows paths; residual utility/thread references and direct CRT/exception/locale runtime, support/provider storage, release qualification and coherent composition remain open. |
| `Electron2DWebRTC` | [WebRTC producer](../../tools/webrtc-native/CMakeLists.txt), libdatachannel, SCTP, transport and crypto | The [bridge profile](../components/webrtc.md#bridge-owned-native-storage-2026-11-05) routes owner/control blocks, handles, events, queue backing, weak capacity and retained strings to the common ledger, with native refusal/retirement and CLR/NativeAOT workflow checks. Compatible message payloads, conversion temporaries, backend objects/captures, SCTP/ICE, CRT/OS/provider storage and full bundle/foreign delivery remain open. The [unified TLS profile](../components/tls.md#unified-openssl-source-profile) selects one OpenSSL 4.1.0 pair; its [separate allocation profile](performance-producers.md#tls-original-allocation-domain-2026-10-29) qualifies the crypto heap and secure arena. |
| `Electron2DSSL`, `Electron2DCrypto` | [TLS producer](../../tools/native/build_tls.py), contexts/sessions/BIO/crypto caches | The same OpenSSL 4.1.0 source pin supplies both libraries and WebRTC; the qualified Linux PAL selects that exact pair. A tracked DTLS cookie is a narrower caller allocation. The selected [original-allocation profile](../../tools/tls-native/README.md) routes ordinary/aligned/configuration/directory allocations and secure mmap ownership to the common pure-C ledger before first use. Native failure/retry and destructor checks cover that domain. Independent libc/OS/providers, ordinary delivery and foreign targets remain open. |
| `SDL3` | SDL core, window/render/audio/input and platform backends | The [owned SDL source profile](../../tools/sdl-native/README.md) supplies the common ledger as its original allocator, including first use, cross-thread TLS cleanup and native exit. Stock SDK/package selection, direct libc/foreign backend allocations and complete provider closure remain open. This route also receives SDL_malloc requests from FAudio; it does not qualify all audio/platform allocation paths. |
| `SDL3_image` | Image provider plus its statically included codecs | ELF dependence on SDL alone does not mean every nested codec uses SDL_malloc. Audit the selected codec build and actual image call paths; independent WebP/EXR/BCL paths have their own boundaries. |
| `SDL3_shadercross`, `spirv-cross-c-shared` | Shadercross, SPIR-V Cross, DXC and its zlib/runtime closure | The observed shadercross ELF depends on SPIR-V Cross and DXC; DXC also needs libz. Compiler/object/container storage remains open. Prepared render recording is not compilation allocation evidence. |
| `Electron2DRender` | Private renderer bridge plus SDL backend and graphics driver interfaces | Existing render/GPU allocation selectors cover their documented resources. They do not compose CPU native storage or qualify every SDL/backend/host allocation. Preserve the accepted GPU-versus-CPU accounting boundary. |

The rows above describe allocation ownership domains. Their engine-owned imports now share the single Electron2D native module under [ADR 0012](../decisions/product.md#adr-0012); former subsystem names describe source components, not separately delivered libraries. SDL/shadercross/audio, FreeType/HarfBuzz/OpenSSL and host APIs retain their external identities. Consolidating files does not turn unqualified allocation domains into completed accounting.

## Platform and runtime boundaries

The other **21 import-name families** are libc; libdl; DBus; fontconfig; GTK/GDK,
GLib/GIO/GObject; X11/Xext; Windows comctl32/gdi32/kernel32/ntdll/psapi/user32;
and Darwin CoreFoundation, Objective-C and the absolute/short libSystem names.
Their owning source call sites must distinguish caller-owned buffers, retained
provider objects, borrowed references and OS/driver services. Returning an
opaque pointer or calling the correct release function alone does not establish
requested-byte current/peak accounting. Unproven ownership remains open, rather
than being implicitly excluded as host memory.

Additional boundaries outside the Engine assembly's P/Invoke table remain:

- BCL compression PAL: the isolated source-runtime component is qualified;
  ordinary runtime selection and shipping delivery remain open.
- CLR/NativeAOT heap reservation, allocation, GC/free/frozen/module lifetime and
  concurrent collection: use the existing source-runtime probes and preserve
  their explicit production limits.
- Runtime interop: the selected [UTF8 input domain](performance-producers.md#utf8-input-marshalling-domain-2026-10-29) owns 60 source-generated bindings, dynamic GIO input and explicit WebRTC/DBus/process argument buffers. Loader bootstrap, vendor marshalling, other encodings, runtime interop internals and C/C++ support allocations still need their actual ownership/publication boundary.
- Coherent composition: all required managed/native producers must share the
  same boundary and preserve a transient peak, failures, teardown and prepared
  allocation-free reads. Summing independent domain maxima is invalid.

This is a finite routing inventory of the observed imports and producer graph.
It deliberately records the remaining ownership audits as open. It does not
prove that every allocation in a dynamically loaded or foreign closure is
accounted, and cannot promote GetMonitor or the four remaining physics rows.

## System MIDI input boundary

[OS.MIDI.cs](../../src/Core/OS/OS.MIDI.cs) owns one explicit sequencer session and releases its native client, ports, subscriptions and buffered data on close/failure/engine cleanup. Virtual native source tests exercise release after callback and startup failures. ALSA query allocations are freed on success/failure; returned event storage is borrowed from ALSA. The system library owns its internal heap/pool implementation. That heap is not yet attributed to Electron2D native allocation accounting or MemoryMonitor, so handle-lifetime verification does not close the native memory contract. [OS.MIDI.WinMM.cs](../../src/Core/OS/OS.MIDI.WinMM.cs) owns WinMM handles, callback tokens and a fixed-capacity managed queue. The Windows ABI fixture exercises handle retirement on close, partial acquisition failure, disconnect and engine shutdown. WinMM and Configuration Manager heaps remain outside this ledger. [OS.MIDI.CoreMIDI.cs](../../src/Core/OS/OS.MIDI.CoreMIDI.cs) owns a CoreMIDI client, port and callback tokens and shares the bounded managed queue implementation with WinMM. CoreMIDI system allocations are outside the ledger. See [MIDI input](../components/midi-input.md).

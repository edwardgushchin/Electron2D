# Electron2D NuGet delivery

Last updated: 2026-11-14

## FreeType WOFF2 delivery

All font producers build Brotli Decoder and Common as static FreeType dependencies. The Windows, Linux, macOS and Android packages carry those dependencies inside the FreeType DLL or shared library. Apple device/simulator and Web packages carry `libElectron2DBrotliDec.a` and `libElectron2DBrotliCommon.a` alongside `libElectron2DFreeType.a` for final application linkage. The Brotli encoder and CLI are outside the runtime payload.

| Native package | FreeType producer profiles |
| --- | --- |
| Windows | `win-x86`, `win-x64`, `win-arm64` |
| Linux | `linux-x64`, `linux-arm64` |
| macOS | `osx-x64`, `osx-arm64` |
| Android | `android-arm`, `android-arm64`, `android-x86`, `android-x64` |
| iOS | `ios-arm64`, `iossimulator-arm64`, `iossimulator-x64` |
| tvOS | `tvos-arm64`, `tvossimulator-arm64`, `tvossimulator-x64` |
| Web | `browser-wasm` |

The [private FreeType checks](../tools/font-native) exercise bundled WOFF2 input. Windows runs a native check executable for host-compatible builds. Linux and macOS load the produced library, and Web runs a linked wasm32 check under Node. Android and Apple device/simulator archives or shared libraries need a matching application run to establish WOFF2 decoding on the target. The [package audit](../tools/native/package.py) checks the selected binary payload independently of those runtime checks.

Local Release checks for Brotli 1.2.1 used FreeType 2.14.3 and HarfBuzz 15.2.0. The Windows x86 and x64 and Linux x64 shared libraries decoded and rasterized the bundled WOFF2, rejected a corrupt stream, and passed allocator failure checks. The Linux x64 probe also passed with static FreeType and separate Brotli Decoder and Common archives. Repeat builds preserved the library and archive hashes. The Windows ARM64 build passed the PE architecture, dependency and export checks. ARM64 execution and the remaining Linux, macOS, mobile and Web target checks require their corresponding hosts or SDKs.

## Windows native layout

The Windows producer selects six native assets: `libElectron2D.dll`, `FAudio.dll`, `freetype.dll`, `harfbuzz.dll`, `libcrypto-4.dll` and `libssl-4.dll`. The managed API remains in `Electron2D.dll`. OpenSSL keeps its upstream major in the filename; the selected configuration omits architecture suffixes because NuGet's RID directory already separates architectures. Source pins, exported PE identity, imports, required exports and SHA-256 are checked before packaging. FreeType and HarfBuzz retain their allocator adapters. Windows, Linux, macOS, Android, static Apple and Web source builds share the [FreeType 2.15.0 recipe](../tools/font-native/CMakeLists.txt). On Apple the recipe disables the optional HVF driver to preserve the existing SDK and link requirements. Upstream lists Open Font Format Edition 5 support in its [release notes](https://freetype.org/). See [the notices](../licence/THIRD_PARTY_NOTICES.md) for source and archive identities.

`WindowsNative.targets` removes the listed retired modules, font aliases and old OpenSSL pairs from the build/publish root and every `runtimes/*/native` directory. Files selected by the application's current NuGet graph or project copy items are preserved at their exact output paths, including an independent `HarfBuzzSharp.NativeAssets` dependency's `libHarfBuzzSharp.dll` and a project-owned DLL with `CopyToOutputDirectory`. The Windows producer uses that same list before writing a new receipt. Unrelated application files are preserved. An old `Electron2D.Windows` package is rejected before copying; removing its DLLs cannot supply the new native ABI. The package delivers `Electron2D.native-manifest.json` alongside the application and overwrites the build copy on every build, including when an older copy has a newer timestamp. Windows package native assets use `CopyToPublishDirectory=Always` after the SDK resolves its publish list, so a future-dated DLL from an earlier package is replaced together with the manifest. The Windows publish checker compares all six file hashes and audits the common module's exact ABI. Build cleanup clears retired outputs and current Electron2D/SDL native filenames across all RID directories before SDK copying and protects source files already located at their output paths. SDK timestamp rules and transitive project-content ordering choose the resulting bytes. Publication clears the same paths after the SDK computes its copy groups. This removes stale copies of the common module and its native dependencies when an output directory is reused for another RID. Both stages write `Electron2D.application-native.sha256` for files explicitly selected by application project items or independent NuGet dependencies whose names are covered by cleanup. Each resulting output path receives one SHA-256 after copying, including selected copies of current modules in other RID directories. Engine and SDL package assets remain governed by their own manifest and dependency checks. The build records its receipt in `FileWrites`. The audit checks these relative paths and SHA-256 values, so project-owned DLLs and independent NuGet assets can coexist with the engine's source-built `harfbuzz.dll`. The receipt is removed when these outputs are absent. The audit scans files across the same native directories and accepts hash-verified application files with retired names, current manifest filenames or native filenames declared by the selected SDL dependencies. A current-RID engine file must still match the engine manifest. Unlisted foreign files and checksum mismatches are rejected. Empty runtime directories can remain after cleanup. Older publications without this receipt retain the dependency-based HarfBuzz check. SDL core/image/shader dependencies retain their own names and package versions.

HarfBuzz fetches enable Git long paths for its upstream font fixtures on Windows. The complete source revision and tracked-content checks still run before configuration. Immutable native sources and licence bytes use explicit Git checkout attributes. Native build recipes use LF on every host, so their source receipt has the same inputs in Windows and Unix checkouts. `tools/native/test_windows_checkout.py` checks the original native pin hashes with `core.autocrlf=true` and exercises the source validator against a changed file.

`tools/native/test_windows_delivery.py` exercises clean and contaminated build/publish directories for all three Windows RIDs, preservation of selected application NuGet/project assets, replacement of future-dated package DLLs and manifests, and rejection of old package assets. These MSBuild checks use fixture bytes. Qualification of native execution requires the produced DLLs and a public consumer. The publicly restored `Electron2D.Windows 0.2.0-alpha` inspected on 2026-11-14 still contains the retired subsystem layout and OpenSSL 3. A newly produced and qualified platform package is required before ordinary consumers can use this layout. Native production, public-consumer execution and publication remain separate gates.

A private prerelease consumer supplies its exact expected native version to the notice audit with --native-package-version; the ordinary release default still requires the product version. Native dependency versions, filename/license classification and source, license and notice byte comparisons remain strict.

The desktop publish checker accepts an optional third application-name argument (default CharacterMovement); the movie consumer uses Consumer. It checks a self-contained managed publish, since NativeAOT embeds the engine instead of shipping Electron2D.dll.

Movie recording requires the current four-export audio bridge: e2d_audio_select_output, e2d_audio_output_latency, e2d_audio_create_offline_master and e2d_audio_mix_offline. Source receipts/package and publish validators require all four; an older native bundle does not provide the new offline entry points. [Movie writing](components/movie-writing.md) records the executed package and host scope.

## Maintainer audio asset selection

Repository consumers importing `tools/native-consumer.props` honor an explicit `Electron2DAudioNativeLibrary` on Linux and macOS. Pass an absolute path to an already built, audited library for the selected RID, for example `dotnet build tests/Electron2D.Tests/Electron2D.Tests.csproj -c Release -p:Electron2DAudioNativeLibrary=/absolute/path/libFAudio.so.0`. The same property applies to `dotnet publish`. The consumer target copies it after ordinary package assets into `runtimes/<RID>/native/libFAudio.so.0` or `libFAudio.0.dylib`, even when the selected file is older than a packaged copy. A missing explicit file fails the copy. An unset property retains ordinary package selection; other platform profiles do not copy this desktop override. It invokes no native compiler and changes no restored package or cache file. The caller must select the matching target ABI; package/publish export and architecture audits remain required.

Source-built packages use [FAudio 26.11](../src/Vendor/FAudio/UPSTREAM.md) with SDL 3.4.20. The payload is `FAudio.dll` on Windows, `libFAudio.so.0` on Linux, `libFAudio.0.dylib` on macOS and `libFAudio.so` on Android. iOS, tvOS and the nonthreaded `browser-wasm` audio profile use `libFAudio.a`. The C and managed versions use ABI 0. Local qualification built the audio producer from scratch and incrementally for Windows x86/x64/arm64 and Linux x64. The Windows x86/x64 and Linux x64 libraries rendered PCM across unity-SRC and tiny-ratio transitions in two offline engine lifecycles. A Linux static link also passed the offline probe. A local Windows x64 package delivered the rebuilt FAudio to a published .NET consumer, which passed native sample, output switching and effects checks with the SDL dummy audio driver. Apple Mach-O, Android and browser execution require their target SDKs and hosts.

The locally restored Linux x64 `0.1.0-alpha` FAudio asset checked on 2026-10-19 has SHA-256 `1812b5cedffa899f488d4fea00eef2b44d7d48d1d454c3c2068610255a268fa5` and lacks both offline exports. Default restore of that asset still requires a newly produced, audited and published platform bundle before movie recording is available. The explicit-library path permits development execution with the existing approved producer while that publication gate remains open.

`tools/native/test_audio_delivery.py` executes the actual MSBuild targets for both Linux/macOS RIDs, stale build/publish copies, paths containing spaces, an absent publish directory, missing-file failure and unchanged default/foreign selection. The fresh consumer protocol in `tools/native/test_consumer.py` also exercises ordinary audio followed by eight real RGB movie frames, 6,508 PCM frames at 48 kHz/59 FPS and one End. Local Linux x64 project-reference and package-consumer execution is recorded separately from foreign-host execution and publication.

## Maintainer bridge asset selection

Repository desktop consumers honor `Electron2DNativeLibrary` on Linux, macOS and Windows. Pass an absolute path to the complete built module to `dotnet build` or `dotnet publish`. It replaces the packaged file at `runtimes/<RID>/native/libElectron2D.so`, `libElectron2D.dylib` or `libElectron2D.dll`, including when its timestamp is older. Publish conflict selection preserves unrelated assets. A missing explicit file fails; an unset property retains ordinary package selection. The override invokes no native compiler and changes no package cache.

All engine-owned bridge entry points, including PNG encode/decode and WebP encode/decode/memory, belong to the common allowlist in `tools/native/exports.txt`. Package admission checks the complete module, target architecture, loader identity and relative TLS tuple; its private codec closure cannot resolve global ICU/KTX/WebP/OGV implementations. Per-component overrides are removed. External SDL/audio/font/shaping/TLS selection retains its existing contract. `tools/native/test_native_delivery.py` exercises build/publish replacement, missing files, paths with spaces and publish conflicts. Linux source staging also runs `check_dispatch.py` to verify cold allocation/text before binding the exact selected SDL handle.

The following receipts describe earlier component layouts and do not qualify the common module.

The 2026-10-25 Linux development admission rebuilt the bridge from the pinned
1.6.0 archive and passed the native bridge executable, actual self-contained CLI
admission and public exact-RGBA consumer. The same CLI rejects the retained
encoder-only library. This does not qualify the downloaded platform bundle for
release: its consumer delivers 101 notices while current source has 102, missing
LineBuilder-LICENSE.txt and retaining an older THIRD_PARTY_NOTICES.md. The strict
license checker also retains its older expected count. Both the package notice
update and its license gate remain open; no license check was disabled.

## Installation model

The native package regression models the pinned codec archive with its embedded encoder object and whole-loads the merged result (`-force_load` on Apple, `--whole-archive` on ELF). It requires one encoder member and executes a consumer of every fixture entry point. The fixture no longer assumes a separate encoder input to the merge helper.

The KTX static merge includes `ktx_read` once: that pinned archive already embeds all 26 BasisU encoder objects. Appending the encoder archive again produced duplicate strong symbols in Apple simulator application links in CI run `39858176735`. The corrected Linux static closure has 81 members and 1,753 unique strong symbols, passes whole-archive linking with no undefined symbols, and runs the existing KTX/Basis, block and encoder checks, including 9,216 block mutations and 1,152 concurrent calls. These local checks do not establish corrected Apple linking or execution; the target CI rerun remains required.

Full Electron2D delivery consists of the managed `Electron2D` package and seven platform packages: `Electron2D.Windows`, `Electron2D.Linux`, `Electron2D.MacOS`, `Electron2D.Android`, `Electron2D.iOS`, `Electron2D.tvOS` and `Electron2D.Web`. The managed package has no automatic platform dependencies. A game developer installs Electron2D and the packages for the platforms they intend to target through NuGet.

For example, a Windows game installs:

```bash
dotnet add package Electron2D --prerelease
dotnet add package Electron2D.Windows --prerelease
```

Each platform package supplies audited engine-owned native assets and selects only that platform's SDL3-CS core/image/shader, font and other native dependencies. It contains no managed backend assembly. Backend APIs remain internal to Electron2D; games use the public runtime API. Maintainers build the native payloads; game developers restore them through NuGet without compiling C/C++ libraries.

## Target selection across every native dependency

**A game build or publish for a specific RID must receive only the native libraries needed by that OS and architecture. This applies to SDL3-CS, Electron2D's platform packages and every other native dependency, including font, audio, image and shader libraries. Foreign platform or architecture binaries must not be copied into the game output.**

A platform package may contain all supported architectures of its OS, under the ordinary NuGet `runtimes/<RID>/native` layout. The requested game RID selects the files to deploy. A project may reference several platform packages for cross-platform development, but one build still deploys only its own RID. A desktop build without an explicit RID selects the SDK host's native assets, including those from transitive dependencies. Universal macOS dependencies using the architecture-neutral `osx` RID are retained on macOS and deployed into the selected `osx-x64` or `osx-arm64` directory; they are excluded on other desktop hosts. Native runtime files preserve the selected RID directory; the .NET runtime and SDK application host retain their own normal layout. SDK static-link/native-app rules apply to Apple, Android and Web artifacts.

Private text uses ICU 79.1 and embeds its Unicode 18 data in the managed
package. The native bridge entry points stay stable, but initialization
requires the matching ICU and Unicode versions. Build and deploy the managed
package and platform assets from the same source revision, including the
static application link on iOS, tvOS and Web. See the
[ICU provenance and verification notes](../src/Vendor/ICU/UPSTREAM.md).

The local ICU 79.1 check rebuilt the unified Linux x64 module and paired it
with the existing audio, font and TLS assets. A fresh package-only consumer
published and ran the text boundary, Unicode and security tests twice.
The six native files in the Linux package matched the publish output and
the producer receipt. The full release matrix still requires qualification.

The managed package's transitive build targets exclude its browser-specific
DLL/XML assets from non-browser build and publish outputs, including desktop builds without an
explicit RID. The `browser-wasm` profile retains that implementation. A fast
NuGet/MSBuild regression checks selection and both layout targets; full package
consumers retain their independent foreign-runtime checks.

Android package consumers select the Java/JNI AAR from the same resolved SDL
dependency as the native core, before duplicate native assets are filtered.
The archive uses `Bind=false`: the managed bindings already belong to
`Electron2D.dll`. Repository package-mode consumers retain the platform package's
ordinary dependency selection; the source-only SDL exclusion applies only to
ProjectReference builds. Fast MSBuild checks cover all four Android RIDs,
selected-version paths, archive deduplication and missing-file failure.

## Version and minimum engine

The `0.2.0-alpha` release uses matching managed and platform versions. Ubuntu 22.04 producers install pinned CMake 3.31.10. Windows WebRTC production supplies the selected private OpenSSL build directory to CMake import-library discovery, avoiding host-library selection. KTX uses exact-preimage project/library x86 build adapters and the Android API-21 32-bit stdio profile; ARMv7 keeps precise arithmetic with unsupported floating-point exceptions ignored. The complete target CI remains the execution gate. Its native build requires OpenSSL development headers on Linux, Windows-safe source filenames, exact private mesh/KTX bridge exports and the KTX DFD headers for static targets. The WebP bridge requires both encode/decode entry points and the Apple static demux closure; loading preserves the first reconstructed animation canvas without relying on the platform SDL_image WebP build. Publication and fresh public restore must pass for the complete eight-package bundle.

**The version of `Electron2D.{Platform}` identifies the minimum supported version of Electron2D, including its prerelease suffix.** `Electron2D.Linux` `0.1.0-alpha` requires Electron2D `0.1.0-alpha` or later. Its NuGet dependency enforces that minimum, and its binary manifest records `minimumEngineVersion`. Users should select matching product/platform release versions unless another combination has been verified. SDL, OpenSSL, FreeType and other upstream versions are implementation pins and do not replace this version rule. See [ADR 0096](decisions/versioning.md#adr-0096).

The complete eight-package `0.1.0-alpha` bundle is published and indexed on nuget.org, starting with the [managed Electron2D package](https://www.nuget.org/packages/Electron2D/0.1.0-alpha). Fresh public restore and the downloaded payload comparison passed as recorded below. The older `Electron2D.Native.Linux` `0.1.0-preview.1` is a legacy delivery identity; it does not satisfy the new package graph. Earlier CI evidence below applies to that legacy package family and its recorded source revision.

The native qualification workflow packs managed `net10.0`, Android, iOS and tvOS framework assets into the single `Electron2D` package. Apple assets are compiled with their SDK's static `__Internal` imports; the generic desktop assembly cannot replace them. Browser compilation uses the same public `net10.0` surface and named archive modules in Mono's generated P/Invoke tables, with its selected managed implementation under `runtimes/browser-wasm/lib/net10.0/`. NuGet chooses that runtime asset independently of the generic compile asset ([asset selection](https://learn.microsoft.com/en-us/nuget/create-packages/select-assemblies-referenced-by-projects#packagereference-support)). The workflow builds it before packing and rejects a missing DLL/XML pair. Local browser checks cover trimming/AOT analysis, actual static application linking and native font/ICU/image/FAudio execution in Chromium. A fresh package-only restore selects the exact browser DLL/XML rather than a ProjectReference; CI also publishes and executes that independent consumer. Xcode builds and the complete publication workflow require their matching CI runner.

## CI and package contents

`tools/native/Native.csproj` restores the managed project reference to retain its
package dependency, then packs with `NoBuild=true`: its payload contains no
managed assembly. This avoids rebuilding Electron2D and the shader toolchain for
each of the seven platform packages. `CheckNativePackageInputs` still validates
the complete selected native closure before nuspec generation.

The Linux WebP ELF audit allows only libc, libm and the loader matching the
selected architecture: `ld-linux-x86-64.so.2` or `ld-linux-aarch64.so.1`.
A foreign loader, external WebP codec, build-machine search path, wrong CPU or
missing encoder/decoder export still fails. The fast pipeline tests both loader
profiles without requiring an ARM64 host; native production audits the real ELF.

The reusable [native workflow](../.github/workflows/native.yml) builds Linux x64 and ARM64 on their corresponding runners, using Ubuntu 22.04 build containers. It fetches the pinned SDL 3.4.20 archive, verifies SHA-256 `f3bb06f55bed9557227a700af2ea62e49497ebdf58037732a731a5fb3ef8581f`, and uses only its public headers. FAudio links against the selected RID's library from SDL3-CS.Linux; SDL is not rebuilt. Runtime compatibility also depends on the selected SDL and other native packages, not just the private build container.

Each Linux RID contributes six private files:

- `runtimes/<RID>/native/libElectron2D.so`: all engine-owned native bridge ABIs and their existing private codec closures.
- `runtimes/<RID>/native/libFAudio.so.0`: FAudio with the engine-owned output bridge.
- `runtimes/<RID>/native/libElectron2DFreeType.so` and `libHarfBuzzSharp.so`: the existing separate font/shaping payloads.
- `runtimes/<RID>/native/libcrypto.so.4` and `libssl.so.4`: the existing shared TLS provider tuple.

The common engine module is `libElectron2D.dylib` on macOS and `libElectron2D.dll` on Windows; the lib prefix preserves the separate managed `Electron2D.dll`. The Windows producer uses CMake's `Electron2D.lib` import library for native link consumers; this build artifact is not a runtime package asset. Android uses `libElectron2D.so`. Apple device/simulator and Web packages provide one merged `libElectron2D.a` plus their existing external dependency archives. SDL, FAudio, FreeType, HarfBuzz and OpenSSL remain separate. Source components retain independent diagnostic targets; shipping separate bridge files or aliases is no longer supported. `Electron2DNativeLibrary` selects the complete bridge module; the existing external dependency overrides remain supported.

The new producer is tools/native/CMakeLists.txt, invoked by tools/engine-native.targets or the Windows/cross producers. tools/native/exports.txt is the exact desktop ABI allowlist, with WebRTC omitted on targets without its existing native adapter. Package inspection checks the unified architecture, loader identity and complete ABI; old bundles fail by filename or exports. [ADR 0012](decisions/product.md#adr-0012) owns this packaging decision. Prior run receipts below describe their original component layouts and do not qualify the merged module.

The Linux x64 common-module candidate has 166 bridge exports and preserves six private files. Local checks cover cold allocation/text without SDL, exact one-time SDL binding, public ICU/regex/font/native allocation, WebRTC, WebP and mesh. Fresh source/ProjectReference/NuGet consumers passed with native compilers blocked before the latest FP32 capability export was added; the 166-export candidate was rebuilt and audited, but its consumer rerun did not retain a completion result across host migration. These checks do not qualify foreign producers, NativeAOT, physical devices or public publication. Historical CI runs below precede this consolidation.

The broad executable suite currently stops in `SplitContainerTests.VerifyInputAndFailures` with `No input is being dispatched`. The same isolated `ELECTRON2D_TEST_SPLIT=1` profile reproduces in the unmodified main checkout with its separate native libraries. This is a pre-existing GUI check failure, not a successful full-suite qualification of this candidate.

The 2026-11-04 local Windows x64 producer completed with six audited DLLs and exactly 166 common-module exports. It uses the separate pinned OpenSSL build, the `Electron2D.lib` import library for HarfBuzz, MSVC C11 atomics for the WebP/OGV allocation adapters and the Windows static KTX declaration profile. Actual FreeType WOFF2/raster/failure checks, HarfBuzz allocation checks, cold memory/text without SDL, immutable SDL binding, native allocation accounting and WebRTC profiles passed. The first strict managed ICU allocation bracket reported 0 owner/48 all-thread bytes; a fresh rerun passed 20,000 prepared cycles with 0/0. The first all-thread contribution remains unattributed, so these local results do not establish stable full-suite or target-matrix qualification.

The same Windows x64 bundle passed fresh source, ProjectReference and NuGet consumers with native compilers blocked, explicit RID and default-host publication, an isolated package cache and execution outside the output directory. Public text, dummy audio, ENet, WebP, EXR, KTX/Basis, file codecs and mesh checks passed; offline movie recording produced eight RGB frames and 6,508 PCM frames with one End. The managed/platform package split and rejection of an older engine version passed. These are local one-RID package checks, not publication or physical audio/rendering acceptance.

Staging records the source fingerprint and binary SHA-256 values. Packing rejects missing/extra RIDs, stale source receipts, changed binaries, wrong ELF architectures or SONAMEs, missing bridge exports, and build-machine RPATH/RUNPATH entries. The final package includes that manifest, required notices and transitive build targets; it includes no managed backend DLL. Native files retain their runtime directory in both project and package consumers. Notices flow to `licence/` during publication.

The single [CI workflow](../.github/workflows/ci.yml) prepares the native packages once. Its separate Build and Tests matrices then restore those same artifacts from the current run's local feed. The native workflow uploads the `.nupkg`; compilation runs at most once per RID, and package audits and fresh consumer checks execute once per CI run. The native workflow also builds the complete managed package once. The full Tests matrix and fresh desktop package consumers use those final files. The manual [publishing workflow](../.github/workflows/publish-native.yml) promotes an explicit successful main CI qualification without rebuilding or repacking; [development CI](development-ci.md) records restore isolation, manifests and activation limits. It runs only from `main` and obtains a short-lived credential through [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing). Version changes and rebuilt payloads require the artifact/license checks in [Maintaining](maintaining.md).

CI caches only each RID's staged native libraries and source receipts, keyed by RID, runner OS/architecture and the existing source fingerprint, including the native build workflow. A cache hit must pass the same current-source receipt, checksum, architecture, loader and export checks before packing; it cannot replace those checks or fresh consumer execution. Tests-only and unrelated documentation changes can reuse the native compilation result. Native source/build-recipe changes invalidate it. Standalone native dispatch defaults to `rebuild=true`; CI `clean` and the weekly clean qualification also bypass native binary caches. Publication reuses qualified artifacts and performs no native compilation.

### zlib linkage by producer

The private FreeType producer uses the [zlib 1.4 Git pin](thirdparty.md) on all native package targets. The Windows, Android and Web ENet producers use the same pin. Linux and macOS ENet resolve platform zlib. The Apple mobile build configures FreeType first so ENet and SDL_image reuse the private codec targets. The iOS, tvOS and Web packages carry the private static archive as `libElectron2DZlib.a`. macOS ships the embedded copy in `libElectron2DFreeType.dylib`.

The 1.4 CMake recipe keeps the `zlibstatic` target and names the MSVC static file `libzs.lib`. The Windows producers link by target name. The bridge keeps its existing export lists and the libpng build keeps the generated zlib header wiring. The private FreeType shared library on Unix hides its embedded zlib symbols so they cannot interpose on the system copy loaded by other components. The shared recipe regenerates the zlib configuration templates when configuring a build directory. An existing build therefore picks up the 1.4 definition of `z_off_t` when it recompiles its native dependencies.

The zlib 1.4 migration passed clean and incremental FreeType and ENet builds on Windows x64, Windows x86 and Linux x64. For `win-x64`, inspection covered the NuGet contents and exports, and an application published from that package passed PNG glyph decoding and ENet compression over IPv4 and IPv6. Windows x86 and Linux x64 passed PNG glyph decoding and ENet compression with the separately built libraries. Linux x64 verified the FreeType export boundary and ENet's system zlib dependency separately. Windows ARM64 was cross-built for these two producers and its PE machine was checked. Target execution on ARM64, Apple, Android and Web requires the corresponding runners and SDKs.

### Zstandard linkage by producer

The [ENet producer](../tools/enet-native/CMakeLists.txt) builds Zstandard 1.6.0 as a static
library with multithreading disabled for Windows, macOS, iOS, tvOS, Android and Web.
Source builds retain the previous default for legacy frame decoding.
Windows, macOS and Android link it into the common native module. The iOS, tvOS and
Web packages deliver `libElectron2DZstd.a` for the application linker. On Linux the
common module links the system Zstandard shared library, whose version comes from the
target environment.
The [KTX component](components/image-ktx.md) retains its own privately named Zstandard symbols.

## macOS native producer

The same package project accepts `NativePackagePlatform=MacOS` and produces `Electron2D.MacOS` with both `osx-x64` and `osx-arm64`. Matching macOS runners build private ICU, FAudio over the restored SDL core, ENet with statically linked pinned Zstandard, and private OpenSSL 4.1.0. Native assets retain the RID directory. Mach-O checks require the exact CPU, relocatable library identities, expected bridge exports, shared SDL identity, private crypto dependency and no build-machine RPATH. Source archive hashes and original licenses are pinned; OpenSSL loader identities are changed and the dylibs ad-hoc signed after relocation.

The source producer supplies `libElectron2DFreeType.dylib`, built from pinned FreeType 2.15.0 with static zlib 1.4, libpng 1.6.59, Brotli 1.2.1 and HarfBuzz 15.2.0. The build requires every codec/auto-hinting dependency, includes libpng's generated headers explicitly, reads the actual bundled WOFF2 font before staging, and rejects runtime imports of global codec/HarfBuzz libraries. Existing licenses cover these source versions; [the notices](../licence/THIRD_PARTY_NOTICES.md) record their exact commits. The ordinary runtime resolves this private library rather than the upstream macOS FreeType binary whose build disables Brotli and HarfBuzz.

[Tests run 37281227270](https://github.com/edwardgushchin/Electron2D/actions/runs/37281227270), at `6e464e97e5db208dc4d181f6faf01da5ee238e94`, passed both matching macOS native producers and combined package audits. The first connected [integration run 37284017058](https://github.com/edwardgushchin/Electron2D/actions/runs/37284017058) failed in both public macOS consumers with FreeType error 2 while decoding the bundled WOFF2; downstream full suites did not run. The replacement passed local decoder/raster checks; its first macOS compilation then exposed the missing generated-libpng include path, fixed before the corrected run below. The native workflow exercises fresh ProjectReference/NuGet consumers and publishes on both architectures with native tools blocked; successful production alone does not establish execution.

[CI run 37291533093](https://github.com/edwardgushchin/Electron2D/actions/runs/37291533093), at `2ab0d081`, passed all four native producers, both combined packages and fresh public consumers on Linux/macOS x64/macOS ARM64. Each macOS producer decoded the bundled WOFF2; each macOS consumer executed public font/audio/ENet calls through both ProjectReference and NuGet builds/publishes with native tools blocked. Both subsequent full macOS suites stopped at LineEdit's test-generated Ctrl+Z event, before the remainder of the suite; that helper and the analogous ItemList mouse helper now use the existing platform-aware command modifier. Full-suite acceptance still requires a corrected target rerun. Linux/macOS test oracles are installed only by Tests jobs, not build-only jobs.

Private macOS OpenSSL uses OS certificate-chain validation through .NET/Keychain for system-trust clients, with certificate downloads and automatic revocation fetch disabled. OpenSSL then validates its TLS certificate policy and expected name/IP. Custom CA and unsafe-client contracts are unchanged. Linux packages supply the same pinned OpenSSL 4.1.0 pair; configured PAL startup and system CA paths follow the unified TLS profile. [TLS](components/tls.md) records the owner-thread and cold-handshake boundary.

The ENet bridge normalizes socket buffers into its engine-owned pointer/length ABI because upstream Windows and Unix structs use different field order. Clock/RNG primitives are selected by platform, and every managed ENet import explicitly uses Cdecl. The Linux wire/codec/fragmentation and warmed allocation regression passed after this change.

## Windows native producer

The native workflow now configures three Windows producers (`win-x86`, `win-x64`, `win-arm64`) and a combined `Electron2D.Windows` package. The selected MSVC environment builds private ICU, FAudio, ENet, WOFF2-capable FreeType and OpenSSL. FAudio uses an import library generated from the restored, CPU-checked SDL DLL instead of compiling another SDL core. FreeType codecs, ENet compression dependencies and the C/C++ runtime are linked statically. The engine-owned bridges share `libElectron2D.dll`. The separate FreeType and HarfBuzz libraries use `freetype.dll` and `harfbuzz.dll`. OpenSSL uses the upstream major-4 names `libcrypto-4.dll` and `libssl-4.dll`. The PE audit checks the target machine, native DLL/export identity, engine bridge exports and dependency closure, rejecting managed assemblies and unbundled compiler/codec libraries. Source receipts and the existing cache/packing gates apply unchanged.

The first Windows candidate stopped at a missing stock ENet oracle source; that unchanged file is now retained from the same pinned commit. The next candidate rejected an unsupported OpenSSL configuration option; the static MSVC runtime is now selected through its compiler profile instead. [CI run 37307519876](https://github.com/edwardgushchin/Electron2D/actions/runs/37307519876), at `ec245884`, passed all three complete Windows producers, actual WOFF2 decode/raster checks and the combined PE package. That run also passed Linux/macOS and iOS/Web producers; Android stopped at an incorrect versioned OpenSSL output name, tvOS device staging expected the watchOS platform code, and the x64 tvOS simulator artifact upload timed out after successful auditing. Naming/platform checks are corrected with regression tests; the complete 18-RID rerun remains required.

A Windows executable now explicitly selects `Electron2D.Windows`. The resolver loads the text and ENet bridges from `libElectron2D.dll`, audio from `FAudio.dll`, fonts from `freetype.dll` and `harfbuzz.dll`, and `libcrypto-4.dll` before `libssl-4.dll`. All modules share the canonical `SDL3.dll`. Windows system-trust clients reuse the bounded .NET OS-chain callback; custom CA/unsafe options are unchanged. All three Windows RIDs passed the full self-contained headless suite, trimmed contracts and fresh ProjectReference/NuGet publish consumers at `975c9693`; x64/ARM64 also passed NativeAOT contracts, which have no supported x86 compiler. No renderer or physical audio acceptance is inferred. Explicit MSBuild source mode remains Linux/macOS-only; Windows production uses its dedicated producer CLI.

Linux now also supplies `libElectron2DFreeType.so` from the same pinned private recipe. It replaces the MonoGame FreeType dependency, registers the auto-hinter allocator through `e2d_ft_hb_memory`, and uses the same HarfBuzz 15.2.0 source pin as the source-built desktop shaper. HarfBuzzSharp.NativeAssets package dependencies are removed. All platform export audits require the allocator and version bridge; runtime preparation rejects mixed shaping/auto-hinting versions. `Electron2DFontNativeLibrary` selects a local qualified build without modifying a package cache. This change requires newly qualified packages; historical CI receipts do not certify the new payload.

## Android, Apple and Web producers

The shared native workflow also selects all eleven Android/iOS/tvOS/Web rows from the authoritative CI RID registry and packs one complete package per platform. A contract check rejects any difference between the package RID registry and the declared eighteen targets. Each producer contributes actual target-compiled files and current source receipts; missing or foreign binaries fail packing. These producer candidates are not runtime acceptance or public publication.

Each cross-platform package attempts packing after the producer matrix completes, even if another platform failed. Its own exact RID/receipt audit rejects an incomplete platform; healthy platform packages remain available. Cancelled runs do not start packaging. The overall native prerequisite and Build/Tests checks still require every producer/package to succeed.

Android uses NDK `28.2.13676358`, API21, static C++ runtime and the existing pinned SDL binary. Its private ELF closure contains ICU, FAudio, ENet, OpenSSL, FreeType and HarfBuzz. Audits verify ELF32/ELF64 CPU, SONAME, bridge exports, closed dynamic dependencies and 16 KB load-segment alignment. OpenSSL's unversioned Android outputs are copied to private loader names, including the SSL crypto dependency, preserving that alignment.

Run [37314743025](https://github.com/edwardgushchin/Electron2D/actions/runs/37314743025), revision `8a614afc`, passed all eighteen producers and all seven complete platform packages, including every Android, Apple and Web archive. Run [37319099153](https://github.com/edwardgushchin/Electron2D/actions/runs/37319099153), revision `f57b4499`, passed all six fresh Linux/macOS/Windows consumer profiles, including Windows x86 after the public font architecture guard was corrected. Full desktop suites remain open: Windows library outputs lacked private DLLs, and macOS stopped at the maximum UDP datagram fixture. Library copying and shared datagram buffer preparation are corrected for the next run.

Android executables explicitly select `Electron2D.Android`, which delivers its backend dependencies transitively. The SDK packages its selected target `.so` files into APK `lib/<ABI>/`; a transitive target excludes the redundant SDL native RID copy supplied by its AAR. The test driver checks complete native closure, ELF architecture and notices before token-checked execution. SDLActivity checks native font shaping/rasterization, TLS records/custom trust/name/OS-trust rejection, ENet and nonzero captured PCM with repeated cleanup. Local x86/x64/ARM64 runs passed using the downloaded producer package and candidate transitive targets; run 37326323360 passed actual ARM32/x64/ARM64 native execution at d459232a. The x86 audio fault was reproduced in standalone floating-point Volatile reads/writes before native initialization; Engine/audio use bit-preserving integer atomics instead. The corrected full CI rerun remains required. No private package was published.

Apple uses Xcode with explicit CPU, SDK, minimum version and device/simulator target. Its static archives include the private bridges, OpenSSL, FreeType/HarfBuzz and their codec dependencies. Every object must carry the selected Mach-O CPU and device/simulator platform; an ARM64 device archive cannot substitute for an ARM64 simulator archive. The FAudio build retains the selected mobile deployment target instead of imposing its desktop default. No physical Apple execution or signing is claimed.

Apple executables explicitly select `Electron2D.iOS` or `Electron2D.tvOS`. Its selected common bridge and external archives use SDK NativeReference metadata (Static/ForceLoad/SmartLink/IsCxx), with CoreBluetooth supplied by the package rather than application backend setup. Target-compiled engine imports use `__Internal`; desktop/Android dynamic identities are unchanged. The package removes only SDL_image's duplicate `libpng16.a`/`libz.a` references before compilation/native expansion, so image decoding and FreeType share the audited private PNG/zlib copies. Local MSBuild tests cover all six RID paths, flags, wrong/missing package rejection and preservation of unrelated references. This is not Xcode link or simulator execution evidence. The four simulator apps now include the same native font precision/raster fixture as Android plus TLS/ENet/captured-PCM/two-lifecycle checks; those target runs remain required. Device bundles are unsigned build-only checks.

Web uses the Emscripten toolchain supplied by the selected .NET WebAssembly SDK. It builds the common bridge and external wasm32 archives, including SDL3 from its pinned 3.4.20 source archive and SDL_image 3.4.6, and rejects archives containing foreign objects or missing exports. SDL_image and the engine link the same pinned libwebp 1.6.0 and sharpyuv targets. This keeps the engine allocator adapters on the source inputs they verify. A linked native FreeType executable decodes and rasterizes the bundled WOFF2 and rejects corrupt data under Node. `Electron2D.Web` supplies all selected archives as NativeFileReference and notices as `wwwroot/licence/*`; the browser driver compares the notice bytes before execution. The reflection-disabled test app exercises native fonts/ICU dictionary boundaries, all six public image decoders, PNG/JPEG saving and finite nonzero FAudio PCM/output over two balanced lifecycles. The nonthreaded host yields between owner frames. Strict warmed allocation checks use a fixed Mono interpreter test profile; no production runtime setting is changed. Browser canvas presentation, WebGPU, input/storage, raw-socket TLS/ENet and a complete production host remain separate work.

## HarfBuzz 15.2.0 delivery

The [shared source pin and release provenance](thirdparty.md#private-native-producers-and-update-audit)
cover the desktop shaper and the FreeType auto-hinter. The task baseline
already used HarfBuzz 15.0.0. The 45 C entry points imported by Electron2D
retain the same declarations across the upstream 14.5.1 to 15.2.0 tags.
Electron2D creates fonts from their faces with `hb_font_create`.
Upstream deprecated `hb_font_set_face` in 15.0.0 and made it a no-op in 15.2.0.
The allocator bridge and the mixed-version check still apply.
[15.0.0 release notes](https://github.com/harfbuzz/harfbuzz/releases/tag/15.0.0)
and [15.2.0 release notes](https://github.com/harfbuzz/harfbuzz/releases/tag/15.2.0).

Windows, Linux and macOS deliver a separate shaping library and link HarfBuzz
statically into their private FreeType library. Android delivers the shared
`libElectron2DHarfBuzz.so` built by the font producer. iOS, tvOS and Web pass
`libElectron2DHarfBuzz.a` and `libElectron2DFreeType.a` to the target linker
with the other private archives. Web uses the same `browser-wasm` native input for
the linked Node FreeType probe and the nonthreaded browser consumer.
The [native package project](../tools/native/Native.csproj) lists the exact RIDs
for each package.

Local Windows x64 Release built private FreeType from a clean build directory
and repeated the build without recompiling. The resulting DLL loaded, reported
HarfBuzz 15.2.0, and exercised WOFF2 decoding, rasterization, allocator refusal,
same-face retry, and concurrent auto-hinting. The embedded static archive
contained the shaping entry points and the four local allocator hooks. The
separate x64 shaper built and loaded with the native ledger. It reported
15.2.0 and resolved all 45 HarfBuzz entry points used by the managed bindings.
The x86 and ARM64 shapers passed clean and incremental builds and PE export
audits. The x86 DLL also returned 15.2.0 in a 32-bit process. The Linux x64
shaping library exercised Arabic and Devanagari with the local C ledger and
drained its allocations on native exit.

A local `win-x64` package passed the native audit after clean and incremental
builds. A fresh package-only restore and self-contained publish preserved all
six private DLLs byte for byte. The application loaded HarfBuzz 15.2.0 and used
the public font API to lay out Arabic and Devanagari text. The source pin and
the HarfBuzz DLL hash matched across runs.

The local `linux-x64` producer and repeat yielded the same six shared library
hashes. A fresh package-only build and publish preserved the package bytes and
produced the same Arabic and Devanagari metrics as Windows x64. The Linux
shaping allocation probe compared 32 exact vectors with the upstream build of
the same pin and checked 3,390 refused allocations, retries and exit cleanup.

A local Linux x64 static-link check built the FreeType and HarfBuzz archives,
linked and executed the bundled WOFF2 and allocation-refusal probes, and
verified the HarfBuzz C entry points and four allocator symbols in the archive.
The target-specific Apple and Web archive audits still require their SDKs.

Earlier package runs record results for their own source pins. The platform
package checks must validate current source receipts and target binaries before
packing. Release qualification also exercises the resulting application with
the selected package payload.

## Public publication

The [OpenSSL migration record](openssl-migration.md#promotion-and-rollback) describes the extra gates for changing the provider tuple and restoring a previous qualified release.

Follow [the release runbook](releasing.md) for candidate preparation, package qualification, promotion, public verification and recovery after partial publication. The publisher accepts only an explicit successful trusted main qualification, validates its artifact ID, SHA and package hashes, and performs no second build. A first hosted run of the revised workflow remains required; local validation is not a published package result.

The NuGet trusted publishing policy `Electron2D packages` uses repository owner `edwardgushchin`, repository `Electron2D`, workflow file `publish-native.yml`, and exactly eight package identities: `Electron2D`, `Electron2D.Windows`, `Electron2D.Linux`, `Electron2D.MacOS`, `Electron2D.Web`, `Electron2D.Android`, `Electron2D.iOS` and `Electron2D.tvOS`. The legacy `Electron2D.Native*` permission is removed. The policy permits new packages and package versions, not unlist/relist; the optional environment is empty. Manually run **Publish Electron2D packages** on `main`, supplying the owner's NuGet profile name. Supply the explicit full CI `qualification_run` as well as the NuGet profile. The workflow downloads its single `release-qualified` artifact containing all eight packages and validates it before requesting credentials. It publishes without a stored API key, reconciles existing identical payloads, then verifies public indexing, package entries, repository signatures and an empty-cache public-only restore. It also reconciles and uploads GitHub release assets directly from CI before publishing the verified draft. It rejects duplicate-version publication instead of silently accepting a different payload under an existing version. A publishing policy does not supply missing target binaries or establish their runtime acceptance.

[Publication run 37420350558](https://github.com/edwardgushchin/Electron2D/actions/runs/37420350558), revision `17be5f4c3671420715cf70e7bab1e965707673e9`, rebuilt all eighteen native targets and packed the complete eight-package `0.1.0-alpha` bundle. The initial upload was rejected with HTTP 403 because the policy covered only legacy names. After the owner approved the exact new identities and removal of the legacy permission, only the failed publishing job was rerun; it reused the successful artifacts and nuget.org accepted all eight uploads. Validation and indexing then completed.

Post-publication verification downloaded all eight packages from the public feed and compared all 755 original ZIP entries with those release artifacts; only NuGet's repository signature was added. The complete manifests contain eighteen RIDs and 155 private native files with matching SHA-256. An independent Android-framework restore of all eight exact versions passed with an empty package cache and nuget.org as its only source; this verifies the package graph, not execution on every platform. A fresh source build and a separate Linux x64 package-only text/audio/ENet consumer passed with native build tools blocked and `LD_LIBRARY_PATH` unset. The consumer also passed a self-contained publish and execution from outside the output directory. Its current inventory contains 68 audited ELF files and 67 byte-matching notices, including NLayer/NVorbis; the earlier 65-notice inventory below predates those managed decoders. Foreign execution remains bounded by the target CI evidence below; no physical audio, rendering or production-host acceptance is inferred.

The separate [owned SDL allocation source profile](../tools/sdl-native/README.md)
rebuilds the pinned core with original native allocation functions from the common
ledger. `Electron2DSDLNativeLibrary` selects its core for Linux/macOS project
consumer builds and publishes, including replacement of a newer packaged file
at the same destination. Use the matching `Electron2DNativeLibrary` too;
retained callbacks must resolve one actual ledger. The ordinary workflow below
still restores SDL from its platform package. No stock package, foreign target
or complete provider allocation closure is qualified by the source profile.

## Full native rebuild

Only this explicit mode needs CMake 3.20 or later, Ninja, C/C++17 compilers, Python 3, GNU binutils, and zlib/Zstandard development libraries. Restore requires NuGet access, and the initial header fetch requires HTTPS access to libsdl.org. The CMake build directory caches the fetched archive and headers.

From the repository root, on the matching Linux host:

```bash
dotnet restore Electron2D.csproj -r linux-x64 -p:Electron2DBuildNativeFromSource=true
dotnet msbuild Electron2D.csproj -t:BuildElectron2DNativeAssets -p:RuntimeIdentifier=linux-x64 -p:Configuration=Release -p:Electron2DBuildNativeFromSource=true
dotnet pack tools/native/Native.csproj -c Release -o bin/native-feed -p:NativePackageRIDs=linux-x64
```

A desktop consumer selects only its own platform package. `python3 -B tools/native/test_consumer.py bin/native-feed linux-x64` exercises the managed package and Linux platform package with native compilers blocked; use the matching RID and package on another desktop host. Package production/CI may use a local feed, but ordinary game installation uses NuGet and has no manual feed setup.

The [managed memory profile](../tools/runtime-native/memory/README.md) adds
pinned .NET 10.0.15 runtime inputs for Linux x64 package consumers. It uses
workstation GC with concurrent collection disabled. The application selects
those inputs explicitly when publishing, and its launcher loads the engine
module from the published package layout.

The explicit one-RID pack is a local Linux x64 verification artifact. CI merges independently built x64 and ARM64 artifacts and packs both; the default pack rejects an incomplete two-RID bundle. Cross-compiling private source still requires target toolchains or audited prebuilt libraries under the existing per-component properties. `dotnet build -p:Electron2DBuildNativeFromSource=true` also retains the full runtime-plus-native source build.

## Verification boundaries

The 2026-10-05 dependency refresh changes the private package source fingerprint and SDL dependency to 3.4.18, so all producers must rebuild the `0.1.0-alpha` candidate for this package-family migration. Earlier CI evidence below covers its previous source pins. Local Linux source tests, Wayland rendering and package audits do not establish foreign producer execution or public NuGet availability for this version. The source profile passed the full headless suite, native source/receipt and package checks, and the self-contained Linux inventory audit (68 ELF files, 65 notices). Wayland GPU/compatibility font, material/boolean and noise-texture pixel scenarios passed. The broad rendering runner still reaches the existing explicit Wayland Vulkan hide/show rejection, so that lifecycle is not accepted by these focused results.

Linux x64 local verification exercises fresh source, ProjectReference/NuGet consumers and self-contained publications with native tools blocked and `LD_LIBRARY_PATH` unset. [CI run 37412313488](https://github.com/edwardgushchin/Electron2D/actions/runs/37412313488), at `975c9693`, passed all eighteen producers, seven platform packages, six fresh desktop consumers and the full Build/Tests matrices. All seven desktop full suites and available trimmed/NativeAOT contracts passed, as did four Android native apps, four Apple native simulator apps and source/fresh-package Chromium apps. iOS x64 passed a separate job rerun after first-boot setup timed out; the original command/app deadlines remain unchanged. Physical Apple profiles remain unsigned build-only. These checks are not public NuGet availability, rendered output, physical audio or production-host acceptance. See [Platform verification](platform-verification.md).

## Importer mesh dependency checkpoint

The [vendor manifest](../src/Vendor/meshoptimizer/manifest.json) pins meshoptimizer
1.3 to commit `9e1f07b159d3cb777f1c67ed31fc11fd117986f4` and records the source archive
and file SHA-256 values. The producer compiles the allocator and simplifier from
the vendored files. The header, both sources and the MIT license match upstream
byte for byte. The engine's existing bridge retains the C calling convention,
allocator registration and allocation failure translation. It supplies
the same triangle indices, packed float positions and weighted attributes and
returns indices into the supplied vertices with the simplification error.

The platform package ships the mesh code in the common module with entry
points `e2d_mesh_memory`, `e2d_mesh_scale` and `e2d_mesh_simplify`. The new source
fingerprint requires fresh bundles for all 18 RIDs. The platform package projects use these profiles:

| Package | RIDs | Common module |
| --- | --- | --- |
| Windows | win-x86, win-x64, win-arm64 | libElectron2D.dll |
| Linux | linux-x64, linux-arm64 | libElectron2D.so |
| MacOS | osx-x64, osx-arm64 | libElectron2D.dylib |
| Android | android-arm, android-arm64, android-x86, android-x64 | libElectron2D.so |
| iOS | ios-arm64, iossimulator-arm64, iossimulator-x64 | libElectron2D.a |
| tvOS | tvos-arm64, tvossimulator-arm64, tvossimulator-x64 | libElectron2D.a |
| Web | browser-wasm | libElectron2D.a |

Clean and repeated Release builds of the isolated mesh bridge passed for
Windows x86, x64 and ARM64 and Linux x64. The three Windows binaries expose the
three mesh entry points. The Windows x86 and x64 upstream oracle reproduced the
previous fixture's exact LOD indices for six combinations of grid size and
deformation settings. On Linux x64 the isolated bridge passed 562 allocation
cases in Release and under AddressSanitizer, LeakSanitizer and
UndefinedBehaviorSanitizer. The 556 injected failures preserved the input,
released scratch storage and allowed successful retry.

A Windows x64 application using the Release runtime and the isolated bridge
with the production allocation ledger reproduced all six index fixtures in
both build and publish output. It checked retained input, valid shrinking
triangle levels, increasing finite thresholds and the resulting ArrayMesh
LODs.

The initial Windows x64 qualification used base
`67d935214c2226f75734103c3769d0e54ac1df18` with the mesh upgrade in
`30f5588bf6fe2947c1fa1a15dd04b8ced66e292e`. The initial Linux x64
qualification used base `6e510c4df5cd9d6a00abe4b3172ac185f44db64a` with
the same upgrade applied. The complete common modules passed clean and repeated
builds and exposed all 188 expected symbols, including the three mesh entry
points. Both local one-RID packages contained six private libraries. Their
consumers passed clean build, repeated build and publish, and generated and
compiled ImporterMesh LODs. The Windows checks also covered LOD selection and
storage.

With the mesh upgrade applied to target `e209dbff79d6498906f8453d755e6bb44e5b26af`,
the managed Release package contains `buildTransitive/MemoryProfile.targets`
and `buildTransitive/Electron2D.MemoryProfile.sh`. The earlier Linux x64
package matches the current native source fingerprint, all six recorded
binary hashes and the 100 notice files. Its consumer passed clean build,
repeated build and publish again with the current managed package.

The current Windows x64 one-RID package contains six private libraries and
100 notice files, including Brotli 1.2.1, FreeType 2.15.0 and HarfBuzz 15.2.0.
Its common module exposes all 188 expected symbols. The complete producer
passed its FreeType and HarfBuzz checks after a clean rebuild of the font
component. A repeated producer run relinked two DLLs. Both packages passed
the composition and export checks. For each, a consumer with the current
managed package passed clean build, repeated build and publish with all
six packaged DLLs. Both outputs generated and compiled two LODs from
81 vertices and 384 indices.

The current Windows x86 one-RID package also passed the six-library,
100-notice and 188-export checks. The clean producer ran the native font
checks, and an incremental common-module build kept the same DLL. The
self-contained x86 consumer ran from the clean build, repeated build and
publish outputs with the packaged DLLs and generated the same two LODs.
The Windows x64 host rejected a target-native ARM64 executable with Win32
error 216. The ARM64 producer runs target-native checks before staging and
requires a compatible Windows runner.

The complete matrix still follows [package qualification](development-ci.md#complete-qualification).
The local host is Windows x64 with x64 WSL. Linux ARM64 needs an ARM64
runner for the native execution checks. The macOS, iOS and tvOS profiles
require Xcode SDKs and matching runners or devices. The Android SDK on this
host has NDK 23.2.8568313, while the producer workflow pins 28.2.13676358.
ADB listed no Android targets. The browser profile lacks the .NET
WebAssembly workload and its Emscripten SDK on this host. These platform
runs require separate evidence for the 1.3 revision.

The private ENet bridge now also carries `e2d_file_encode` and `e2d_file_decode` for FileAccess FastLZ/Zstandard blocks. The bridge additionally carries four opaque streaming GZIP calls; native producers require these entry points in the complete common ABI. These calls do not need a network host or socket. Existing published bundles without these exports fail explicitly; Linux x64 file-codec checks use the matching source-built asset and an explicit `Electron2DNativeLibrary` selection. Repository consumer builds/publishes copy that selection after package assets. Foreign bundle execution and refreshed feed delivery remain separate gates.

## Private OGV encoder

The OGV component is part of the common Electron2D native module on every platform. It links pinned libtheora 1.2.0, libvorbis 1.3.7 and libogg 1.3.6 privately, preserves original license texts and contains e2d_ogv_create/frame/finish/destroy and the five video decoder entry points described below. Source receipts include tools/ogv-native, its guarded residue allocation adaptation and the build recipes. Desktop producers run native codec/lifecycle and residue initialization checks; cross producers build the same source closure. The publish audit rejects a global codec dependency. New OGV users require this updated native payload; older package evidence does not establish it. [Movie writing](components/movie-writing.md) records local proof and foreign execution limits.

Video playback retains its component entry points in the common allowlist, including e2d_video_create, e2d_video_frame, e2d_video_audio, e2d_video_seek_audio and e2d_video_destroy. Every producer uses the same portable decoder source list and merged static closure. Fresh bundles are required; old four-export bundles cannot execute playback. Package/publish auditors check the complete common ABI. Foreign-host execution of this decoder remains unverified.

## KTX/Basis private assets

Flat KTX/Basis decoding is included in the common Electron2D native module across all eighteen producer profiles. Source fingerprints include its codec pin, generated validation correction and Zstandard namespace. Validators require the component entry points in the common allowlist, including KTX/Basis creation, level copy/destruction, block decode and image encode/free; older assets require rebuilding. They forbid a global KTX/Basis/Zstandard dependency. The [KTX component](components/image-ktx.md) records codec, source and execution limits. Updated foreign bundles and public package publication remain separate gates.

The ETC/EAC/ASTC slice verifies the five-export KTX asset with independent native/shared/static sanitizer checks, all thirteen public block roles in fresh source/project/NuGet consumers, and a separate NativeAOT consumer. The managed self-contained Linux publish passes 72 ELF and 92 exact notice comparisons. The AOT publish separately executes and retains all 92 exact notice bytes; the managed-host audit is not its format. Six unchanged private libraries are reused from the verified base cohort; the changed KTX asset is rebuilt. Foreign-host execution and public package publication remain separate.

The text security producer adds e2d_spoof_open/close/skeleton/check to the text component ABI. It links the existing unchanged ICU spoof/script-set closure and uses the already embedded confusables.cfu data. Rebuild target-native assets from these sources before using TextServer.IsConfusable/SpoofCheck; older fifteen-export packages cannot satisfy this ABI. Current Linux x64 source-native execution, hidden-symbol/dependency audit and eighteen package contract tests pass. Those checks do not establish independently repackaged NuGet, NativeAOT or foreign-platform execution. Database export/initialization belongs to the immutable embedded-data profile described in the [text-server contract](components/text-server.md#unicode-security-and-embedded-support-data).

The private render library also exports e2d_render_aspect_support, e2d_render_aspect_transfer and e2d_render_aspect_copy (ABI1). Its source build includes aspects.c; the checked SDL command prefix includes pending texture-transfer references. Missing symbols reject depth transfer queries/allocation while ordinary depth rendering remains available. See [depth/stencil transfers](components/depth-texture-transfers.md).

## MSDF font generation

The private native module uses the pinned [msdfgen 1.13.1 core](../src/Vendor/MSDFGen/manifest.json) for font distance fields. The text producer verifies the vendored source hashes and applies the [allocator overlay](../src/Servers/Text/Native/prepare_msdf.py) in its build directory. The overlay retains private allocation for containers, edges and pixels, with cleanup of partial results if an allocation fails.

The common C ABI retains `e2d_font_msdf_generate` and `e2d_font_msdf_free`. Rebuild native payloads to deliver the revised core. The package fingerprint covers both the pristine sources and the text producer. Windows, Linux, macOS and Android deliver the core in the common shared module. iOS, tvOS and `browser-wasm` link it into the application from the common static archive. The [package matrix](../tools/native/Native.csproj) lists the RIDs for each package.

Release checks on Windows x64 and x86 (MSVC) and Linux x64 (GCC under WSL) exercised the standalone text producer. Fresh and repeated builds retained both MSDF exports. The fault-injection checks matched pristine 1.13.1 pixels, drained temporary allocations and verified retry after each injected failure. The Windows Arm64 cross-build produced a standalone text DLL with both exports. Its runtime checks require an Arm64 host. Qualification of platform packages requires the common native module and a target application.

Local Windows x64 and Linux x64 packages retained both exports in the common module. A fresh NuGet consumer on each host generated a glyph through the public font API from the build output and the self-contained publish. The publish audits verified the native closure, and all six private libraries on each host matched the corresponding package receipt.

## Private regular-expression interpreter

[PCRE2 10.49](thirdparty.md#private-native-producers-and-update-audit) uses the same shared-module and static-archive split as MSDF. The engine payload contains the interpreter and the six `e2d_regex_*` bridge functions. The private PCRE2 symbols are prefixed before linking, including in static builds. The package source fingerprint includes the imported closure and the producer. See the [RegEx component](components/text-patterns.md#verification) for verification.

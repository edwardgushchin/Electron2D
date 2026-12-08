# Linux x64 managed memory profile

The opt-in Linux x64 package profile uses .NET 10.0.16 allocation hooks and the
same native ledger as the packaged Electron2D engine. Both modes require
workstation GC with concurrent collection disabled. CoreCLR uses a
framework-dependent deployment with a source-built runtime and startup profiler.
NativeAOT links the source-built runtime archive at publish time and requires
dynamic native linkage. Stock .NET supports the native-only snapshot.

## Build the runtime inputs

Use a Linux x64 host with the .NET SDK containing Microsoft.NETCore.App
10.0.16, Python 3, Clang/LLVM, CMake, Ninja, patchelf and the .NET runtime's
native prerequisites. Use absolute paths and an owned temporary location with
several GiB available. Download the [v10.0.16 runtime source archive](https://codeload.github.com/dotnet/runtime/tar.gz/refs/tags/v10.0.16).
The build checks the archive SHA-256
`314c0ee671b40c6eaf6c04e299164a5e35a8c8bf00ef1d67afef334859c9d172`
and the preimage of every patched source file.

Build, stage and pack the complete engine and Linux platform packages using
the [native packaging procedure](../../../docs/native-packaging.md#full-native-rebuild).
Set `feed` to a local package directory and choose a distinct candidate
`version` so restore can select the exact pair.
Use the same `-p:Electron2DVersion="$version"` on the native build and both pack
commands. Run the managed pack from the same checkout.

```bash
dotnet pack Electron2D.csproj -c Release -o "$feed" -p:Electron2DVersion="$version"
```

Set `engine` to the staged Linux x64 `libElectron2D.so` from the native package.
Set `runtime_archive` to the downloaded archive, `sdk` to the selected SDK
root and `profile` to an empty output directory.

```bash
bash tools/runtime-native/memory/build.sh aot "$runtime_archive" "$sdk" "$profile"
E2D_MEMORY_NATIVE="$engine" bash tools/runtime-native/memory/build.sh clr "$runtime_archive" "$sdk" "$profile"
```

The source archive is the dotnet/runtime tag `v10.0.16` at commit
`e90aefe1c96f1632dd6892fb72fc179ef60d64a6`. It declares `PatchVersion=16`.
The producer uses the build SDK pinned by the source checkout
(`10.0.115`); the SDK chosen above supplies the stock 10.0.16 framework
files and host for the instrumented deployment. The CoreCLR launcher
selects the instrumented framework in the `10.0.16` directory.

The CoreCLR producer keeps the upstream build-task restore for
`Crossgen2Tasks` and `installer.tasks`. Their NuGet tooling references use
`PackageDownloadAndReference`, which skips restoring the dependency closure.
A clean `clr.corelib` restore succeeds with neither task resolving PKCS.

## Publish and run

Use an isolated NuGet package cache. Select an SDK with .NET 10.0.16 runtime
and ILCompiler packs, such as [SDK 10.0.405](https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-linux-x64.tar.gz). Set
`ConcurrentGarbageCollection=false` and use workstation GC. Place the outputs
in separate directories. On WSL, run NativeAOT publish through the
[shared build slot](../../native/README.md#wsl-build-slot).

```bash
project=tests/NativeMemory.SharedHost/NativeMemory.SharedHost.csproj
for mode in clr aot; do
  if [[ "$mode" == aot ]]; then
    publish_aot=true
    self_contained=true
  else
    publish_aot=false
    self_contained=false
  fi
  python3 -B tools/native/wsl_build.py -- "$sdk/dotnet" publish "$project" -c Release -r linux-x64 --disable-build-servers \
    --source "$feed" --source https://api.nuget.org/v3/index.json \
    -p:MemoryCheckPackageVersion="$version" -p:MemoryCheckNativePackageVersion="$version" \
    -p:Electron2DMemoryProfile="$profile" -p:RuntimeFrameworkVersion=10.0.16 \
    -p:PublishAot="$publish_aot" --self-contained "$self_contained" \
    --artifacts-path "$profile/obj-$mode" -o "$profile/app-$mode"
done

bash "$profile/app-clr/Electron2D.MemoryProfile.sh" clr "$profile" "$profile/app-clr/NativeMemory.SharedHost.dll"
bash "$profile/app-aot/Electron2D.MemoryProfile.sh" aot "$profile" "$profile/app-aot/NativeMemory.SharedHost"
LD_LIBRARY_PATH="$profile/app-clr/runtimes/linux-x64/native" \
  "$sdk/dotnet" "$profile/app-clr/NativeMemory.SharedHost.dll" --native-only
```

The launcher puts the application package's native directory first during
process startup so the runtime hooks and engine imports use the same
`libElectron2D.so`. For the stock control, use an uninstrumented .NET 10
host and the same native library search directory. For a stock NativeAOT
control, publish to a separate directory with `Electron2DMemoryProfile` omitted
and run the executable with `--native-only` and its native library search path.

To use the SDK's default output paths, omit `--artifacts-path` and `-o`
and use the paths printed by `dotnet publish` when invoking the launcher.
Use a separate checkout or finish running one mode before publishing the
other to the same directory.

The shared host checks live managed and native ownership, collection and free,
the peak between two reads, disjoint and overlapping ownership, the existing
native-only snapshot and 20,000 allocation-free prepared reads. Record the
engine revision or source hashes, SDK and OS versions, the package, deployed
module and runtime hashes, process maps and the output of both hosts.

For the public OS memory queries, pack Electron2D with `-c Debug` and a
distinct package version. Publish the same shared host with that managed
package and the same Linux platform package. Pass `--os-memory accounting`
through the launcher on CoreCLR and NativeAOT. The scenario checks a retained
managed allocation, a live codec allocation, and the current count and peak
after clearing the codec. For the Release control, publish with the Release
managed package and run with `--os-memory release`. For the stock-runtime
control, publish with the Debug package, omit `Electron2DMemoryProfile`, and
run with `--os-memory unsupported`.

Use the same package and publication combinations with
`--performance-memory accounting`, `--performance-memory release` and
`--performance-memory unsupported` to check the public Performance selectors.
Start a fresh process for each mode. The accounting scenario compares
Performance and OS at stable ownership, observes a live codec before and after
clear, and checks that managed allocation and collection between reads still
raise the retained peak. For `--performance-memory missing-bundle`, use a
copy of the stock Debug publication without `libElectron2D.so` on disk or on
the library search path. Both selectors must report `DllNotFoundException`.

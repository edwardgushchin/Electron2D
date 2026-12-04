# Pinned FAudio dependency

The [FAudio 26.12 tag](https://github.com/FNA-XNA/FAudio/releases/tag/26.12) points to commit `fc207d37223bc93d8e00e0db6f679b289d08e8e3`. [manifest.json](manifest.json) records SHA-256 for the GitHub tag archive, the original C# binding and the five updated source files after applying Electron2D's patches. Imported-file hashes use LF Git contents.

The native source closure retains the recorded Darwin-only deployment-default patch. The complete C# binding has integration-boundary changes recorded in manifest.json: internal top-level type, preserved-source warning policy and an engine-owned native-library constant selecting static executable symbols on iOS/tvOS. Upstream licenses remain under licence/ and in this source tree. Native builds use SDL3 and disable the unneeded XNA song layer, tests and utility applications. Runtime formats and mixing stay in the owned audio layer; dependency declarations are not public engine API.

FAudio 26.12 preserves ABI 0, the C declarations and the managed interop signatures. The SDL3 mixer retains the unity-SRC and tiny-ratio corrections from 26.10. On SSE3 builds and AArch64 builds with Clang or GCC 14+, the mixer flushes subnormal values during mixing and restores the calling thread's floating-point state afterwards. The optional SSE3 build flag defaults to off. FACT now avoids decrementing instance counts when a cue was stopped before it started.

The [engine output bridge](../../../tools/audio-native/output.c) builds separately from the upstream source. The [native delivery contract](../../../docs/native-packaging.md) lists the platform payloads.

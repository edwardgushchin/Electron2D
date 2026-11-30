# OpenEXR image I/O

Last updated: 2026-11-30

`Image.LoadEXRFromBuffer` and `.exr` file loading preserve flat HDR image channels and precision. `SaveEXRToBuffer(bool grayscale = false, bool colorImage = false, float maxLinearValue = -1f)` and `SaveEXR` encode the stable base level with lossless PIZ compression, independently of the renderer.

## Pixels and options

Saving accepts exactly the R/RG/RGB/RGBA byte, half and float families: twelve source formats. Byte samples normalize into HALF channels; HALF and FLOAT sources retain their precision. Other formats reject. Saving never changes source pixels, full mip chain or events. Multichannel grayscale requests reject; scalar grayscale writes `Y`, while ordinary scalar data writes `R`.

`colorImage` clamps negative stored components to zero. A nonnegative `maxLinearValue` caps all stored components, including alpha; negative values disable that cap. These options also apply to half samples before rounding. NaN bounds reject. Infinite bounds retain the corresponding clamp semantics. Unclamped raw float data preserves negative values, negative zero, nonfinite values and extrema. These are data options, without an implicit transfer-function conversion.

Loading supports scanline and tiled flat images, reads the base level and omits mipmaps. Names are case-sensitive. `R`, `RG`, `RGB` and `RGBA` project to matching Image formats; `Y` expands into RGB and optional alpha. UINT samples convert numerically to FLOAT. Presence of a HALF source channel selects half output, including mixed-precision files; otherwise output is float. A missing red/luminance channel or incomplete RGB without alpha rejects. An alpha-bearing sparse image fills absent G/B with zero. The mature codec supplies channel sampling reconstruction. Deep and multipart containers do not represent one flat Image and reject, as do unavailable compression profiles.

Metadata, materialized channel data, canonical float conversion and emitted bytes have pre-allocation limits. Encoded input, decoded storage and output are individually bounded to 64 MiB. Dimensions also follow Image's storage ceilings; texture dimensions remain owned by the renderer. Decode failure preserves state; successful commit emits one `Changed` event, whose observers run after publication. File saving encodes first and uses the existing atomic replacement writer; the parent directory must exist.

## Runtime and source ownership

The private codec compiles TinyEXR.NET 1.3.0 into `Electron2D.dll`. [ADR 0012](../decisions/product.md#adr-0012) and the [source manifest](../../src/Vendor/EXR/manifest.json) pin the revision and archive. The .NET 10 build uses the modern BCL path. It adds no native library, NuGet dependency or second runtime assembly.

The version 1.2.0 adapter already called `ExrReader` and `ExrFile.SaveToStream`, but their block operations delegated to PortV1. Version 1.3.0 removes PortV1, the legacy facade adapter and the legacy data types. The same engine call sites now reach the shared V3 codecs. The reader keeps stored channel types and the engine explicitly projects them to its Image formats. The engine applies the 64 MiB file and materialization limits to both reader and writer and keeps the independent Image storage and output checks. Each operation owns its workspace. The shared options do not lease a reusable `ExrContext`.

The import retains the private namespace, internal type visibility, nullable-warning directive and targeted CS1573 suppression in `Image.cs`. The private namespace preserves BCL name resolution. The import strips trailing whitespace and pins C# checkout bytes to LF so the source hash check also works on Windows. The [MIT license](../../licence/TinyEXR.NET-LICENSE.txt) and the [TinyEXR, OpenEXR and OpenJPH notices](../../licence/TinyEXR-BSD-LICENSE.txt) ship with the managed package.

V3 keeps the [upstream B44/B44A edge-tile correction](https://github.com/ksgfk/TinyEXR.NET/pull/6). The reader copies a same-size raw block into the caller's buffer before codec staging. A local compatibility change also permits compressed B44/B44A chunks larger than the canonical sample data, such as a 14-byte B44 block for a 1×1 HALF tile. The chunk must fit the channel geometry and configured byte limit before allocation, and the decoder must consume its full payload. The writer still selects the raw row layout when compression is no smaller, including all-FLOAT blocks.

Image checks the signature and version flags, then parses metadata with a one-part limit. A multipart header that parses successfully, or a multipart file that reaches the part-count limit after a valid first header, yields `NotSupportedException`. Truncation in the first header, including a file containing only the eight-byte prefix, yields `InvalidDataException`.

ImageTexture and resource archives retain copied half/float Image data. The programmable GPU path samples float storage. The current Compatibility driver rejects float textures when it cannot retain their precision; callers may explicitly convert a copied image to RGBA8 to render its visible range. EXR encoding and decoding remain available for CPU authoring on either renderer. Rendered RGBA8 captures can save to half EXR and restore their visible bytes.

## Verification limits

ImageEXRTests exercises all twelve save roles, raw and monochrome data, clamp options, nonfinite values, source/mip/event preservation, limits, malformed/unsupported/disposed inputs, concurrency, files and resources. It checks B44/B44A HALF and all-FLOAT raw tiles, 14-byte and 3-byte compressed blocks, malformed payloads, and multipart rejection through the public API.

For 1.3.0 the managed suite and 192 independent OpenEXR 3.4.11 read vectors passed on Windows x64 and Linux x64 under WSL using the candidate NuGet assembly. The vectors cover precision, channel count, scanline and tiled storage, compression and negative data-window origin. OpenEXR decoded all twelve Windows save vectors exactly. The native GPU/Compatibility capture and precision-rejection tests remain available for platform qualification. Mobile and browser execution, native rendering and NativeAOT are outside the local 1.3.0 verification.

using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Electron2D;

#if !(IOS || TVOS || ANDROID || ELECTRON2D_BROWSER_NATIVE)
internal sealed partial class NativeSystemFonts
{
    internal sealed unsafe partial class CoreTextCatalog : IDisposable
    {
        private const string CoreText = "/System/Library/Frameworks/CoreText.framework/CoreText";
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const uint UTF8 = 0x08000100;
        private nint _framework;
        private readonly nint _familyKey, _urlKey, _weightKey, _widthKey;
        private readonly Action<nint, bool>? _referenceChanged;

        private CoreTextCatalog(nint framework, Action<nint, bool>? referenceChanged)
        {
            _framework = framework;
            _referenceChanged = referenceChanged;
            _familyKey = Constant("kCTFontFamilyNameAttribute");
            _urlKey = Constant("kCTFontURLAttribute");
            _weightKey = Constant("kCTFontWeightTrait");
            _widthKey = Constant("kCTFontWidthTrait");
        }

        private nint Constant(string symbol) => Marshal.ReadIntPtr(NativeLibrary.GetExport(_framework, symbol));

        internal static CoreTextCatalog? Create(Action<nint, bool>? referenceChanged = null)
        {
            if (!NativeLibrary.TryLoad(CoreText, out var framework)) return null;
            try
            {
                return new CoreTextCatalog(framework, referenceChanged);
            }
            catch (EntryPointNotFoundException)
            {
                NativeLibrary.Free(framework);
                return null;
            }
        }

        public void Dispose()
        {
            var framework = Interlocked.Exchange(ref _framework, 0);
            if (framework != 0) NativeLibrary.Free(framework);
        }

        internal string[] Names()
        {
            using var families = Own(CTFontManagerCopyAvailableFontFamilyNames());
            if (families.Value == 0) return [];

            var names = new HashSet<string>(StringComparer.Ordinal);
            var count = CFArrayGetCount(families.Value);
            for (nint index = 0; index < count; index++)
            {
                var name = ReadString(CFArrayGetValueAtIndex(families.Value, index));
                if (name.Length > 0) names.Add(name);
            }

            return names.Order(StringComparer.Ordinal).ToArray();
        }

        internal SystemFontMatch[] Match(string family, string text, string locale, int weight, int stretch, bool italic)
        {
            using var defaultFont = Own(family.Length == 0 || text.Length > 0 ? CTFontCreateUIFontForLanguage(2, 12, 0) : 0);
            var preferredFamily = family;
            if (preferredFamily.Length == 0 && defaultFont.Value != 0)
            {
                using var defaultFamily = Own(CTFontCopyFamilyName(defaultFont.Value));
                preferredFamily = ReadString(defaultFamily.Value);
            }

            var faces = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            using var primary = FindFamily(preferredFamily, weight, stretch, italic, faces, out var familyMatches);
            var seed = primary.Value != 0 ? primary.Value : defaultFont.Value;
            if (seed == 0) return [];

            var primaryMatch = familyMatches.Count > 0 ? familyMatches[0] : ReadMatch(seed, faces);
            if (text.Length == 0)
            {
                if (familyMatches.Count > 0) return familyMatches.ToArray();
                return primaryMatch is { } match ? [match] : [];
            }

            using var content = CreateString(text);
            using var language = CreateString(locale);
            using var primaryCoverage = Own(primaryMatch != null ? CTFontCopyCharacterSet(seed) : 0);
            if (content.Value == 0) return [];

            var results = new List<SystemFontMatch>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            for (var offset = 0; offset < text.Length && results.Count < 64;)
            {
                var length = StringInfo.GetNextTextElementLength(text.AsSpan(offset));
                var range = new CFRange(offset, length);
                var element = text.AsSpan(offset, length);
                offset += length;
                if (!visited.Add(element.ToString())) continue;

                if (primaryMatch is { } found && Covers(primaryCoverage.Value, element))
                {
                    if (!results.Contains(found)) results.Add(found);
                    continue;
                }

                using var fallback = Own(CTFontCreateForStringWithLanguage(seed, content.Value, range, language.Value));
                if (fallback.Value == 0) continue;
                using var coverage = Own(CTFontCopyCharacterSet(fallback.Value));
                if (Covers(coverage.Value, element)) AddMatch(fallback.Value, faces, results);
            }

            return results.ToArray();
        }

        private OwnedReference FindFamily(string family, int weight, int stretch, bool italic, Dictionary<string, Dictionary<string, int>> faces, out List<SystemFontMatch> matches)
        {
            matches = [];
            using var name = CreateString(family);
            if (name.Value == 0) return default;

            // Both entries stay live while the dictionary and mandatory attribute set borrow them.
            var key = _familyKey;
            var value = name.Value;
            using var attributes = Own(CFDictionaryCreate(0, &key, &value, 1, 0, 0));
            using var required = Own(CFSetCreate(0, &key, 1, 0));
            if (attributes.Value == 0 || required.Value == 0) return default;
            using var query = Own(CTFontDescriptorCreateWithAttributes(attributes.Value));
            if (query.Value == 0) return default;
            using var descriptors = Own(CTFontDescriptorCreateMatchingFontDescriptors(query.Value, required.Value));
            if (descriptors.Value == 0) return default;

            var bestScore = double.PositiveInfinity;
            nint bestDescriptor = 0;
            var targetWeight = Math.Clamp(weight, 100, 999) - 400;
            var targetWidth = Math.Clamp(stretch, 50, 200) - 100;
            // CoreText represents regular weight/width as zero and heavier/wider faces as positive traits.
            var weightTrait = targetWeight / (targetWeight < 0 ? 500d : 750d);
            var widthTrait = targetWidth / (targetWidth < 0 ? 100d : 200d);
            var count = CFArrayGetCount(descriptors.Value);
            for (nint index = 0; index < count; index++)
            {
                var descriptor = CFArrayGetValueAtIndex(descriptors.Value, index);
                using var font = Own(CTFontCreateWithFontDescriptor(descriptor, 12, 0));
                if (font.Value == 0) continue;

                using var actualFamily = Own(CTFontCopyFamilyName(font.Value));
                if (!ReadString(actualFamily.Value).Equals(family, StringComparison.OrdinalIgnoreCase)) continue;

                using var traits = Own(CTFontCopyTraits(font.Value));
                var score = Math.Abs(Trait(traits.Value, _weightKey) - weightTrait)
                    + Math.Abs(Trait(traits.Value, _widthKey) - widthTrait)
                    + (((CTFontGetSymbolicTraits(font.Value) & 1) != 0) == italic ? 0 : 2);
                if (!double.IsFinite(score) || score > bestScore || ReadMatch(font.Value, faces) is not { } match) continue;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestDescriptor = descriptor;
                    matches.Clear();
                    matches.Add(match);
                }
                else if (match.Path == matches[0].Path && !matches.Contains(match))
                {
                    matches.Add(match);
                }
            }

            return bestDescriptor == 0 ? default : Own(CTFontCreateWithFontDescriptor(bestDescriptor, 12, 0));
        }

        private static double Trait(nint traits, nint key)
        {
            if (traits == 0) return 0;
            var number = CFDictionaryGetValue(traits, key);
            return number != 0 && CFNumberGetValue(number, 6, out var value) != 0 ? value : 0;
        }

        private static bool Covers(nint coverage, ReadOnlySpan<char> element)
        {
            if (coverage == 0) return false;

            var hasCharacter = false;
            foreach (var rune in element.EnumerateRunes())
            {
                var scalar = rune.Value;
                if (scalar is 0x200C or 0x200D or (>= 0xFE00 and <= 0xFE0F) or (>= 0xE0100 and <= 0xE01EF)) continue;
                if (CFCharacterSetIsLongCharacterMember(coverage, (uint)scalar) == 0) return false;
                hasCharacter = true;
            }

            return hasCharacter;
        }

        private void AddMatch(nint font, Dictionary<string, Dictionary<string, int>> faces, List<SystemFontMatch> results)
        {
            if (ReadMatch(font, faces) is { } match && !results.Contains(match)) results.Add(match);
        }

        private SystemFontMatch? ReadMatch(nint font, Dictionary<string, Dictionary<string, int>> faces)
        {
            using var name = Own(CTFontCopyPostScriptName(font));
            var postScriptName = ReadString(name.Value);
            if (postScriptName.Length == 0 || postScriptName is "LastResort" or ".LastResort") return null;

            using var url = Own(CTFontCopyAttribute(font, _urlKey));
            if (url.Value == 0) return null;
            Span<byte> pathBytes = stackalloc byte[4096];
            fixed (byte* buffer = pathBytes)
            {
                if (CFURLGetFileSystemRepresentation(url.Value, 1, buffer, pathBytes.Length) == 0) return null;
            }

            var path = Encoding.UTF8.GetString(pathBytes[..pathBytes.IndexOf((byte)0)]);
            if (path.Length == 0 || !System.IO.Path.IsPathFullyQualified(path)) return null;

            if (!faces.TryGetValue(path, out var indices))
            {
                indices = ReadFaceIndices(path);
                faces.Add(path, indices);
            }

            if (!indices.TryGetValue(postScriptName, out var index) || index < 0) return null;
            using var family = Own(CTFontCopyFamilyName(font));
            return new SystemFontMatch(path, index, ReadString(family.Value), ExactFace: true);
        }

        private static Dictionary<string, int> ReadFaceIndices(string path)
        {
            var indices = new Dictionary<string, int>(StringComparer.Ordinal);
            try
            {
                var source = FontData.ReadSource(path);
                FontThread.Invoke(() =>
                {
                    var count = 1;
                    for (var index = 0; index < count; index++)
                    {
                        try
                        {
                            using var face = new NativeFontPrecision(source.Bytes, index, source.Metrics);
                            count = Math.Min(face.FaceCount, 65536);
                            if (face.PostScriptName is { Length: > 0 } name && !indices.TryAdd(name, index))
                            {
                                // Duplicate names make the descriptor ambiguous.
                                indices[name] = -1;
                            }
                        }
                        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or NotSupportedException)
                        {
                        }
                    }
                });
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
            }

            return indices;
        }

        private OwnedReference CreateString(string value)
        {
            if (value.Length == 0) return default;
            fixed (char* characters = value)
            {
                return Own(CFStringCreateWithCharacters(0, characters, value.Length));
            }
        }

        private static string ReadString(nint value)
        {
            if (value == 0) return "";
            var length = CFStringGetLength(value);
            if (length <= 0 || length > 65536) return "";
            var buffer = new byte[checked((int)length * 3 + 1)];
            fixed (byte* bytes = buffer)
            {
                if (CFStringGetCString(value, bytes, buffer.Length, UTF8) == 0) return "";
            }

            return Encoding.UTF8.GetString(buffer, 0, Array.IndexOf(buffer, (byte)0));
        }

        private OwnedReference Own(nint reference) => new(reference, _referenceChanged);

        private readonly ref struct OwnedReference
        {
            private readonly Action<nint, bool>? _changed;
            internal nint Value { get; }

            internal OwnedReference(nint reference, Action<nint, bool>? changed)
            {
                Value = reference;
                _changed = changed;
                if (reference != 0) _changed?.Invoke(reference, true);
            }

            public void Dispose()
            {
                if (Value == 0) return;
                CFRelease(Value);
                _changed?.Invoke(Value, false);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private readonly record struct CFRange(nint Location, nint Length);

        [LibraryImport(CoreText)] private static partial nint CTFontManagerCopyAvailableFontFamilyNames();
        [LibraryImport(CoreText)] private static partial nint CTFontDescriptorCreateWithAttributes(nint attributes);
        [LibraryImport(CoreText)] private static partial nint CTFontDescriptorCreateMatchingFontDescriptors(nint descriptor, nint mandatoryAttributes);
        [LibraryImport(CoreText)] private static partial nint CTFontCreateWithFontDescriptor(nint descriptor, double size, nint matrix);
        [LibraryImport(CoreText)] private static partial nint CTFontCreateUIFontForLanguage(uint type, double size, nint language);
        [LibraryImport(CoreText)] private static partial nint CTFontCreateForStringWithLanguage(nint font, nint text, CFRange range, nint language);
        [LibraryImport(CoreText)] private static partial nint CTFontCopyAttribute(nint font, nint key);
        [LibraryImport(CoreText)] private static partial nint CTFontCopyCharacterSet(nint font);
        [LibraryImport(CoreText)] private static partial nint CTFontCopyFamilyName(nint font);
        [LibraryImport(CoreText)] private static partial nint CTFontCopyPostScriptName(nint font);
        [LibraryImport(CoreText)] private static partial nint CTFontCopyTraits(nint font);
        [LibraryImport(CoreText)] private static partial uint CTFontGetSymbolicTraits(nint font);

        [LibraryImport(CoreFoundation)] private static partial nint CFDictionaryCreate(nint allocator, nint* keys, nint* values, nint count, nint keyCallbacks, nint valueCallbacks);
        [LibraryImport(CoreFoundation)] private static partial nint CFDictionaryGetValue(nint dictionary, nint key);
        [LibraryImport(CoreFoundation)] private static partial nint CFSetCreate(nint allocator, nint* values, nint count, nint callbacks);
        [LibraryImport(CoreFoundation)] private static partial nint CFArrayGetCount(nint array);
        [LibraryImport(CoreFoundation)] private static partial nint CFArrayGetValueAtIndex(nint array, nint index);
        [LibraryImport(CoreFoundation)] private static partial byte CFNumberGetValue(nint number, nint type, out double value);
        [LibraryImport(CoreFoundation)] private static partial byte CFCharacterSetIsLongCharacterMember(nint set, uint scalar);
        [LibraryImport(CoreFoundation)] private static partial byte CFURLGetFileSystemRepresentation(nint url, byte resolveAgainstBase, byte* buffer, nint size);
        [LibraryImport(CoreFoundation)] private static partial nint CFStringCreateWithCharacters(nint allocator, char* characters, nint length);
        [LibraryImport(CoreFoundation)] private static partial nint CFStringGetLength(nint value);
        [LibraryImport(CoreFoundation)] private static partial byte CFStringGetCString(nint value, byte* buffer, nint size, uint encoding);
        [LibraryImport(CoreFoundation)] private static partial void CFRelease(nint value);
    }
}
#endif

using Electron2D;
using System.Runtime.InteropServices;
using System.Text;
using IOPath = System.IO.Path;

internal static partial class MacSystemFontTests
{
    private const string Family = "Helvetica";
    private const string TiedFamily = "Electron2D Tied Face Test";
    private const string MissingFamily = "Electron2D Missing CoreText Fixture 220C28A9";
    private const string CoreText = "/System/Library/Frameworks/CoreText.framework/CoreText";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const uint ProcessScope = 1;
    private const int Size = 64;
    private const char FallbackCharacter = '漢';

    internal static void Run()
    {
        Check(OperatingSystem.IsMacOS(), "This profile requires macOS.");
        Console.WriteLine($"CoreText profile: {System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}");

        var names = OS.GetSystemFonts();
        Check(names.Contains(Family, StringComparer.Ordinal), "The CoreText catalog lists the Helvetica fixture.");
        var regularPath = OS.GetSystemFontPath(Family);
        var boldPath = OS.GetSystemFontPath(Family, weight: 700);
        var italicPath = OS.GetSystemFontPath(Family, italic: true);
        Check(regularPath == boldPath && regularPath == italicPath && IOPath.GetExtension(regularPath) == ".ttc",
            "Helvetica regular, bold and oblique use the same local TTC.");
        Check(OS.GetSystemFontPath(MissingFamily) == "", "A missing family has no path.");

        using var file = new FontFile { Data = File.ReadAllBytes(regularPath), AllowSystemFallback = false };
        Check(file.GetFaceCount() > 1, "The fixture contains multiple faces.");
        var regularIndex = CheckFace(file, "Regular", 400, false);
        var boldIndex = CheckFace(file, "Bold", 700, false);
        var italicIndex = CheckFace(file, "Oblique", 400, true);
        Check(regularIndex != boldIndex && regularIndex != italicIndex && boldIndex != italicIndex,
            "Regular, bold and oblique resolve to distinct TTC indices.");

        using var primary = file.FindVariation(faceIndex: regularIndex);
        Check(!primary.HasChar(FallbackCharacter), "The primary fixture does not cover the fallback character.");
        Check(OS.GetSystemFontPathForText(Family, "A", "ja-JP").SequenceEqual([regularPath]),
            "Text supported by the primary uses just the fixture.");
        var fallback = OS.GetSystemFontPathForText(Family, FallbackCharacter.ToString(), "ja-JP");
        Check(fallback.Length > 0 && !fallback.Contains(regularPath, StringComparer.Ordinal) && fallback.All(IsReadable),
            "Text outside the primary uses a different readable file.");
        Check(fallback.Any(FileCoversCharacter), "A returned fallback file actually contains the missing glyph.");
        Check(OS.GetSystemFontPathForText(Family, "A漢", "ja-JP").SequenceEqual([regularPath, .. fallback]),
            "Mixed text lists the fixture and the fallback in coverage order.");

        CheckTiedFaces();
        CheckNativeReferences(Family, expectMatch: true);
        CheckNativeReferences(MissingFamily, expectMatch: false);
        Console.WriteLine($"CoreText checks passed. TTC indices: regular={regularIndex}, bold={boldIndex}, oblique={italicIndex}. Fallback: {string.Join(", ", fallback)}");
    }

    private static unsafe void CheckTiedFaces()
    {
        using var fixture = typeof(MacSystemFontTests).Assembly.GetManifestResourceStream("TestFonts.TiedFacesTest.ttc")
            ?? throw new InvalidOperationException("Missing test collection.");
        var bytes = new byte[checked((int)fixture.Length)];
        fixture.ReadExactly(bytes);

        var directory = Directory.CreateTempSubdirectory("e2d-coretext-");
        try
        {
            var path = IOPath.Combine(directory.FullName, "TiedFacesTest.ttc");
            File.WriteAllBytes(path, bytes);
            var pathBytes = Encoding.UTF8.GetBytes(path);
            nint url;
            fixed (byte* buffer = pathBytes)
            {
                url = CFURLCreateFromFileSystemRepresentation(0, buffer, pathBytes.Length, 0);
            }
            Check(url != 0, "The fixture has a valid local file URL.");
            try
            {
                Check(CTFontManagerRegisterFontsForURL(url, ProcessScope, 0), "CoreText registered the TTC for the test process.");
                try
                {
                    CheckTiedCollection(bytes);
                }
                finally
                {
                    Check(CTFontManagerUnregisterFontsForURL(url, ProcessScope, 0), "CoreText removed the process registration.");
                }
            }
            finally
            {
                CFRelease(url);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void CheckTiedCollection(byte[] bytes)
    {
        var matches = OS.FontCatalog.Match(TiedFamily, "", "", 400, 100, false);
        Check(matches.Length == 2 && matches[0].Path == matches[1].Path,
            "CoreText returns both equally scored faces from the selected file.");
        var indices = matches.Select(match => match.FaceIndex).ToArray();
        Check(indices.Order().SequenceEqual([0, 1]), "The catalog keeps both distinct raw indices.");
        var path = OS.GetSystemFontPath(TiedFamily);
        Check(path == matches[0].Path && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes),
            "The public path still selects the registered TTC.");
        using var source = new FontFile { Data = bytes, AllowSystemFallback = false };
        using var selected = new SystemFont { FontNames = [TiedFamily], AllowSystemFallback = false };
        Check(selected.GetFaceCount() == 2, "SystemFont exposes two logical faces.");

        using var rawPrimary = source.FindVariation(faceIndex: indices[0]);
        using var rawSecond = source.FindVariation(faceIndex: indices[1]);
        using var logicalPrimary = selected.FindVariation();
        using var logicalSecond = selected.FindVariation(faceIndex: 1);
        var expectedPrimary = rawPrimary.GetCharSize('A', Size).X;
        var expectedSecond = rawSecond.GetCharSize('A', Size).X;
        Check(expectedPrimary > 0 && expectedSecond > 0 && Math.Abs(expectedSecond - expectedPrimary) > 1,
            "The raw TTC faces differ in glyph advance.");
        Check(selected.GetFontStyleName() == rawPrimary.GetFontStyleName()
            && logicalPrimary.GetFontStyleName() == rawPrimary.GetFontStyleName()
            && Math.Abs(selected.GetCharSize('A', Size).X - expectedPrimary) < .05f
            && Math.Abs(logicalPrimary.GetCharSize('A', Size).X - expectedPrimary) < .05f,
            "SystemFont and logical face zero preserve the first CoreText match.");
        Check(logicalSecond.GetFontStyleName() == rawSecond.GetFontStyleName()
            && Math.Abs(logicalSecond.GetCharSize('A', Size).X - expectedSecond) < .05f,
            "Logical face one preserves the other raw face and its glyph advance.");
        Console.WriteLine($"CoreText tied TTC: logical 0 -> raw {indices[0]}, logical 1 -> raw {indices[1]} (advance {expectedPrimary} / {expectedSecond}).");
    }

    private static int CheckFace(FontFile file, string style, int weight, bool italic)
    {
        using var selected = new SystemFont
        {
            FontNames = [Family],
            FontWeight = weight,
            FontItalic = italic,
            AllowSystemFallback = false,
        };

        for (var index = 0; index < file.GetFaceCount(); index++)
        {
            using var reference = file.FindVariation(faceIndex: index);
            var sourceStyle = reference.GetFontStyleName();
            var matchesStyle = sourceStyle.Equals(style, StringComparison.OrdinalIgnoreCase)
                || style == "Regular" && sourceStyle is "Normal" or "Roman";
            if (!matchesStyle) continue;

            var expectedWidth = reference.GetCharSize('W', Size).X;
            var actualWidth = selected.GetCharSize('W', Size).X;
            Check(selected.GetFaceCount() == 1 && selected.GetFontName() == reference.GetFontName()
                && selected.GetFontStyleName() == sourceStyle && expectedWidth > 0 && Math.Abs(actualWidth - expectedWidth) < .05f,
                $"SystemFont must open TTC index {index} ({sourceStyle}, expected advance {expectedWidth}, actual {actualWidth}).");
            return index;
        }

        throw new InvalidOperationException($"The fixture lacks the {style} face.");
    }

    private static bool IsReadable(string path)
    {
        using var stream = File.OpenRead(path);
        return stream.Length > 0;
    }

    private static bool FileCoversCharacter(string path)
    {
        using var source = new FontFile { Data = File.ReadAllBytes(path), AllowSystemFallback = false };
        for (var index = 0; index < source.GetFaceCount(); index++)
        {
            using var face = source.FindVariation(faceIndex: index);
            if (face.HasChar(FallbackCharacter)) return true;
        }

        return false;
    }

    private static void CheckNativeReferences(string family, bool expectMatch)
    {
        var live = new Dictionary<nint, int>();
        var acquired = 0;
        var released = 0;
        var imbalance = false;
        using var catalog = NativeSystemFonts.CoreTextCatalog.Create((reference, owned) =>
        {
            var count = live.GetValueOrDefault(reference);
            if (owned)
            {
                acquired++;
                live[reference] = count + 1;
            }
            else
            {
                released++;
                if (count == 1) live.Remove(reference);
                else if (count > 1) live[reference] = count - 1;
                else imbalance = true;
            }
        }) ?? throw new InvalidOperationException("CoreText framework unavailable.");

        var matches = catalog.Match(family, "", "", 400, 100, false);
        Check((matches.Length > 0) == expectMatch, $"Unexpected native match result for {family}.");
        Check(acquired > 0 && acquired == released && live.Count == 0 && !imbalance,
            $"Temporary CoreText references for {family} must be released before returning.");
        Console.WriteLine($"CoreText ownership ({(expectMatch ? "success" : "early return")}): acquired={acquired}, released={released}, outstanding={live.Count}.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    [LibraryImport(CoreText)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool CTFontManagerRegisterFontsForURL(nint url, uint scope, nint error);

    [LibraryImport(CoreText)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool CTFontManagerUnregisterFontsForURL(nint url, uint scope, nint error);

    [LibraryImport(CoreFoundation)]
    private static unsafe partial nint CFURLCreateFromFileSystemRepresentation(nint allocator, byte* path, nint length, byte isDirectory);

    [LibraryImport(CoreFoundation)]
    private static partial void CFRelease(nint value);
}

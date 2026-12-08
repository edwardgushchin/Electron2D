using Electron2D;
using IOPath = System.IO.Path;

internal static class MacSystemFontTests
{
    private const string Family = "Helvetica";
    private const string MissingFamily = "Electron2D Missing CoreText Fixture 220C28A9";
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

        CheckNativeReferences(Family, expectMatch: true);
        CheckNativeReferences(MissingFamily, expectMatch: false);
        Console.WriteLine($"CoreText checks passed. TTC indices: regular={regularIndex}, bold={boldIndex}, oblique={italicIndex}. Fallback: {string.Join(", ", fallback)}");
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
}

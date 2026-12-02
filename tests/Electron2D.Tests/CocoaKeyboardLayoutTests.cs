using System.Runtime.InteropServices;
using System.Text.Json;
using Electron2D;

internal static partial class CocoaKeyboardLayoutTests
{
    private sealed record Source(string ID, string Name, string Language);
    private sealed record Snapshot(Source[] Sources, string Active, int PhysicalY, int PhysicalGrave);
    private static int _checks;

    internal static void Run(string profile)
    {
        Reject<InvalidOperationException>(() => DisplayServer.KeyboardGetLayoutCount());
        Reject<InvalidOperationException>(() => DisplayServer.KeyboardSetCurrentLayout(0));

        if (profile == "refusal")
        {
            CheckSelectionStatus(-50);
            Console.WriteLine($"Cocoa selection status handling: {_checks} checks passed with an injected OSStatus.");
            return;
        }

        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException("This profile needs macOS with a logged-in WindowServer session.");

        using var display = DisplayServer.Open("Electron2D Cocoa keyboard layouts", new(320, 240));
        Reject<InvalidOperationException>(() => Task.Run(DisplayServer.KeyboardGetCurrentLayout).GetAwaiter().GetResult());

        var initial = ReadNative();
        Check(Find(initial, initial.Active) >= 0, "The current TIS source is selectable and indexed.");
        CheckSnapshot(initial);
        foreach (var index in new[] { -1, initial.Sources.Length, int.MaxValue })
        {
            Reject<ArgumentOutOfRangeException>(() => DisplayServer.KeyboardGetLayoutName(index));
            Reject<ArgumentOutOfRangeException>(() => DisplayServer.KeyboardGetLayoutLanguage(index));
            Reject<ArgumentOutOfRangeException>(() => DisplayServer.KeyboardSetCurrentLayout(index));
        }

        Check(ReadNative().Active == initial.Active, "Rejected requests leave the active source unchanged.");

        const string US = "com.apple.keylayout.US";
        const string German = "com.apple.keylayout.German";
        Check(Find(initial, US) >= 0 && Find(initial, German) >= 0,
            "Enable the U.S. and German keyboard sources before running the switching profile.");

        try
        {
            var status = RefuseDisabledInputSource();
            Check(status != 0, "TIS refuses activation of an installed disabled source.");
            CheckSelectionStatus(status);
            Check(ReadNative().Active == initial.Active, "A TIS refusal leaves the active source unchanged.");
            CheckSwitch(US, Key.Y);
            CheckSwitch(German, Key.Z);
            CheckSwitch(US, Key.Y);
        }
        finally
        {
            try
            {
                Select(initial.Active);
                Check(ReadNative().Active == initial.Active, "DisplayServer restores the original TIS source.");
            }
            finally
            {
                if (ReadNative().Active != initial.Active)
                {
                    var restoreStatus = RestoreInputSource(initial.Active);
                    Check(restoreStatus == 0 && ReadNative().Active == initial.Active,
                        $"The native fallback restores {initial.Active} (OSStatus {restoreStatus}).");
                }
            }
        }

        Console.WriteLine($"Cocoa keyboard layouts: {_checks} checks passed.");
    }

    private static void CheckSelectionStatus(int status)
    {
        DisplayServer.CheckCocoaInputSourceSelection(0);
        var error = Reject<InvalidOperationException>(() => DisplayServer.CheckCocoaInputSourceSelection(status));
        Check(error.Message.Contains($"OSStatus {status}", StringComparison.Ordinal), "The exception preserves native status.");
    }

    private static void CheckSwitch(string id, Key expected)
    {
        Select(id);
        // No managed event pump or key delivery between selection and these lookups.
        var key = DisplayServer.KeyboardGetKeycodeFromPhysical(Key.Y);
        var label = DisplayServer.KeyboardGetLabelFromPhysical(Key.Y);
        var space = DisplayServer.KeyboardGetLabelFromPhysical(Key.Space);
        var grave = DisplayServer.KeyboardGetLabelFromPhysical(Key.Section);
        var modified = Key.Y | (Key)KeyModifierMask.Control;
        var modifiedLabel = DisplayServer.KeyboardGetLabelFromPhysical(modified);
        var observed = ReadNative();
        Check(observed.Active == id, $"TIS reports {id} after selection.");
        Check(observed.PhysicalY == (int)expected, "The native virtual Y position distinguishes the two layouts.");
        Check(key == expected && label == expected, "Both public lookups follow TIS before the next key event.");
        Check(space == Key.Space, "The space position keeps its label.");
        Check(observed.PhysicalGrave != 0 && grave == (Key)observed.PhysicalGrave,
            "The public grave position follows the native keyboard type and layout.");
        Check(modifiedLabel == (expected | (Key)KeyModifierMask.Control), "Physical lookup preserves supplied modifiers.");
        CheckSnapshot(observed);
    }

    private static void CheckSnapshot(Snapshot native)
    {
        Check(DisplayServer.KeyboardGetLayoutCount() == native.Sources.Length, "Count matches enabled selectable TIS sources.");
        Check(DisplayServer.KeyboardGetCurrentLayout() == Find(native, native.Active), "Current index resolves by TIS identity.");
        for (var index = 0; index < native.Sources.Length; index++)
        {
            var source = native.Sources[index];
            Check(DisplayServer.KeyboardGetLayoutName(index) == source.Name, $"Name matches TIS for {source.ID}.");
            Check(DisplayServer.KeyboardGetLayoutLanguage(index) == source.Language, $"Language matches TIS for {source.ID}.");
        }

        Check(ReadNative().Active == native.Active, "Queries leave the active TIS source unchanged.");
    }

    private static void Select(string id)
    {
        var index = Find(ReadNative(), id);
        Check(index >= 0, $"Source {id} is still enabled and selectable.");
        DisplayServer.KeyboardSetCurrentLayout(index);
    }

    private static int Find(Snapshot snapshot, string id) => Array.FindIndex(snapshot.Sources, source => source.ID == id);

    private static Snapshot ReadNative()
    {
        var result = CopyInputSources();
        try
        {
            var json = Marshal.PtrToStringUTF8(result) ?? throw new InvalidOperationException("TIS oracle produced no snapshot.");
            return JsonSerializer.Deserialize<Snapshot>(json) ?? throw new InvalidOperationException("Invalid TIS oracle snapshot.");
        }
        finally
        {
            FreeInputSources(result);
        }
    }

    private static T Reject<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            _checks++;
            return error;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);

        _checks++;
    }

    private const string Oracle = "libCocoaKeyboardLayoutOracle.dylib";

    [LibraryImport(Oracle)] private static partial nint CopyInputSources();
    [LibraryImport(Oracle)] private static partial void FreeInputSources(nint snapshot);
    [LibraryImport(Oracle)] private static partial int RefuseDisabledInputSource();
    [LibraryImport(Oracle, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int RestoreInputSource(string id);
}

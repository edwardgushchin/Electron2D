using System.Runtime.InteropServices;
using SDL3;

namespace Electron2D;

public sealed partial class DisplayServer
{
    // The native fixture supplies a refusal at the selection boundary of its own display.
    internal Func<nint, int>? CocoaInputSourceSelectionOverride { get; set; }

    private static unsafe partial class CocoaKeyboardLayouts
    {
        private const string HIToolbox = "/System/Library/Frameworks/Carbon.framework/Frameworks/HIToolbox.framework/HIToolbox";
        private const string CarbonCore = "/System/Library/Frameworks/CoreServices.framework/Frameworks/CarbonCore.framework/CarbonCore";
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        // The exported constants are addresses of CF object references. Keep the framework loaded.
        private static class Properties
        {
            private static readonly nint Framework = NativeLibrary.Load(HIToolbox);
            internal static readonly nint Type = Read("kTISPropertyInputSourceType");
            internal static readonly nint Selectable = Read("kTISPropertyInputSourceIsSelectCapable");
            internal static readonly nint InputMode = Read("kTISTypeKeyboardInputMode");
            internal static readonly nint KeyboardLayout = Read("kTISTypeKeyboardLayout");
            internal static readonly nint ID = Read("kTISPropertyInputSourceID");
            internal static readonly nint Name = Read("kTISPropertyLocalizedName");
            internal static readonly nint Languages = Read("kTISPropertyInputSourceLanguages");
            internal static readonly nint UnicodeLayout = Read("kTISPropertyUnicodeKeyLayoutData");

            private static nint Read(string symbol) => Marshal.ReadIntPtr(NativeLibrary.GetExport(Framework, symbol));
        }

        private sealed class InputSources : SafeHandle
        {
            private readonly List<nint> _sources = [];

            internal InputSources() : base(0, true)
            {
                SetHandle(TISCreateInputSourceList(0, 0));
                if (IsInvalid)
                    throw new InvalidOperationException("Could not enumerate enabled macOS input sources.");

                try
                {
                    var count = CFArrayGetCount(handle);
                    for (nint index = 0; index < count; index++)
                    {
                        var source = CFArrayGetValueAtIndex(handle, index);
                        var type = TISGetInputSourceProperty(source, Properties.Type);
                        var selectable = TISGetInputSourceProperty(source, Properties.Selectable);
                        if (selectable != 0 && CFBooleanGetValue(selectable) != 0 &&
                            (Equal(type, Properties.KeyboardLayout) || Equal(type, Properties.InputMode)))
                        {
                            _sources.Add(source);
                        }
                    }
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public override bool IsInvalid => handle == 0;
            internal int Count => _sources.Count;

            internal nint At(int index)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(index);
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
                return _sources[index];
            }

            protected override bool ReleaseHandle()
            {
                CFRelease(handle);
                return true;
            }
        }

        internal static int Count()
        {
            using var sources = new InputSources();
            return sources.Count;
        }

        internal static int Current()
        {
            using var sources = new InputSources();
            var current = TISCopyCurrentKeyboardInputSource();
            if (current == 0)
                return -1;

            try
            {
                var id = TISGetInputSourceProperty(current, Properties.ID);
                for (var index = 0; index < sources.Count; index++)
                {
                    if (Equal(id, TISGetInputSourceProperty(sources.At(index), Properties.ID)))
                        return index;
                }

                return -1;
            }
            finally
            {
                CFRelease(current);
            }
        }

        internal static string Name(int index)
        {
            using var sources = new InputSources();
            return ReadString(TISGetInputSourceProperty(sources.At(index), Properties.Name));
        }

        internal static string Language(int index)
        {
            using var sources = new InputSources();
            var languages = TISGetInputSourceProperty(sources.At(index), Properties.Languages);
            return languages == 0 || CFArrayGetCount(languages) == 0
                ? string.Empty
                : ReadString(CFArrayGetValueAtIndex(languages, 0));
        }

        internal static void Activate(int index, Func<nint, int>? selectOverride)
        {
            using var sources = new InputSources();
            var source = sources.At(index);
            var status = selectOverride?.Invoke(source) ?? TISSelectInputSource(source);
            if (status != 0)
            {
                throw new InvalidOperationException($"macOS refused to select the input source (OSStatus {status}).");
            }
        }

        internal static SDL.Keycode? Translate(SDL.Scancode scancode, SDL.Keymod state)
        {
            var virtualKey = PrintableVirtualKey(scancode);
            if (virtualKey < 0)
                return null;

            // SDL Cocoa refreshes on key down. A query can arrive before any key event.
            var source = TISCopyCurrentKeyboardLayoutInputSource();
            if (source == 0)
                return null;

            try
            {
                var data = TISGetInputSourceProperty(source, Properties.UnicodeLayout);
                if (data == 0)
                    return null;

                var keyboardType = LMGetKbdType();
                const uint ISOKeyboard = 0x49534f20; // 'ISO '
                if (virtualKey is 10 or 50 && KBGetLayoutType(keyboardType) == ISOKeyboard)
                    virtualKey = 60 - virtualKey;

                const uint Shift = 2, CapsLock = 4, Option = 8;
                var modifiers = 0u;
                if ((state & SDL.Keymod.Shift) != 0)
                    modifiers |= Shift;
                if ((state & SDL.Keymod.Caps) != 0)
                    modifiers |= CapsLock;
                if ((state & SDL.Keymod.Alt) != 0)
                    modifiers |= Option;

                const ushort KeyDown = 0;
                const uint NoDeadKeys = 1;
                uint deadKeyState = 0;
                var characters = stackalloc char[8];
                if (UCKeyTranslate(CFDataGetBytePtr(data), (ushort)virtualKey, KeyDown, modifiers,
                    keyboardType, NoDeadKeys, &deadKeyState, 8, out var length, characters) != 0)
                {
                    return null;
                }

                return length > 0 && characters[0] != 0x10 &&
                    System.Text.Rune.DecodeFromUtf16(new ReadOnlySpan<char>(characters, (int)length),
                        out var rune, out _) == System.Buffers.OperationStatus.Done
                    ? (SDL.Keycode)rune.Value
                    : SDL.Keycode.Unknown;
            }
            finally
            {
                CFRelease(source);
            }
        }

        // Carbon virtual positions for the keys whose characters SDL gets from UCKeyTranslate.
        private static int PrintableVirtualKey(SDL.Scancode scancode) => scancode switch
        {
            SDL.Scancode.A => 0,
            SDL.Scancode.S => 1,
            SDL.Scancode.D => 2,
            SDL.Scancode.F => 3,
            SDL.Scancode.H => 4,
            SDL.Scancode.G => 5,
            SDL.Scancode.Z => 6,
            SDL.Scancode.X => 7,
            SDL.Scancode.C => 8,
            SDL.Scancode.V => 9,
            SDL.Scancode.NonUsBackSlash => 10,
            SDL.Scancode.B => 11,
            SDL.Scancode.Q => 12,
            SDL.Scancode.W => 13,
            SDL.Scancode.E => 14,
            SDL.Scancode.R => 15,
            SDL.Scancode.Y => 16,
            SDL.Scancode.T => 17,
            SDL.Scancode.Alpha1 => 18,
            SDL.Scancode.Alpha2 => 19,
            SDL.Scancode.Alpha3 => 20,
            SDL.Scancode.Alpha4 => 21,
            SDL.Scancode.Alpha6 => 22,
            SDL.Scancode.Alpha5 => 23,
            SDL.Scancode.Equals => 24,
            SDL.Scancode.Alpha9 => 25,
            SDL.Scancode.Alpha7 => 26,
            SDL.Scancode.Minus => 27,
            SDL.Scancode.Alpha8 => 28,
            SDL.Scancode.Alpha0 => 29,
            SDL.Scancode.Rightbracket => 30,
            SDL.Scancode.O => 31,
            SDL.Scancode.U => 32,
            SDL.Scancode.Leftbracket => 33,
            SDL.Scancode.I => 34,
            SDL.Scancode.P => 35,
            SDL.Scancode.L => 37,
            SDL.Scancode.J => 38,
            SDL.Scancode.Apostrophe => 39,
            SDL.Scancode.K => 40,
            SDL.Scancode.Semicolon => 41,
            SDL.Scancode.Backslash => 42,
            SDL.Scancode.Comma => 43,
            SDL.Scancode.Slash => 44,
            SDL.Scancode.N => 45,
            SDL.Scancode.M => 46,
            SDL.Scancode.Period => 47,
            SDL.Scancode.Space => 49,
            SDL.Scancode.Grave => 50,
            SDL.Scancode.International3 => 93, // JIS Yen
            SDL.Scancode.International1 => 94, // JIS Underscore
            _ => -1,
        };

        private static bool Equal(nint a, nint b) => a != 0 && b != 0 && CFEqual(a, b) != 0;

        private static string ReadString(nint value)
        {
            if (value == 0)
                return string.Empty;

            var length = checked((int)CFStringGetLength(value));
            return string.Create(length, value, static (characters, text) =>
            {
                fixed (char* buffer = characters)
                    CFStringGetCharacters(text, new CFRange(0, characters.Length), buffer);
            });
        }

        [StructLayout(LayoutKind.Sequential)]
        private readonly struct CFRange(nint location, nint length)
        {
            private readonly nint _location = location;
            private readonly nint _length = length;
        }

        [LibraryImport(HIToolbox)] private static partial nint TISCreateInputSourceList(nint filter, byte includeAllInstalled);
        [LibraryImport(HIToolbox)] private static partial nint TISCopyCurrentKeyboardInputSource();
        [LibraryImport(HIToolbox)] private static partial nint TISCopyCurrentKeyboardLayoutInputSource();
        [LibraryImport(HIToolbox)] private static partial nint TISGetInputSourceProperty(nint source, nint property);
        [LibraryImport(HIToolbox)] private static partial int TISSelectInputSource(nint source);
        [LibraryImport(HIToolbox)] private static partial byte LMGetKbdType();
        [LibraryImport(HIToolbox)] private static partial uint KBGetLayoutType(short keyboardType);
        [LibraryImport(CarbonCore)]
        private static partial int UCKeyTranslate(nint layout, ushort virtualKey, ushort action, uint modifiers, uint keyboardType,
            uint options, uint* deadKeyState, uint maxLength, out uint length, char* characters);
        [LibraryImport(CoreFoundation)] private static partial void CFRelease(nint value);
        [LibraryImport(CoreFoundation)] private static partial byte CFEqual(nint a, nint b);
        [LibraryImport(CoreFoundation)] private static partial byte CFBooleanGetValue(nint value);
        [LibraryImport(CoreFoundation)] private static partial nint CFArrayGetCount(nint array);
        [LibraryImport(CoreFoundation)] private static partial nint CFArrayGetValueAtIndex(nint array, nint index);
        [LibraryImport(CoreFoundation)] private static partial nint CFStringGetLength(nint text);
        [LibraryImport(CoreFoundation)] private static partial void CFStringGetCharacters(nint text, CFRange range, char* characters);
        [LibraryImport(CoreFoundation)] private static partial nint CFDataGetBytePtr(nint data);
    }
}

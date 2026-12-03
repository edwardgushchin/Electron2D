using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Electron2D;

public sealed partial class OS
{
    [SupportedOSPlatform("windows")]
    private static string ReadWindowsProcessorName()
    {
        try
        {
            using var root = Registry.LocalMachine.Handle;
            return ReadWindowsProcessorName(root, @"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            return string.Empty;
        }
    }

    internal static unsafe string ReadWindowsProcessorName(SafeRegistryHandle root, string subKey)
    {
        const uint stringOnly = 0x00000002; // RRF_RT_REG_SZ
        const uint noExpand = 0x10000000; // RRF_NOEXPAND
        const int maxCharacters = 256;
        const uint capacity = maxCharacters * sizeof(char);
        var buffer = stackalloc char[maxCharacters];
        var size = capacity;
        var status = RegGetValueW(root, subKey, "ProcessorNameString", stringOnly | noExpand, null, buffer, ref size);
        if (status != 0 || size < sizeof(char) || size > capacity || size % sizeof(char) != 0)
        {
            return string.Empty;
        }

        var text = new ReadOnlySpan<char>(buffer, (int)(size / sizeof(char)));
        if (text.IndexOf('\0') != text.Length - 1)
        {
            return string.Empty;
        }

        return text[..^1].Trim().ToString();
    }

    [LibraryImport("advapi32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int RegGetValueW(
        SafeRegistryHandle key, string subKey, string name, uint flags, uint* type, char* data, ref uint size);
}

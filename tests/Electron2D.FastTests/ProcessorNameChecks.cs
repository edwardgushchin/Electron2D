using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Electron2D;
using Microsoft.Win32;

internal static class ProcessorNameChecks
{
    internal static void PrintPublicName()
    {
        if (OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture != Architecture.Arm64)
        {
            throw new InvalidOperationException("This macOS check requires an arm64 .NET process.");
        }

        var name = OS.GetProcessorName();
        Require(name.Length != 0, "The public CPU name is empty.");
        Require(ReferenceEquals(name, OS.GetProcessorName()), "The public query did not reuse the cached value.");
        Console.WriteLine(name);
    }

    internal static void CheckAppleSourceErrors()
    {
        var valid = "Apple M1\0"u8;
        Require(OS.DecodeAppleProcessorName(-1, valid, (nuint)valid.Length) == "", "A failed query returned a value.");
        Require(OS.DecodeAppleProcessorName(0, valid, 0) == "", "A zero-length value was accepted.");
        Require(OS.DecodeAppleProcessorName(0, valid, (nuint)valid.Length + 1) == "", "An oversized value was accepted.");
        CheckInvalid("\0"u8, "An empty value was accepted.");
        CheckInvalid("Apple M1"u8, "An unterminated value was accepted.");
        CheckInvalid("Apple\0M1\0"u8, "An embedded NUL was accepted.");
        CheckInvalid("   \0"u8, "A blank value was accepted.");
        CheckInvalid("Apple\nM1\0"u8, "A control character was accepted.");
        CheckInvalid([0xC3, 0x28, 0], "Invalid UTF-8 was accepted.");
        Require(OS.DecodeAppleProcessorName(0, valid, (nuint)valid.Length) == "Apple M1", "A valid value failed after malformed values.");

        if (OperatingSystem.IsMacOS())
        {
            Require(OS.ReadAppleProcessorName("machdep.cpu.electron2d_missing") == "", "A missing sysctl key returned a value.");
        }

        Console.WriteLine("Apple CPU source error checks passed.");
    }

    internal static void PrintWindowsARM64Name()
    {
        Require(OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64,
            $"This check requires a native Windows ARM64 process. Actual process: {RuntimeInformation.ProcessArchitecture}.");
        PrintPublicName();
    }

    [SupportedOSPlatform("windows")]
    internal static void CheckWindowsSourceErrors()
    {
        const string valueName = "ProcessorNameString";
        var root = Registry.CurrentUser;
        var path = $@"Software\Electron2D CPU test {Guid.NewGuid():N}";
        using var handle = root.Handle;
        Require(OS.ReadWindowsProcessorName(handle, path) == "", "A missing key returned a CPU name.");
        try
        {
            using var key = root.CreateSubKey(path);
            Require(OS.ReadWindowsProcessorName(handle, path) == "", "A missing value returned a CPU name.");

            key.SetValue(valueName, 42, RegistryValueKind.DWord);
            Require(OS.ReadWindowsProcessorName(handle, path) == "", "REG_DWORD was accepted.");

            key.SetValue(valueName, "Plausible CPU name", RegistryValueKind.ExpandString);
            Require(OS.ReadWindowsProcessorName(handle, path) == "", "REG_EXPAND_SZ was accepted.");

            key.SetValue(valueName, new string('A', 256), RegistryValueKind.String);
            Require(OS.ReadWindowsProcessorName(handle, path) == "", "An oversized REG_SZ was accepted.");

            key.SetValue(valueName, "", RegistryValueKind.String);
            Require(OS.ReadWindowsProcessorName(handle, path) == "", "An empty REG_SZ returned a CPU name.");

            key.SetValue(valueName, "  Fixture CPU  ", RegistryValueKind.String);
            Require(OS.ReadWindowsProcessorName(handle, path) == "Fixture CPU", "A valid REG_SZ failed after invalid values.");
        }
        finally
        {
            root.DeleteSubKey(path, throwOnMissingSubKey: false);
        }

        Console.WriteLine("Windows CPU registry source checks passed.");
    }

    private static void CheckInvalid(ReadOnlySpan<byte> bytes, string message)
    {
        Require(OS.DecodeAppleProcessorName(0, bytes, (nuint)bytes.Length) == "", message);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

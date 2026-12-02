using System.Runtime.InteropServices;
using Electron2D;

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

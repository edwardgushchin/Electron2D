using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Electron2D;
using Microsoft.Win32.SafeHandles;

internal static partial class HostPlatformTests
{
    internal static void RunWindowsProfileID()
    {
        const string guid = "{00112233-4455-6677-8899-AABBCCDDEEFF}\0";
        const string expected = "f7c3f8ceeb4e8c7d72dbb05e23542c6b406162ca35b47d7c553e1afa8d42a7c4";
        Check(OS.DeriveWindowsProfileID(true, guid) == expected, "GUID uses textual byte order.");
        Check(OS.DeriveWindowsProfileID(false, guid) == "", "A failed call ignores even valid output.");
        Check(OS.DeriveWindowsProfileID(false, default) == "", "A failed call handles a missing GUID.");

        foreach (var invalid in new[]
        {
            "",
            " " + guid,
            guid[..^1],
            guid[..^1] + "x",
            guid.Replace('-', '_'),
            guid.Replace('{', '('),
            guid.Replace('A', 'G'),
            guid.Replace("00112233", "0x112233", StringComparison.Ordinal),
            guid.Replace('A', 'Ａ'),
            "{00000000-0000-0000-0000-000000000000}\0"
        })
        {
            Check(OS.DeriveWindowsProfileID(true, invalid) == "", "Invalid profile data yields an empty ID.");
        }

        Check(OS.DeriveWindowsProfileID(true, guid.ToLowerInvariant()) == expected, "Corrected lowercase data yields the same ID.");
        Console.WriteLine("Windows profile ID: fixed vector, API failure, invalid data and recovery passed.");
    }

    internal static void RunWindowsSandbox()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This check requires a Windows process token.");
        }

        using var process = Process.GetCurrentProcess();
        const uint tokenDuplicate = 0x0002;
        if (OpenProcessToken(process.Handle, tokenDuplicate, out var token) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        using (token)
        {
            try
            {
                OS.ReadWindowsAppContainer(token);
                throw new InvalidOperationException("The token without TOKEN_QUERY was accepted.");
            }
            catch (Win32Exception error) when (error.NativeErrorCode == 5)
            {
                Console.WriteLine("GetTokenInformation without TOKEN_QUERY reported ERROR_ACCESS_DENIED (5).");
            }
        }

        Check(token.IsClosed, "The denied query's test token must be closed.");
        for (var i = 0; i < 32; i++)
        {
            OS.IsSandboxed();
        }

        // The first Process.HandleCount snapshot can itself open a handle.
        var before = ReadHandleCount(process.Handle);
        for (var i = 0; i < 1024; i++)
        {
            OS.IsSandboxed();
        }

        var after = ReadHandleCount(process.Handle);
        Check(after <= before, $"Process handle count grew from {before} to {after}.");
        Console.WriteLine($"1024 public queries, process handles {before} -> {after}.");
    }

    private static uint ReadHandleCount(nint processHandle)
    {
        if (GetProcessHandleCount(processHandle, out var count) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return count;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetProcessHandleCount(nint process, out uint count);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int OpenProcessToken(nint process, uint desiredAccess, out SafeAccessTokenHandle token);

    internal static void Run()
    {
        var fields = OS.ParseHostRelease("#header\r\nPRETTY_NAME=Wrong\nNAME=\"Exact distro\"\r\nVERSION_ID=1\nVERSION='Release = stable'\nOTHER=ignored\nBROKEN\n=invalid\n");
        Check(fields["NAME"] == "Exact distro" && fields["VERSION"] == "Release = stable", "Metadata selects exact keys and preserves equals inside quoted values.");
        Check(!fields.ContainsKey("") && !fields.ContainsKey("BROKEN"), "Malformed lines do not become metadata.");
        Check(OS.ParseHostRelease("NAME=old\nNAME=\"new\"\n")["NAME"] == "new", "Later complete definitions replace earlier ones.");
        Check(OS.ParseHostRelease("NAME=\n")["NAME"] == "", "Empty metadata retains the native fallback trigger.");
        if (OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid()) Check(OS.ReadLinuxKernelVersion() == File.ReadAllText("/proc/sys/kernel/version").TrimEnd('\n'), "Native kernel version agrees with the independent proc view.");
        foreach (var (build, workstation, name) in new (uint, bool, string)[]
        {
            (19045, true, "10"), (22000, true, "11"), (26100, true, "11"),
            (14393, false, "Server 2016"), (17763, false, "Server 2019"),
            (20348, false, "Server 2022"), (26099, false, "Server 2022"), (26100, false, "Server 2025")
        })
            Check(OS.WindowsReleaseName(10, build, workstation) == name, "Windows client and server release boundaries.");
        Check(OS.WindowsReleaseName(6, 9600, true) == "Unknown", "Unrecognized Windows major version.");
        Check(OS.MacOSReleaseName(10, 16) == "Big Sur" && OS.MacOSReleaseName(11, 0) == "Big Sur" &&
            OS.MacOSReleaseName(15, 0) == "Sequoia" && OS.MacOSReleaseName(26, 0) == "Tahoe" &&
            OS.MacOSReleaseName(27, 0) == "Unknown", "Apple release branding includes legacy and unknown versions.");
        Check(OS.SelectWindowsDeviceModel("  Model  ", "Board") == "Model" &&
            OS.SelectWindowsDeviceModel("system PRODUCT name", "  Board ") == "Board" &&
            OS.SelectWindowsDeviceModel(null, "Base board product") == "GenericDevice",
            "Firmware placeholders fall through in product, board, generic order.");
        Console.WriteLine("Host metadata parser exact-key, quoting and malformed-line boundaries passed.");
    }
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}

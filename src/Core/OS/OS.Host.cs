using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using System.Text;
using CryptoRandom = System.Security.Cryptography.RandomNumberGenerator;

namespace Electron2D;

public sealed partial class OS
{
    private readonly Lazy<Dictionary<string, string>> _hostRelease = new(() => ParseHostRelease(ReadHostText("/etc/os-release", 65536)));
    private readonly Lazy<string> _processorName = new(ReadProcessorName);
    private readonly Lazy<string> _hostVersion = new(ReadHostVersion);
    private readonly Lazy<string> _hostVersionAlias = new(ReadHostVersionAlias);
    private readonly Lazy<string> _deviceModel = new(ReadDeviceModel);
    private readonly Lazy<WindowsVersion> _windowsVersion = new(ReadWindowsVersion);
    private readonly Lazy<(string Name, string Version)> _androidDistribution = new(ReadAndroidDistribution);

    /// <summary>Returns cryptographically secure random bytes from the host runtime provider.</summary>
    /// <param name="size">The number of bytes to generate.</param>
    /// <returns>A caller-owned array of the requested length, or an empty array when the size is zero.</returns>
    /// <remarks>Concurrent calls are supported independently of engine startup. Positive requests allocate their
    /// result and synchronously obtain random bytes.</remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is negative.</exception>
    /// <exception cref="System.Security.Cryptography.CryptographicException">The runtime provider cannot generate the bytes.</exception>
    /// <exception cref="PlatformNotSupportedException">The runtime has no supported cryptographic random provider.</exception>
    public static byte[] GetEntropy(int size)
    {
        Service.ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(size);
        return CryptoRandom.GetBytes(size);
    }

    /// <summary>Gets the platform family hosting this process.</summary>
    /// <returns>Windows, Linux, macOS, Android, iOS, tvOS, Web or the managed runtime's platform description.</returns>
    public static string GetName()
    {
        if (OperatingSystem.IsAndroid()) return "Android";
        if (OperatingSystem.IsIOS()) return "iOS";
        if (OperatingSystem.IsTvOS()) return "tvOS";
        if (OperatingSystem.IsBrowser()) return "Web";
        if (OperatingSystem.IsWindows()) return "Windows";
        if (OperatingSystem.IsMacOS()) return "macOS";
        if (OperatingSystem.IsLinux()) return "Linux";
        return RuntimeInformation.OSDescription;
    }
    /// <summary>Gets the operating-system distribution name.</summary>
    /// <returns>The Linux os-release NAME, a recognized Android ROM name, or the platform family.</returns>
    /// <remarks>Distribution metadata is prepared once, independently of engine startup.</remarks>
    public static string GetDistributionName()
    {
        if (OperatingSystem.IsAndroid()) return Service._androidDistribution.Value.Name;
        if (OperatingSystem.IsLinux() && Service._hostRelease.Value.TryGetValue("NAME", out var name) && name.Length != 0)
            return name;
        return GetName();
    }
    /// <summary>Gets the host operating-system version.</summary>
    /// <returns>Windows major, minor and build, Apple product major, minor and patch, the Android SDK/build or ROM version,
    /// or the Linux distribution VERSION or kernel build description. Web returns an empty string.</returns>
    /// <remarks>First use may read system metadata. This is independent of the engine and managed runtime versions.</remarks>
    /// <exception cref="IOException">The Linux kernel identity query fails.</exception>
    public static string GetVersion() => Service._hostVersion.Value;
    /// <summary>Gets the host operating-system version with its release branding.</summary>
    /// <returns>The Windows release and build, macOS release name and product version, or Android release and SDK/build.
    /// Other platforms return the same value as <see cref="GetVersion"/>.</returns>
    /// <remarks>Prepared once, independently of engine startup.</remarks>
    public static string GetVersionAlias() => Service._hostVersionAlias.Value;
    /// <summary>Gets the host device model.</summary>
    /// <returns>The Windows system or board product, Apple hardware identifier or Android product model,
    /// or GenericDevice when a model is unavailable.</returns>
    /// <remarks>Prepared once, independently of engine startup.</remarks>
    public static string GetModelName() => Service._deviceModel.Value;
    /// <summary>Gets an Electron2D-specific identifier from the Linux installation, Windows hardware profile, or Android app context.</summary>
    /// <returns>A derived identifier, or an empty string when the platform source is unavailable or invalid.</returns>
    /// <remarks>The result is stable across processes while the system source is unchanged.
    /// Android API 23–25 can return the same value for different apps of one user on the same device.
    /// Android API 26 and later scope the source to the signing key, user, and device.
    /// The query needs no additional Android permissions, runs without SDL or a window, and provides no device authentication.</remarks>
    /// <exception cref="PlatformNotSupportedException">The host has no installation identity adapter.</exception>
    public static string GetUniqueID() => Service.GetUniqueIDCore();

    private string GetUniqueIDCore()
    {
        ThrowIfDisposed();
#if ANDROID
        return ReadAndroidID();
#else
        if (OperatingSystem.IsWindows())
        {
            return ReadWindowsProfileID();
        }

        if (!OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
        {
            throw new PlatformNotSupportedException("Installation identity requires this platform's adapter.");
        }

        try
        {
            using var stream = System.IO.File.OpenRead("/etc/machine-id");
            using var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
            var line = new StringBuilder();
            while (reader.Peek() >= 0)
            {
                line.Clear();
                int character;
                while ((character = reader.Read()) >= 0 && character != '\n')
                {
                    line.Append((char)character);
                }

                var machineID = line.ToString().AsSpan().Trim();
                if (machineID.IsEmpty)
                {
                    continue;
                }

                if (machineID.Length != 32 || machineID.IndexOfAnyExcept("0123456789abcdef") >= 0 ||
                    machineID.IndexOfAnyExcept('0') < 0)
                {
                    return string.Empty;
                }

                Span<byte> bytes = stackalloc byte[16];
                Convert.FromHexString(machineID, bytes, out _, out _);
                return DeriveUniqueID(bytes);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }

        return string.Empty;
#endif
    }

#if ANDROID
    private static string ReadAndroidID()
    {
        string? source;
        try
        {
            var resolver = Android.App.Application.Context?.ContentResolver;
            if (resolver is null)
            {
                return string.Empty;
            }

            source = Android.Provider.Settings.Secure.GetString(resolver, Android.Provider.Settings.Secure.AndroidId);
        }
        catch (Java.Lang.RuntimeException)
        {
            return string.Empty;
        }

        if (source is null || source.Length is 0 or > 16 ||
            source.AsSpan().IndexOfAnyExcept("0123456789abcdefABCDEF") >= 0)
        {
            return string.Empty;
        }

        Span<char> hex = stackalloc char[16];
        hex.Fill('0');
        source.AsSpan().CopyTo(hex[^source.Length..]);
        Span<byte> bytes = stackalloc byte[8];
        Convert.FromHexString(hex, bytes, out _, out _);
        return DeriveUniqueID(bytes, "Electron2D.OS.GetUniqueID.Android"u8);
    }
#endif

    private static unsafe string ReadWindowsProfileID()
    {
        var succeeded = GetCurrentHwProfile(out var profile) != 0;
        return DeriveWindowsProfileID(succeeded, new ReadOnlySpan<char>(profile.Guid, 39));
    }

    internal static string DeriveWindowsProfileID(bool succeeded, ReadOnlySpan<char> profileGuid)
    {
        if (!succeeded || profileGuid.Length != 39 ||
            profileGuid[0] != '{' || profileGuid[37] != '}' || profileGuid[38] != '\0')
        {
            return string.Empty;
        }

        Span<char> hex = stackalloc char[32];
        var digit = 0;
        for (var index = 1; index < 37; index++)
        {
            var character = profileGuid[index];
            if (index is 9 or 14 or 19 or 24)
            {
                if (character != '-')
                {
                    return string.Empty;
                }
            }
            else
            {
                if (!char.IsAsciiHexDigit(character))
                {
                    return string.Empty;
                }

                hex[digit++] = character;
            }
        }

        if (hex.IndexOfAnyExcept('0') < 0)
        {
            return string.Empty;
        }

        Span<byte> bytes = stackalloc byte[16];
        Convert.FromHexString(hex, bytes, out _, out _);
        return DeriveUniqueID(bytes);
    }

    // Keep the application key fixed so existing installations retain their derived ID.
    private static string DeriveUniqueID(ReadOnlySpan<byte> bytes) =>
        DeriveUniqueID(bytes, "Electron2D.OS.GetUniqueID"u8);

    private static string DeriveUniqueID(ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> key) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(key, bytes));

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct HardwareProfile
    {
        public uint DockInfo;
        public fixed char Guid[39];
        public fixed char Name[80];
    }

    [LibraryImport("advapi32.dll", EntryPoint = "GetCurrentHwProfileW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetCurrentHwProfile(out HardwareProfile profile);

    /// <summary>Gets the number of logical CPU cores reported by the platform.</summary>
    /// <returns>The native logical-core count, or zero when the platform cannot identify it.</returns>
    /// <remarks>This describes the host rather than a recommended worker count or a guarantee of process CPU capacity.</remarks>
    public static int GetProcessorCount() => SDL3.SDL.GetNumLogicalCPUCores();
    /// <summary>Gets the CPU model name when the host exposes one.</summary>
    /// <returns>The platform model string, or an empty string when unavailable.</returns>
    /// <remarks>First use caches the result, including an empty result. Native Windows ARM64 reads
    /// the registry's <c>ProcessorNameString</c> as <c>REG_SZ</c>. Native macOS arm64 reads
    /// <c>machdep.cpu.brand_string</c>. The query can run before the engine starts and opens no window.</remarks>
    public static string GetProcessorName() => Service._processorName.Value;
    /// <summary>Gets the current operating-system locale identifier.</summary>
    /// <returns>On Linux/FreeBSD, LANG before its first encoding suffix, or en when absent; otherwise the native preferred language and optional country.</returns>
    /// <remarks>This cold environment query does not change TranslationServer.Culture or its catalog fallback.</remarks>
    public static string GetLocale()
    {
        if (OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid() || OperatingSystem.IsFreeBSD())
        {
            lock (Service._environmentGate)
            {
                var value = Environment.GetEnvironmentVariable("LANG");
                if (value is null) return "en";
                var dot = value.IndexOf('.'); return dot < 0 ? value : value[..dot];
            }
        }
        lock (Service._environmentGate)
        {
            var locales = ReadNativeLocales(out var count);
            try
            {
                if (locales == 0 || count <= 0) return "en";
                var locale = Marshal.ReadIntPtr(locales); if (locale == 0) return "en";
                var language = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(locale)) ?? "en";
                var country = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(locale, IntPtr.Size));
                return string.IsNullOrEmpty(country) ? language : language + "_" + country;
            }
            finally { SDL3.SDL.Free(locales); }
        }
    }
    /// <summary>Gets the language portion of the current operating-system locale.</summary>
    /// <returns>The first language component, preserving C and other nonstandard system identifiers.</returns>
    public static string GetLocaleLanguage()
    {
        var locale = GetLocale(); var end = locale.AsSpan().IndexOfAny('_', '-', '@'); return end < 0 ? locale : locale[..end];
    }
    /// <summary>Reports whether this engine assembly was built with debug support.</summary>
    /// <returns>True for a Debug engine build; independent of a debugger attachment or the game build.</returns>
    public static bool IsDebugBuild()
    {
#if DEBUG
        return true;
#else
        return false;
#endif
    }
    /// <summary>Reports whether the current application runs in a platform sandbox.</summary>
    /// <returns>On Windows, whether the current process token identifies an AppContainer.
    /// On Linux, whether Flatpak, the complete Snap environment or a host container-manager marker is present.
    /// On macOS, whether the current process environment contains APP_SANDBOX_CONTAINER_ID.
    /// On Android, true for a confirmed application, isolated process or SDK Sandbox process, and false for a confirmed root or shell host.</returns>
    /// <remarks>Checks are live and independent of DisplayServer initialization.
    /// The macOS result reflects a mutable environment marker. It cannot establish permissions or detect other restrictions.
    /// Android uses process APIs without an Activity or additional permissions. Application UID detection starts at API 24,
    /// isolated process detection at API 28, root and shell UID confirmation at API 29, and SDK Sandbox detection at API 33.</remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">Windows could not open or query the current process token.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform has no adapter, or the available Android APIs cannot classify the process.</exception>
    public static bool IsSandboxed()
    {
        if (OperatingSystem.IsWindows())
        {
            return IsWindowsAppContainer();
        }

        if (OperatingSystem.IsMacOS())
        {
            return HasEnvironment("APP_SANDBOX_CONTAINER_ID");
        }

#if ANDROID
        if (OperatingSystem.IsAndroid())
        {
            return IsAndroidSandboxed();
        }
#endif

        if (!OperatingSystem.IsLinux() || OperatingSystem.IsAndroid()) throw new PlatformNotSupportedException("Application sandbox detection requires this platform's adapter.");
        if (System.IO.File.Exists("/.flatpak-info") || System.IO.File.Exists("/run/host/container-manager")) return true;
        lock (Service._environmentGate) return Environment.GetEnvironmentVariable("SNAP") is not null && Environment.GetEnvironmentVariable("SNAP_NAME") is not null && Environment.GetEnvironmentVariable("SNAP_REVISION") is not null;
    }

    [LibraryImport(NativeLibraries.SDLLibrary, EntryPoint = "SDL_GetPreferredLocales")]
    [UnmanagedCallConv(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static partial nint ReadNativeLocales(out int count);

    private static string ReadHostText(string path, int limit)
    {
        try
        {
            using var stream = new FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bytes = new byte[limit]; var count = stream.ReadAtLeast(bytes, limit, throwOnEndOfStream: false);
            return Encoding.UTF8.GetString(bytes.AsSpan(0, count));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return string.Empty; }
    }
    internal static Dictionary<string, string> ParseHostRelease(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in text.Split('\n'))
        {
            var value = line.AsSpan().Trim(); if (value.IsEmpty || value[0] == '#') continue;
            var equals = value.IndexOf('='); if (equals <= 0) continue;
            var key = value[..equals].Trim(); value = value[(equals + 1)..].Trim();
            if (value.Length >= 2 && value[0] is '\'' or '"' && value[^1] == value[0]) value = value[1..^1];
            values[key.ToString()] = value.ToString();
        }
        return values;
    }
    private static string ReadHostVersion()
    {
        if (OperatingSystem.IsWindows())
        {
            var version = Service._windowsVersion.Value;
            return version.Major == 0 ? string.Empty : FormattableString.Invariant($"{version.Major}.{version.Minor}.{version.Build}");
        }
        if (OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() || OperatingSystem.IsTvOS())
        {
            var version = Environment.OSVersion.Version;
            return FormattableString.Invariant($"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}");
        }
        if (OperatingSystem.IsAndroid()) return Service._androidDistribution.Value.Version;
        if (OperatingSystem.IsBrowser()) return string.Empty;
        if (OperatingSystem.IsLinux())
        {
            if (Service._hostRelease.Value.TryGetValue("VERSION", out var version) && version.Length != 0) return version;
            return ReadLinuxKernelVersion();
        }
        return Environment.OSVersion.VersionString;
    }

    [LibraryImport("libc", EntryPoint = "uname", SetLastError = true)]
    [UnmanagedCallConv(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static unsafe partial int QueryKernelIdentity(byte* buffer);

    internal static unsafe string ReadLinuxKernelVersion()
    {
        if (!OperatingSystem.IsLinux() || OperatingSystem.IsAndroid()) throw new PlatformNotSupportedException("Linux kernel identity requires the Linux ABI.");
        // Linux utsname contains six 65-byte fields, including their terminators.
        var fields = stackalloc byte[6 * 65];
        if (QueryKernelIdentity(fields) != 0) throw new IOException("The kernel identity query failed.", new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError()));
        var version = new ReadOnlySpan<byte>(fields + 3 * 65, 65); var end = version.IndexOf((byte)0);
        if (end < 0) throw new InvalidDataException("Kernel identity is not terminated.");
        return Encoding.UTF8.GetString(version[..end]);
    }

    private static string ReadProcessorName()
    {
        if (X86Base.IsSupported)
        {
            var last = unchecked((uint)X86Base.CpuId(unchecked((int)0x80000000), 0).Eax);
            if (last >= 0x80000004)
            {
                Span<int> words = stackalloc int[12];
                for (var index = 0; index < 3; index++)
                {
                    var row = X86Base.CpuId(unchecked((int)(0x80000002u + index)), 0);
                    words[index * 4] = row.Eax; words[index * 4 + 1] = row.Ebx; words[index * 4 + 2] = row.Ecx; words[index * 4 + 3] = row.Edx;
                }
                return Encoding.ASCII.GetString(MemoryMarshal.AsBytes(words)).Trim('\0', ' ');
            }
        }
        if (OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
            foreach (var line in ReadHostText("/proc/cpuinfo", 65536).Split('\n'))
            {
                var split = line.IndexOf(':');
                if (split > 0 && (line.AsSpan(0, split).Trim().Equals("model name", StringComparison.OrdinalIgnoreCase) || line.AsSpan(0, split).Trim().Equals("Hardware", StringComparison.OrdinalIgnoreCase))) return line[(split + 1)..].Trim();
            }
        if (OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
        {
            return ReadAppleProcessorName("machdep.cpu.brand_string");
        }

        if (OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
        {
            return ReadWindowsProcessorName();
        }

        return string.Empty;
    }
}

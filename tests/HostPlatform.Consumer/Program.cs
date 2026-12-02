if (args is ["unique-id"])
{
    if (OperatingSystem.IsWindows())
    {
        var id = Electron2D.OS.GetUniqueID();
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        if (process.MainWindowHandle != 0 ||
            process.Modules.Cast<System.Diagnostics.ProcessModule>()
                .Any(module => module.ModuleName.Contains("SDL", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The hardware profile ID query opened a window or loaded SDL.");
        }

        Console.Write(id);
        return 0;
    }

    if (OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid())
    {
        var id = Electron2D.OS.GetUniqueID();
        if (File.ReadLines("/proc/self/maps").Any(line => line.Contains("libSDL", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The installation ID query loaded SDL.");
        }

        Console.Write(id);
        return 0;
    }

    try
    {
        Electron2D.OS.GetUniqueID();
    }
    catch (PlatformNotSupportedException)
    {
        Console.WriteLine("The unsupported installation ID query reported PlatformNotSupportedException.");
        return 0;
    }

    throw new InvalidOperationException("The unsupported installation ID query succeeded.");
}

if (OperatingSystem.IsMacOS() && args is ["sandbox", "plain" or "sandboxed"])
{
    MacSandboxChecks.Run(expected: args[1] == "sandboxed");
    return 0;
}

if (OperatingSystem.IsWindows())
{
    if (args is ["sandbox"])
    {
        WindowsSandboxChecks.Run();
        return 0;
    }

    if (args is ["sandbox-child"])
    {
        return WindowsSandboxChecks.Probe();
    }
}

HostPlatformChecks.Run(args);
return 0;

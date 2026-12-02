using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

internal static class MacSandboxChecks
{
    internal static void Run(bool expected)
    {
        bool actual = Electron2D.OS.IsSandboxed();
        bool markerPresent = GetEnv("APP_SANDBOX_CONTAINER_ID") != 0;
        bool canListen = CanListenOnLoopback();

        Console.WriteLine($"expected={expected} OS.IsSandboxed={actual} getenv marker present={markerPresent} TCP listen allowed={canListen}");

        if (actual != expected || markerPresent != expected || canListen == expected)
        {
            throw new InvalidOperationException("The public API, native environment and App Sandbox enforcement must agree.");
        }
    }

    private static bool CanListenOnLoopback()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            socket.Listen(1);
            return true;
        }
        catch (SocketException error) when (error.SocketErrorCode == SocketError.AccessDenied || error.NativeErrorCode == 1)
        {
            Console.WriteLine($"TCP listener denied by macOS (errno {error.NativeErrorCode}).");
            return false;
        }
    }

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "getenv")]
    private static extern nint GetEnv([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
}

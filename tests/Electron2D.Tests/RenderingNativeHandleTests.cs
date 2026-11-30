using Electron2D;
using SDL3;
using System.Runtime.InteropServices;

internal static partial class RenderingNativeHandleTests
{
    private static readonly DisplayServer.HandleType[] Types = [DisplayServer.HandleType.OpenGLContext,
        DisplayServer.HandleType.EGLDisplay, DisplayServer.HandleType.EGLConfig,
        DisplayServer.HandleType.GLXVisualID, DisplayServer.HandleType.GLXFBConfig];

    internal static void Run()
    {
        var settings = ProjectSettings.Service;
        var previous = ProjectSettings.Get(ProjectSettings.RenderingMethod);
        var fallback = ProjectSettings.Get(ProjectSettings.RenderingFallback);
        try
        {
            for (var i = 0; i < Types.Length; i++) Check((int)Types[i] == i + 3, "Native handle numeric identity.");
            using (var display = DisplayServer.Open("No renderer", new Vector2i(64, 64), hidden: true))
                foreach (var type in Types) Reject<NotSupportedException>(() => DisplayServer.WindowGetNativeHandle(type));
            ProjectSettings.Set(ProjectSettings.RenderingFallback, false);
            ProjectSettings.Set(ProjectSettings.RenderingMethod, Environment.GetEnvironmentVariable("ELECTRON2D_HANDLE_METHOD") ?? "compatibility");
            for (var run = 0; run < 2; run++)
            {
                using var window = new Window { Title = "Electron2D native handles", Size = new Vector2i(96, 64) };
                Window? child = null;
                if (OperatingSystem.IsWindows())
                {
                    child = new Window { Title = "Independent native window", Size = new(96, 64), ForceNative = true };
                    child.AddChild(new ColorRect { Size = new(96, 64), Color = Colors.Blue });
                    window.AddChild(child);
                }
                var probe = new Probe(child);
                window.AddChild(probe);
                Check(Engine.Run(window) == 0 && probe.Frames == 2, "Two rendered frames and clean shutdown.");
                foreach (var type in Types)
                {
                    Reject<InvalidOperationException>(() => DisplayServer.WindowGetNativeHandle(type));
                    Reject<ObjectDisposedException>(() => probe.Display!.WindowGetNativeHandleCore(type));
                }
                Check(DisplayServer.Service is null && RenderingServer.Service is null, "Native ownership released for reopen.");
            }
            Console.WriteLine("Native graphics handle checks passed.");
        }
        finally { ProjectSettings.Set(ProjectSettings.RenderingMethod, previous); ProjectSettings.Set(ProjectSettings.RenderingFallback, fallback); }
    }

    private sealed class Probe(Window? child) : Entity
    {
        internal DisplayServer? Display;
        internal int Frames;
        private nint[] _handles = [];
        private nint _window;

        protected override void OnReady()
        {
            var display = Display = DisplayServer.Service!;
            var server = RenderingServer.Service!;
            var driver = RenderingServer.GetCurrentRenderingDriverName();
            Console.WriteLine($"Handle check: {DisplayServer.GetName()}/{RenderingServer.GetCurrentRenderingMethod()}/{driver}");
            var expectedDriver = Environment.GetEnvironmentVariable("ELECTRON2D_HANDLE_DRIVER");
            if (expectedDriver is not null)
                Check(driver == expectedDriver, $"Expected renderer driver {expectedDriver}; SDL selected {driver}.");
            var gl = RenderingServer.GetCurrentRenderingMethod() == "compatibility" && driver is "opengl" or "opengles2";
            Reject<ArgumentOutOfRangeException>(() => DisplayServer.WindowGetNativeHandle((DisplayServer.HandleType)2));
            Reject<ArgumentOutOfRangeException>(() => DisplayServer.WindowGetNativeHandle(Types[0], int.MaxValue));
            Reject<InvalidOperationException>(() => Task.Run(() => DisplayServer.WindowGetNativeHandle(Types[0])).GetAwaiter().GetResult());
            if (child is not null && gl && driver == "opengl")
            {
                VerifyWindows(child, server);
                return;
            }
            gl &= !OperatingSystem.IsWindows();
            if (gl)
            {
                _window = SDL.GLGetCurrentWindow();
                _handles = Types.Select(type =>
                {
                    try { return DisplayServer.WindowGetNativeHandle(type); }
                    catch (NotSupportedException) { return 0; }
                }).ToArray();
                Check(_window != 0 && _handles[0] == SDL.GLGetCurrentContext() && _handles[0] != 0, "Window-associated owned context.");
                VerifyNative(_handles, display);
                var egl = SDL.EGLGetCurrentDisplay() != 0;
                for (var i = 1; i < Types.Length; i++)
                    Check((_handles[i] != 0) == (egl ? i <= 2 : i >= 3), "Each handle follows the actual EGL/GLX driver.");
                VerifyForeignContext();
            }
            else
            {
                foreach (var type in Types)
                {
                    Reject<NotSupportedException>(() => DisplayServer.WindowGetNativeHandle(type));
                    if (child is not null)
                        Reject<NotSupportedException>(() => DisplayServer.WindowGetNativeHandle(type, child.GetWindowID()));
                }
            }
            RenderingServer.SetDefaultClearColor(Colors.Red);
            RenderingServer.FramePostDraw += () =>
            {
                Frames++;
                using var pixels = server.Readback();
                Check(pixels.GetPixel(2, 2) == Colors.Red, "Handle queries retain rendering behavior.");
                if (gl)
                {
                    Check(SDL.GLGetCurrentWindow() == _window && SDL.GLGetCurrentContext() == _handles[0], "Renderer restored its context.");
                    for (var i = 0; i < Types.Length; i++)
                        if (_handles[i] != 0) Check(DisplayServer.WindowGetNativeHandle(Types[i]) == _handles[i], "Borrowed identity stable across frames.");
                }
                if (Frames == 2) Tree!.Quit();
            };
        }

        private void VerifyWindows(Window child, RenderingServer server)
        {
            var childID = child.GetWindowID();
            Check(childID > 0, "Child owns a native window.");
            var rootContext = DisplayServer.WindowGetNativeHandle(Types[0]);
            var childContext = DisplayServer.WindowGetNativeHandle(Types[0], childID);
            foreach (var type in Types.Skip(1))
            {
                Reject<NotSupportedException>(() => DisplayServer.WindowGetNativeHandle(type));
                Reject<NotSupportedException>(() => DisplayServer.WindowGetNativeHandle(type, childID));
            }
            Reject<InvalidOperationException>(() =>
                Task.Run(() => DisplayServer.WindowGetNativeHandle(Types[0], childID)).GetAwaiter().GetResult());
            RenderingServer.SetDefaultClearColor(Colors.Red);

            void VerifyFrame(int id, Color expected, nint context)
            {
                using var pixels = server.ReadbackNativeWindow(id);
                Check(pixels.GetPixel(2, 2) == expected, $"Native window {id} rendered {expected}.");
                var dc = WGLGetCurrentDC();
                var hwnd = DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle, id);
                Check(dc != 0 && WindowFromDC(dc) == hwnd && WGLGetCurrentContext() == context,
                    $"Native window {id} rendered with its borrowed WGL context.");
                Check(DisplayServer.WindowGetNativeHandle(Types[0]) == rootContext &&
                    DisplayServer.WindowGetNativeHandle(Types[0], childID) == childContext &&
                    WGLGetCurrentContext() == context && WGLGetCurrentDC() == dc,
                    "Both queries preserve the current WGL context and device context.");
            }

            RenderingServer.FramePostDraw += () =>
            {
                Check(rootContext != 0 && childContext != 0 && rootContext != childContext, "Windows own distinct live HGLRC values.");
                VerifyFrame(0, Colors.Red, rootContext);
                VerifyFrame(childID, Colors.Blue, childContext);
                var vendor = Marshal.PtrToStringAnsi(GLGetString(0x1F00));
                var renderer = Marshal.PtrToStringAnsi(GLGetString(0x1F01));
                Check(!string.IsNullOrEmpty(vendor) && !string.IsNullOrEmpty(renderer), "OpenGL reports its implementation.");
                if (Environment.GetEnvironmentVariable("ELECTRON2D_HANDLE_REQUIRE_GDI_GENERIC") == "1")
                    Check(vendor == "Microsoft Corporation" && renderer == "GDI Generic", "Expected the Microsoft GDI Generic WGL implementation.");

                Check(SDL.GLMakeCurrent(0, 0), SDL.GetError());
                Check(DisplayServer.WindowGetNativeHandle(Types[0]) == rootContext &&
                    DisplayServer.WindowGetNativeHandle(Types[0], childID) == childContext &&
                    WGLGetCurrentContext() == 0 && WGLGetCurrentDC() == 0,
                    "Both windows remain queryable without a current context.");
                Console.WriteLine($"WGL {vendor}/{renderer}: root and child HWNDs, pixels and context isolation verified.");

                if (++Frames == 1)
                {
                    var retiredID = childID;
                    child.Hide();
                    Reject<ArgumentOutOfRangeException>(() => DisplayServer.WindowGetNativeHandle(Types[0], retiredID));
                    child.Show();
                    childID = child.GetWindowID();
                    Check(childID > retiredID, "Showing the child creates a new native window identity.");
                    childContext = DisplayServer.WindowGetNativeHandle(Types[0], childID);
                }
                else
                {
                    Tree!.Quit();
                }
            };
        }

        private void VerifyForeignContext()
        {
            Check(SDL.GLGetAttribute(SDL.GLAttr.DepthSize, out var depth), SDL.GetError());
            Check(SDL.GLGetAttribute(SDL.GLAttr.StencilSize, out var stencil), SDL.GetError());
            Check(SDL.GLSetAttribute(SDL.GLAttr.DepthSize, 24) && SDL.GLSetAttribute(SDL.GLAttr.StencilSize, 8), SDL.GetError());
            var foreign = SDL.CreateWindow("Foreign context check", 32, 32, SDL.WindowFlags.OpenGL | SDL.WindowFlags.Hidden);
            Check(foreign != 0, SDL.GetError());
            nint context = 0;
            try
            {
                context = SDL.GLCreateContext(foreign);
                Check(context != 0 && SDL.GLGetCurrentWindow() == foreign, "A different native window is current.");
                if (_handles[2] != 0) Check(SDL.EGLGetCurrentConfig() != _handles[2], "Foreign window selected a different EGL config.");
                for (var i = 0; i < Types.Length; i++)
                    if (_handles[i] != 0) Check(DisplayServer.WindowGetNativeHandle(Types[i]) == _handles[i], "Query must not leak a foreign current context.");
                Check(SDL.GLGetCurrentContext() == context && SDL.GLGetCurrentWindow() == foreign, "Query does not change context selection.");
            }
            finally
            {
                if (context != 0) Check(SDL.GLDestroyContext(context), SDL.GetError());
                SDL.DestroyWindow(foreign);
                Check(SDL.GLSetAttribute(SDL.GLAttr.DepthSize, depth) && SDL.GLSetAttribute(SDL.GLAttr.StencilSize, stencil), SDL.GetError());
            }
            Check(DisplayServer.WindowGetNativeHandle(Types[0]) == _handles[0], "Owned context remains queryable while none is current.");
        }
    }

    [LibraryImport("opengl32.dll", EntryPoint = "wglGetCurrentContext")]
    private static partial nint WGLGetCurrentContext();

    [LibraryImport("opengl32.dll", EntryPoint = "wglGetCurrentDC")]
    private static partial nint WGLGetCurrentDC();

    [LibraryImport("user32.dll")]
    private static partial nint WindowFromDC(nint dc);

    [LibraryImport("opengl32.dll", EntryPoint = "glGetString")]
    private static partial nint GLGetString(uint name);

    private static unsafe void VerifyNative(nint[] handles, DisplayServer display)
    {
        if (handles[1] != 0)
        {
            var currentDisplay = (delegate* unmanaged[Cdecl]<nint>)SDL.EGLGetProcAddress("eglGetCurrentDisplay");
            var query = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, uint>)SDL.EGLGetProcAddress("eglQueryContext");
            var attribute = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, uint>)SDL.EGLGetProcAddress("eglGetConfigAttrib");
            int a = 0, b = 0;
            Check(currentDisplay() == handles[1] && query(handles[1], handles[0], 0x3028, &a) != 0 &&
                attribute(handles[1], handles[2], 0x3028, &b) != 0 && a == b, "Borrowed EGL config belongs to the native context.");
        }
        else
        {
            var nativeDisplay = DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.DisplayHandle);
            var query = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, int>)SDL.GLGetProcAddress("glXQueryContext");
            var attribute = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, int>)SDL.GLGetProcAddress("glXGetFBConfigAttrib");
            int a = 0, b = 0, visual = 0;
            Check(handles[4] != 0 && query(nativeDisplay, handles[0], 0x8013, &a) == 0 &&
                attribute(nativeDisplay, handles[4], 0x8013, &b) == 0 && a == b &&
                attribute(nativeDisplay, handles[4], 0x800B, &visual) == 0 && (nint)(uint)visual == handles[3],
                "Borrowed GLX framebuffer config and visual belong to the native context.");
        }
    }

    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}

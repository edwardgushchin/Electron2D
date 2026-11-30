using System.Runtime.InteropServices;
using SDL3;

namespace Electron2D;

internal sealed partial class CompatibilityCanvasBackend : CanvasBackend
{
    private readonly RenderTextureMemory _textureMemory = new();
    internal override RenderMemorySnapshot ReadMemory() => _textureMemory.Read();

    private readonly RenderHandle _renderer;
    private SDL.Vertex[] _vertices = [];
    private SDL.FPoint[] _linePoints = [];
    private SDL.Vertex[] _attributePoints = [], _attributeTriangles = [];
    private readonly bool _rasterAttributeLines;
    private readonly int _nativeLineMethod;
    private readonly Dictionary<Texture, (RenderHandle Handle, TexturePixels Pixels, ulong Revision, bool Exported)> _textures = [];
    private readonly HashSet<Texture> _usedTextures = [];
    private (nint Context, nint EGLDisplay, nint EGLConfig, nint GLXVisualID, nint GLXFBConfig) _graphics;
    private DisplayServer.VSyncMode _vSync;
    private readonly bool _transparentWindow;
    internal override DisplayServer.VSyncMode VSync => _vSync;
    internal override void SetVSync(DisplayServer.VSyncMode mode)
    {
        var interval = mode switch { DisplayServer.VSyncMode.Disabled => 0, DisplayServer.VSyncMode.Adaptive => -1, _ => 1 };
        if (!SDL.SetRenderVSync(_renderer.DangerousGetHandle(), interval))
        { interval = 1; Check(SDL.SetRenderVSync(_renderer.DangerousGetHandle(), interval), "set renderer presentation policy"); }
        _vSync = interval switch { 0 => DisplayServer.VSyncMode.Disabled, -1 => DisplayServer.VSyncMode.Adaptive, _ => DisplayServer.VSyncMode.Enabled };
    }
    internal override string Method => "compatibility";
    internal override string Driver { get; }

    internal CompatibilityCanvasBackend(SafeHandle window, string? driver = null)
    {
        _transparentWindow = (SDL.GetWindowFlags(window.DangerousGetHandle()) & SDL.WindowFlags.Transparent) != 0;
        _renderer = new RenderHandle(SDL.CreateRenderer(window.DangerousGetHandle(), driver), SDL.DestroyRenderer, window);
        try
        {
            Driver = SDL.GetRendererName(_renderer.DangerousGetHandle()) ?? "unknown";
            CaptureGraphicsHandles(window.DangerousGetHandle());
            int.TryParse(SDL.GetHint(SDL.Hints.RenderLineMethod), out var lineMethod);
            _nativeLineMethod = lineMethod;
            _rasterAttributeLines = Driver == "software" || lineMethod is not (2 or 3);
            if (Driver is "opengl" or "opengles2")
                AdapterIdentity = GraphicsAdapterIdentity.ReadGL(window.DangerousGetHandle());
            else if (OperatingSystem.IsWindows() && Driver is "direct3d11" or "direct3d12")
                AdapterIdentity = GraphicsAdapterIdentity.ReadDirect3DRenderer(_renderer.DangerousGetHandle(), Driver);
            Check(SDL.SetRenderDrawBlendMode(_renderer.DangerousGetHandle(), SDL.BlendMode.Blend), "set canvas blending");
        }
        catch { _renderer.Dispose(); throw; }
    }

    internal override nint GetNativeHandle(DisplayServer.HandleType type)
    {
        var handle = type switch
        {
            DisplayServer.HandleType.OpenGLContext => _graphics.Context,
            DisplayServer.HandleType.EGLDisplay => _graphics.EGLDisplay,
            DisplayServer.HandleType.EGLConfig => _graphics.EGLConfig,
            DisplayServer.HandleType.GLXVisualID => _graphics.GLXVisualID,
            DisplayServer.HandleType.GLXFBConfig => _graphics.GLXFBConfig,
            _ => 0,
        };
        return handle != 0 ? handle : base.GetNativeHandle(type);
    }

    [LibraryImport("opengl32.dll", EntryPoint = "wglGetCurrentContext")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint WGLGetCurrentContext();

    [LibraryImport("opengl32.dll", EntryPoint = "wglGetCurrentDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint WGLGetCurrentDC();

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint WindowFromDC(nint dc);

    private unsafe void CaptureGraphicsHandles(nint window)
    {
        if (OperatingSystem.IsWindows())
        {
            if (Driver == "opengl" && SDL.GetCurrentVideoDriver() == "windows" && SDL.GLGetCurrentWindow() == window)
            {
                var wglContext = WGLGetCurrentContext();
                var dc = WGLGetCurrentDC();
                var hwnd = SDL.GetPointerProperty(SDL.GetWindowProperties(window), SDL.Props.WindowWin32HWNDPointer, 0);
                if (wglContext != 0 && wglContext == SDL.GLGetCurrentContext() &&
                    dc != 0 && hwnd != 0 && WindowFromDC(dc) == hwnd)
                {
                    _graphics.Context = wglContext;
                }
            }
            return;
        }

        if (!OperatingSystem.IsLinux() || Driver is not ("opengl" or "opengles2") ||
            SDL.GetCurrentVideoDriver() is not ("x11" or "wayland") || SDL.GLGetCurrentWindow() != window)
            return;
        var context = SDL.GLGetCurrentContext();
        if (context == 0) return;
        // SDL's GL renderers create and make their owned context current before returning.
        // Capture once, while its window association is known; later queries must not use thread-current state.
        _graphics.Context = context;
        var display = SDL.EGLGetCurrentDisplay();
        var config = SDL.EGLGetCurrentConfig();
        if (display != 0 && config != 0)
        {
            var currentContext = (delegate* unmanaged[Cdecl]<nint>)SDL.EGLGetProcAddress("eglGetCurrentContext");
            var currentDisplay = (delegate* unmanaged[Cdecl]<nint>)SDL.EGLGetProcAddress("eglGetCurrentDisplay");
            var query = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, uint>)SDL.EGLGetProcAddress("eglQueryContext");
            var attribute = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, uint>)SDL.EGLGetProcAddress("eglGetConfigAttrib");
            int contextConfig = 0, configID = 0;
            if (currentContext != null && currentDisplay != null && query != null && attribute != null &&
                currentContext() == context && currentDisplay() == display &&
                query(display, context, 0x3028 /* EGL_CONFIG_ID */, &contextConfig) != 0 &&
                attribute(display, config, 0x3028, &configID) != 0 && contextConfig == configID)
            {
                _graphics.EGLDisplay = display;
                _graphics.EGLConfig = config;
                return;
            }
        }
        if (SDL.GetCurrentVideoDriver() != "x11") return;
        display = SDL.GetPointerProperty(SDL.GetWindowProperties(window), SDL.Props.WindowX11DisplayPointer, 0);
        var glContext = (delegate* unmanaged[Cdecl]<nint>)SDL.GLGetProcAddress("glXGetCurrentContext");
        var glDisplay = (delegate* unmanaged[Cdecl]<nint>)SDL.GLGetProcAddress("glXGetCurrentDisplay");
        var glQuery = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, int>)SDL.GLGetProcAddress("glXQueryContext");
        var configs = (delegate* unmanaged[Cdecl]<nint, int, int*, nint*>)SDL.GLGetProcAddress("glXGetFBConfigs");
        var glAttribute = (delegate* unmanaged[Cdecl]<nint, nint, int, int*, int>)SDL.GLGetProcAddress("glXGetFBConfigAttrib");
        int selectedConfig = 0, screen = -1;
        if (display == 0 || glContext == null || glDisplay == null || glQuery == null || configs == null || glAttribute == null ||
            glContext() != context || glDisplay() != display ||
            glQuery(display, context, 0x8013 /* GLX_FBCONFIG_ID */, &selectedConfig) != 0 || selectedConfig == 0 ||
            glQuery(display, context, 0x800C /* GLX_SCREEN */, &screen) != 0 || screen < 0 ||
            !NativeLibrary.TryLoad("libX11.so.6", out var x11)) return;
        try
        {
            if (!NativeLibrary.TryGetExport(x11, "XFree", out var free)) return;
            var count = 0;
            var values = configs(display, screen, &count);
            if (values == null) return;
            try
            {
                for (var i = 0; i < count; i++)
                {
                    int id = 0, visual = 0;
                    if (glAttribute(display, values[i], 0x8013, &id) != 0 || id != selectedConfig) continue;
                    _graphics.GLXFBConfig = values[i];
                    if (glAttribute(display, values[i], 0x800B /* GLX_VISUAL_ID */, &visual) == 0)
                        _graphics.GLXVisualID = unchecked((nint)(uint)visual);
                    break;
                }
            }
            finally { ((delegate* unmanaged[Cdecl]<nint, int>)free)((nint)values); }
        }
        finally { NativeLibrary.Free(x11); }
    }

    internal override Vector2i GetPixelSize()
    {
        Check(SDL.GetRenderOutputSize(_renderer.DangerousGetHandle(), out var width, out var height), "query output size");
        return new(width, height);
    }

    internal override void Draw(CanvasRenderTarget output, ReadOnlySpan<CanvasVertex> vertices, ReadOnlySpan<CanvasBatch> batches, Color clear, bool clearEnabled, double time, ReadOnlySpan<CanvasInstance> instances, CanvasLightingFrame lighting, bool processParticles = true, ReadOnlySpan<CanvasModelPose> modelPoses = default, CanvasRenderTiming? timing = null, CanvasPostProcess postProcess = default)
        => DrawCanvas(output, default, vertices, batches, clear, clearEnabled, timing);

    internal void DrawDirect(Rect2 region, ReadOnlySpan<CanvasVertex> vertices, ReadOnlySpan<CanvasBatch> batches,
        Color clear, bool clearEnabled, CanvasRenderTiming? timing)
        => DrawCanvas(null, region, vertices, batches, clear, clearEnabled, timing);

    private void DrawCanvas(CanvasRenderTarget? output, Rect2 directRegion, ReadOnlySpan<CanvasVertex> vertices,
        ReadOnlySpan<CanvasBatch> batches, Color clear, bool clearEnabled, CanvasRenderTiming? timing)
    {
        var measured = (GLTiming?)timing;
        ResetRenderInfo();
        foreach (var batch in batches)
            if (batch.Glyph.Mode != CanvasGlyphMode.None) throw new NotSupportedException("Glyph distance and component coverage require GPU rendering.");
            else if (batch.Lighting is not null)
                throw new NotSupportedException("Canvas lighting requires the GPU renderer.");
            else if (batch.ShaderCode is not null)
                throw new NotSupportedException("The compatibility renderer does not execute shader materials.");
        if (Driver == "software")
            foreach (var batch in batches)
                if (batch.Blend != BlendMode.Mix || batch.GroupShader || batch.MaskShader)
                    throw new NotSupportedException($"The software compatibility renderer cannot execute {(batch.GroupShader || batch.MaskShader ? BlendMode.PremultAlpha : batch.Blend)} canvas blending.");
        var renderer = _renderer.DangerousGetHandle();
        if (measured is not null) { Check(SDL.FlushRenderer(renderer), "flush before measured canvas"); measured.Begin(); }
        var origin = output is null ? directRegion.Position : Vector2.Zero;
        if (output is null) directRegion = directRegion.Intersection(new Rect2(Vector2.Zero, GetPixelSize()));
        var screen = false; var layered = false; var redrawOverlay = false;
        foreach (var batch in batches)
        {
            if (batch.Operation == CanvasOperation.EnvironmentBoundary) { layered = true; continue; }
            if (batch.Operation == CanvasOperation.RedrawOverlay) { redrawOverlay = output is not null; continue; }
            if (batch.MIPMaps) throw new NotSupportedException("The compatibility renderer cannot generate canvas backbuffer mipmaps.");
            screen |= batch.Operation != CanvasOperation.Draw || batch.GroupShader || batch.MaskShader;
        }
        if (layered || redrawOverlay)
        {
            var history = output!.PostProcess ??= new(CreateTarget(output.Size, default));
            history.PendingRaw ??= CreateTarget(output.Size, default);
        }
        if (screen)
            _ = BackBuffer(output ?? throw new NotSupportedException("Direct viewports cannot copy or group screen pixels."), false);
        foreach (var batch in batches)
            if (batch.MaskShader) { output!.MaskBuffer ??= CreateTarget(output.Size, default); break; }
        foreach (var batch in batches)
            if (!batch.GroupShader && batch.Texture is { } texture)
            {
                if (Driver == "software" && batch.Filter == TextureFilter.Linear)
                    throw new NotSupportedException("The software compatibility driver cannot linearly filter canvas triangles; select Nearest or a hardware renderer.");
                if (batch.Filter >= TextureFilter.NearestWithMipmaps)
                    throw new NotSupportedException("The compatibility renderer cannot sample texture mipmaps or use anisotropic filtering.");
                if (batch.Repeat == TextureRepeat.Mirror)
                    throw new NotSupportedException("The compatibility renderer cannot use mirrored texture repeat.");
                texture = CanvasSample(texture);
                if (texture is ServerTexture { NativeTexture: { } imported }) ValidateImportedTexture(imported);
                else if (texture is not ViewportTexture && _usedTextures.Add(texture)) PrepareTexture(texture);
                var dimensions = texture.GetSize();
                if (batch.Repeat == TextureRepeat.Enabled && (((int)dimensions.X & ((int)dimensions.X - 1)) != 0 || ((int)dimensions.Y & ((int)dimensions.Y - 1)) != 0) &&
                    !SDL.GetBooleanProperty(SDL.GetRendererProperties(renderer), SDL.Props.RendererTextureWrappingBoolean, false))
                    throw new NotSupportedException("This compatibility driver cannot repeat textures whose dimensions are not powers of two.");
            }
        Check(SDL.SetRenderTarget(renderer, output?.Next.DangerousGetHandle() ?? 0), "bind canvas framebuffer");
        try
        {
            SetClip(null);
            if (clearEnabled)
            {
                Check(SDL.SetRenderDrawColorFloat(renderer, clear.R, clear.G, clear.B, clear.A), "set clear color");
                if (output is null)
                {
                    var rect = new SDL.FRect { X = directRegion.Position.X, Y = directRegion.Position.Y, W = directRegion.Size.X, H = directRegion.Size.Y };
                    Check(SDL.SetRenderDrawBlendMode(renderer, SDL.BlendMode.None), "replace direct viewport clear region");
                    unsafe { Check(SDL.RenderFillRect(renderer, (nint)(&rect)), "clear direct viewport region"); }
                }
                else Check(SDL.RenderClear(renderer), "clear canvas framebuffer");
            }
            else if (output is not null)
            {
                var previous = output.PostProcess is { HasRawFrame: true } history ? history.Raw : output.Current;
                Check(SDL.SetTextureBlendMode(previous.DangerousGetHandle(), SDL.BlendMode.None), "preserve framebuffer blending");
                Check(SDL.RenderTexture(renderer, previous.DangerousGetHandle(), 0, 0), "preserve completed canvas image");
            }
            if (_vertices.Length < vertices.Length) Array.Resize(ref _vertices, Math.Max(vertices.Length, _vertices.Length * 2));
            for (var i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                _vertices[i] = new SDL.Vertex
                {
                    Position = new SDL.FPoint { X = v.Position.X + origin.X, Y = v.Position.Y + origin.Y },
                    Color = new SDL.FColor { R = v.Color.R, G = v.Color.G, B = v.Color.B, A = v.Color.A },
                    TexCoord = new SDL.FPoint { X = v.UV.X, Y = v.UV.Y }
                };
            }
            Rect2i? activeClip = null; var inMask = false;
            foreach (var batch in batches)
            {
                if (batch.Operation == CanvasOperation.RedrawOverlay && (!redrawOverlay || layered)) continue;
                if (batch.Operation is CanvasOperation.EnvironmentBoundary or CanvasOperation.RedrawOverlay)
                {
                    var raw = output!.PostProcess!.PendingRaw!.DangerousGetHandle();
                    var canvas = output.Next.DangerousGetHandle();
                    Check(SDL.SetRenderTarget(renderer, raw), "bind background history target");
                    Check(SDL.SetRenderClipRect(renderer, 0), "clear background history clipping");
                    Check(SDL.SetTextureBlendMode(canvas, SDL.BlendMode.None), "set background history blending");
                    Check(SDL.RenderTexture(renderer, canvas, 0, 0), "copy the background before foreground layers");
                    Check(SDL.SetRenderTarget(renderer, canvas), "restore canvas after background history");
                    Check(SDL.SetRenderClipRect(renderer, 0), "reset clipping for foreground layers");
                    activeClip = null;
                    continue;
                }
                if (batch.Operation is CanvasOperation.Copy or CanvasOperation.MaskBegin)
                {
                    Check(SDL.SetRenderTarget(renderer, output!.BackBuffer!.DangerousGetHandle()), "bind screen copy target");
                    Check(SDL.SetRenderClipRect(renderer, 0), "clear copy clipping");
                    if (batch.Region.HasArea())
                    {
                        var rect = new SDL.FRect { X = batch.Region.Position.X, Y = batch.Region.Position.Y, W = batch.Region.Size.X, H = batch.Region.Size.Y };
                        Check(SDL.SetTextureBlendMode(output!.Next.DangerousGetHandle(), SDL.BlendMode.None), "set screen copy blending");
                        Check(SDL.RenderTexture(renderer, output!.Next.DangerousGetHandle(), in rect, in rect), "copy screen region");
                    }
                    var target = batch.Operation == CanvasOperation.MaskBegin ? output!.BackBuffer! : output!.Next;
                    Check(SDL.SetRenderTarget(renderer, target.DangerousGetHandle()), "restore canvas after copy");
                    Check(SDL.SetRenderClipRect(renderer, 0), "reset canvas copy clipping"); activeClip = null;
                    continue;
                }
                if (batch.Operation == CanvasOperation.MaskEnd && !inMask)
                {
                    inMask = true;
                    Check(SDL.SetRenderTarget(renderer, (batch.MaskShader ? output!.MaskBuffer! : output!.Next).DangerousGetHandle()), "bind mask result target");
                    Check(SDL.SetRenderClipRect(renderer, 0), "reset mask clipping"); activeClip = null;
                    if (batch.MaskShader) { Check(SDL.SetRenderDrawColorFloat(renderer, 0, 0, 0, 0), "set mask clear"); Check(SDL.RenderClear(renderer), "clear mask alpha target"); }
                }
                if (batch.Operation == CanvasOperation.MaskFinish)
                {
                    if (batch.MaskShader && batch.Region.HasArea())
                    {
                        var rect = new SDL.FRect { X = batch.Region.Position.X, Y = batch.Region.Position.Y, W = batch.Region.Size.X, H = batch.Region.Size.Y };
                        Check(SDL.SetRenderClipRect(renderer, 0), "reset mask composite clipping");
                        var maskBlend = SDL.ComposeCustomBlendMode(SDL.BlendFactor.DstAlpha, SDL.BlendFactor.Zero, SDL.BlendOperation.Add, SDL.BlendFactor.Zero, SDL.BlendFactor.One, SDL.BlendOperation.Add);
                        Check(SDL.SetTextureBlendMode(output!.BackBuffer!.DangerousGetHandle(), maskBlend), "set screen mask blending");
                        Check(SDL.SetTextureScaleMode(output!.BackBuffer.DangerousGetHandle(), SDL.ScaleMode.Nearest), "set screen mask filtering");
                        Check(SDL.RenderTexture(renderer, output!.BackBuffer.DangerousGetHandle(), in rect, in rect), "apply screen RGB to mask alpha");
                        Check(SDL.SetRenderTarget(renderer, output!.Next.DangerousGetHandle()), "restore main mask target");
                        Check(SDL.SetRenderClipRect(renderer, 0), "reset final mask clipping");
                        Check(SDL.SetTextureBlendMode(output!.MaskBuffer!.DangerousGetHandle(), SDL.BlendMode.BlendPremultiplied), "set mask composite blending");
                        Check(SDL.RenderTexture(renderer, output!.MaskBuffer.DangerousGetHandle(), in rect, in rect), "composite masked children");
                    }
                    else Check(SDL.SetRenderTarget(renderer, output!.Next.DangerousGetHandle()), "restore main after mask");
                    Check(SDL.SetRenderClipRect(renderer, 0), "reset completed mask clipping"); activeClip = null; inMask = false;
                    continue;
                }
                if (batch.Operation is CanvasOperation.GroupBegin or CanvasOperation.GroupEnd)
                {
                    var target = batch.Operation == CanvasOperation.GroupBegin ? output!.BackBuffer! : output!.Next;
                    Check(SDL.SetRenderTarget(renderer, target.DangerousGetHandle()), "switch group render target");
                    Check(SDL.SetRenderClipRect(renderer, 0), "reset group clipping"); activeClip = null;
                }
                if (batch.Count == 0 || batch.Clip is { } emptyClip && !emptyClip.HasArea()) continue;
                if (batch.Clip != activeClip)
                {
                    SetClip(batch.Clip);
                    activeClip = batch.Clip;
                }
                var mode = batch.Repeat == TextureRepeat.Enabled ? SDL.TextureAddressMode.Wrap : SDL.TextureAddressMode.Clamp;
                Check(SDL.SetRenderTextureAddressMode(renderer, mode, mode), "set texture addressing");
                var texture = batch.GroupShader ? output!.BackBuffer!.DangerousGetHandle() : batch.Texture is null ? 0 : TextureHandle(batch.Texture);
                var blend = batch.Operation == CanvasOperation.GroupBegin ? SDL.BlendMode.None : CanvasBlend(batch.GroupShader ? BlendMode.PremultAlpha : batch.Blend);
                if (texture == 0) Check(SDL.SetRenderDrawBlendMode(renderer, blend), "set canvas geometry blending");
                else Check(SDL.SetTextureBlendMode(texture, blend), "set canvas texture blending");
                if (texture != 0) Check(SDL.SetTextureScaleMode(texture,
                    batch.Filter == TextureFilter.Linear ? SDL.ScaleMode.Linear : SDL.ScaleMode.Nearest), "set canvas texture filtering");
                for (var vertex = batch.First; vertex < batch.First + batch.Count; ++vertex)
                {
                    var color = vertices[vertex].Color * (batch.CanvasModulation ?? Colors.White);
                    if (!color.IsFinite()) throw new InvalidOperationException("Canvas modulation overflowed finite colors.");
                    _vertices[vertex].Color = new() { R = color.R, G = color.G, B = color.B, A = color.A };
                }
                if (batch.Primitive == MeshPrimitiveType.Points)
                {
                    RecordCanvasDraw(batch, DrawPoints(renderer, texture, _vertices.AsSpan(batch.First, batch.Count), Driver == "software" && texture != 0));
                    continue;
                }
                if (batch.Primitive is MeshPrimitiveType.Lines or MeshPrimitiveType.LineStrip)
                {
                    RecordCanvasDraw(batch, DrawThinLines(renderer, texture, _vertices.AsSpan(batch.First, batch.Count), batch.Primitive, batch.SnapNativeLines));
                    continue;
                }
                // SDL 3.4.16's software quad shortcut loses transposed/constant UVs. Separate triangles bypass it.
                var step = Driver == "software" && texture != 0 ? 3 : batch.Count;
                for (var first = batch.First; first < batch.First + batch.Count; first += step)
                    Check(SDL.RenderGeometry(renderer, texture, _vertices.AsSpan(first, step), step, 0, 0), "draw canvas geometry");
                RecordCanvasDraw(batch, batch.Count / step);
            }
            output?.Commit();
            if (output?.PostProcess is { } completedHistory)
            {
                if (layered || redrawOverlay)
                {
                    (completedHistory.Raw, completedHistory.PendingRaw) = (completedHistory.PendingRaw!, completedHistory.Raw);
                    completedHistory.HasRawFrame = true;
                }
                else
                {
                    output.PostProcess = null;
                    completedHistory.Dispose();
                }
            }
        }
        finally
        {
            try { if (measured is not null) { Check(SDL.FlushRenderer(renderer), "flush measured canvas"); measured.End(); } }
            finally
            {
                try { Check(SDL.SetRenderClipRect(renderer, 0), "clear canvas clipping"); }
                finally { Check(SDL.SetRenderTarget(renderer, 0), "restore window render target"); }
            }
        }

        void SetClip(Rect2i? clip)
        {
            if (output is null)
            {
                var region = clip is { } scissor
                    ? directRegion.Intersection(new Rect2(origin + scissor.Position, scissor.Size))
                    : directRegion;
                var left = (int)MathF.Floor(region.Position.X);
                var top = (int)MathF.Floor(region.Position.Y);
                var rect = new SDL.Rect
                {
                    X = left,
                    Y = top,
                    W = (int)MathF.Ceiling(region.End.X) - left,
                    H = (int)MathF.Ceiling(region.End.Y) - top
                };
                Check(SDL.SetRenderClipRect(renderer, in rect), "clip direct viewport");
            }
            else if (clip is { } scissor)
            {
                var rect = new SDL.Rect { X = scissor.Position.X, Y = scissor.Position.Y, W = scissor.Size.X, H = scissor.Size.Y };
                Check(SDL.SetRenderClipRect(renderer, in rect), "set canvas clipping");
            }
            else Check(SDL.SetRenderClipRect(renderer, 0), "clear canvas clipping");
        }
    }

    private int DrawPoints(nint renderer, nint texture, ReadOnlySpan<SDL.Vertex> vertices, bool splitTriangles)
    {
        var calls = 0;
        Span<SDL.Vertex> quad = stackalloc SDL.Vertex[6];
        foreach (var center in vertices)
        {
            if (texture == 0)
            {
                SetPrimitiveColor(renderer, center.Color);
                Check(SDL.RenderPoint(renderer, center.Position.X, center.Position.Y), "draw compatibility point");
                calls++;
                continue;
            }
            var origin = Driver switch
            {
                "software" => new SDL.FPoint { X = MathF.Truncate(center.Position.X), Y = MathF.Truncate(center.Position.Y) },
                "opengl" => LinePoint(center.Position, true),
                "opengles2" or "vulkan" or "gpu" => center.Position,
                // shortcut: retain centered coverage on other drivers until their native point oracles execute.
                _ => new SDL.FPoint { X = center.Position.X - .5f, Y = center.Position.Y - .5f }
            };
            quad.Fill(center);
            for (var j = 0; j < quad.Length; j++)
                quad[j].Position = new() { X = origin.X + (j is 0 or 1 or 3 ? 1 : 0), Y = origin.Y + (j is 0 or 3 or 5 ? 0 : 1) };
            var step = splitTriangles ? 3 : 6;
            for (var first = 0; first < quad.Length; first += step)
            {
                Check(SDL.RenderGeometry(renderer, texture, quad.Slice(first, step), step, 0, 0), "draw compatibility point");
                calls++;
            }
        }
        return calls;
    }

    private int DrawThinLines(nint renderer, nint texture, ReadOnlySpan<SDL.Vertex> vertices, MeshPrimitiveType primitive, bool snap)
    {
        if (texture == 0 && primitive == MeshPrimitiveType.LineStrip && vertices.Length > 1)
        {
            var flat = true;
            foreach (var vertex in vertices) flat &= SameColor(vertex.Color, vertices[0].Color);
            if (flat)
            {
                if (_linePoints.Length < vertices.Length) Array.Resize(ref _linePoints, Math.Max(vertices.Length, _linePoints.Length * 2));
                var count = 0;
                foreach (var vertex in vertices)
                {
                    var point = LinePoint(vertex.Position, snap);
                    if (count == 0 || point.X != _linePoints[count - 1].X || point.Y != _linePoints[count - 1].Y) _linePoints[count++] = point;
                }
                if (count < 2) return 0;
                SetPrimitiveColor(renderer, vertices[0].Color);
                Check(SDL.RenderLines(renderer, _linePoints.AsSpan(0, count), count), "draw compatibility line strip");
                return 1;
            }
        }
        var attributes = texture != 0 || primitive == MeshPrimitiveType.LineStrip;
        for (var i = 1; !attributes && i < vertices.Length; i += 2) attributes = !SameColor(vertices[i - 1].Color, vertices[i].Color);
        if (_nativeLineMethod == 3 && Driver != "software" && attributes) return DrawGeometryAttributeLines(renderer, texture, vertices, primitive, snap);
        if (_rasterAttributeLines && attributes) return DrawAttributeLines(renderer, texture, vertices, primitive, snap);
        if (_nativeLineMethod == 2 && Driver is "opengl" or "opengles2" && attributes) return DrawGLAttributeLines(renderer, texture, vertices, primitive, snap);
        if (_nativeLineMethod == 2 && attributes) return DrawMaskedNativeLines(renderer, texture, vertices, primitive, snap);
        var calls = 0; Span<SDL.FPoint> endpoints = stackalloc SDL.FPoint[2];
        for (var i = 1; i < vertices.Length; i += 2)
        {
            endpoints[0] = LinePoint(vertices[i - 1].Position, snap); endpoints[1] = LinePoint(vertices[i].Position, snap);
            if (EqualPoint(endpoints[0], endpoints[1])) continue;
            SetPrimitiveColor(renderer, vertices[i - 1].Color);
            Check(SDL.RenderLines(renderer, endpoints, 2), "draw compatibility line"); calls++;
        }
        return calls;
    }

    // Attribute coverage follows the SDL point-line/software queues; adapted selection, see licence/SDL-LICENSE.txt.
    private int DrawAttributeLines(nint renderer, nint texture, ReadOnlySpan<SDL.Vertex> vertices, MeshPrimitiveType primitive, bool snap)
    {
        Check(SDL.GetRenderViewport(renderer, out var viewport), "read attribute line bounds");
        viewport.X = viewport.Y = 0;
        var software = Driver == "software"; var clip = viewport;
        if (software && SDL.RenderClipEnabled(renderer))
        {
            Check(SDL.GetRenderClipRect(renderer, out var current), "read attribute line clipping");
            if (!SDL.GetRectIntersection(viewport, current, out clip)) return 0;
        }
        var connected = primitive == MeshPrimitiveType.LineStrip; var last = vertices.Length - 1;
        if (connected) while (last > 0 && EqualPoint(LinePoint(vertices[last - 1].Position, snap), LinePoint(vertices[last].Position, snap))) last--;
        var count = 0;
        for (var i = 1; i <= last; i += connected ? 1 : 2)
        {
            var a = vertices[i - 1]; var b = vertices[i]; a.Position = LinePoint(a.Position, snap); b.Position = LinePoint(b.Position, snap);
            if (EqualPoint(a.Position, b.Position)) continue;
            var drawEnd = !connected || i == last && !EqualPoint(b.Position, LinePoint(vertices[0].Position, snap));
            if (!software && (a.Position.X == b.Position.X || a.Position.Y == b.Position.Y))
            {
                var x = MathF.Min(a.Position.X, b.Position.X); var y = MathF.Min(a.Position.Y, b.Position.Y);
                var right = MathF.Max(a.Position.X, b.Position.X); var bottom = MathF.Max(a.Position.Y, b.Position.Y);
                if (a.Position.X == b.Position.X) { right++; bottom += drawEnd ? 1 : 0; if (!drawEnd && b.Position.Y < a.Position.Y) { y++; bottom++; } }
                else { bottom++; right += drawEnd ? 1 : 0; if (!drawEnd && b.Position.X < a.Position.X) { x++; right++; } }
                var leftPixel = Math.Max(clip.X, RectPixel(x)); var topPixel = Math.Max(clip.Y, RectPixel(y));
                var rightPixel = Math.Min(clip.X + clip.W, RectPixel(right)); var bottomPixel = Math.Min(clip.Y + clip.H, RectPixel(bottom));
                for (var py = topPixel; py < bottomPixel; py++) for (var px = leftPixel; px < rightPixel; px++) AttributePoint(ref count, px, py, a, b);
                continue;
            }
            var x1 = a.Position.X; var y1 = a.Position.Y; var x2 = b.Position.X; var y2 = b.Position.Y;
            // Clip extreme finite input before integer conversion, bounding raster work by the viewport.
            if (MathF.Max(MathF.Max(MathF.Abs(x1), MathF.Abs(y1)), MathF.Max(MathF.Abs(x2), MathF.Abs(y2))) > int.MaxValue / 4f &&
                !SDL.GetRectAndLineIntersectionFloat(new SDL.FRect { X = clip.X, Y = clip.Y, W = clip.W, H = clip.H }, ref x1, ref y1, ref x2, ref y2)) continue;
            var ax = software ? (int)x1 : (int)MathF.Round(x1, MidpointRounding.AwayFromZero);
            var ay = software ? (int)y1 : (int)MathF.Round(y1, MidpointRounding.AwayFromZero);
            var bx = software ? (int)x2 : (int)MathF.Round(x2, MidpointRounding.AwayFromZero);
            var by = software ? (int)y2 : (int)MathF.Round(y2, MidpointRounding.AwayFromZero);
            if (software && drawEnd)
            {
                var start = connected ? LinePoint(vertices[0].Position, snap) : a.Position;
                drawEnd = bx != (int)start.X || by != (int)start.Y;
            }
            var endX = bx; var endY = by;
            if (!SDL.GetRectAndLineIntersection(clip, ref ax, ref ay, ref bx, ref by)) continue;
            if (software && (bx != endX || by != endY)) drawEnd = true;
            var dx = Math.Abs(bx - ax); var dy = Math.Abs(by - ay); var majorX = dx >= dy;
            var error = 2 * (majorX ? dy : dx) - (majorX ? dx : dy);
            var sx = ax > bx ? -1 : 1; var sy = ay > by ? -1 : 1;
            var length = Math.Max(dx, dy) + (drawEnd ? 1 : 0);
            for (var step = 0; step < length; step++)
            {
                AttributePoint(ref count, ax, ay, a, b);
                var diagonal = error >= 0;
                error += 2 * ((majorX ? dy : dx) - (diagonal ? majorX ? dx : dy : 0));
                if (majorX || diagonal) ax += sx;
                if (!majorX || diagonal) ay += sy;
            }
        }
        if (count == 0) return 0;
        var triangleCount = checked(count * 6);
        if (_attributeTriangles.Length < triangleCount) Array.Resize(ref _attributeTriangles, Math.Max(triangleCount, _attributeTriangles.Length * 2));
        for (var i = 0; i < count; i++)
        {
            var point = _attributePoints[i]; var x = point.Position.X; var y = point.Position.Y;
            var first = i * 3; var second = count * 3 + first;
            _attributeTriangles[first] = _attributeTriangles[first + 1] = _attributeTriangles[first + 2] = point;
            _attributeTriangles[second] = _attributeTriangles[second + 1] = _attributeTriangles[second + 2] = point;
            _attributeTriangles[first + 1].Position.X = x + 1; _attributeTriangles[first + 2].Position.Y = y + 1;
            _attributeTriangles[second].Position = new() { X = x + 1, Y = y + 1 };
            _attributeTriangles[second + 1].Position.X = x + 1; _attributeTriangles[second + 2].Position.Y = y + 1;
        }
        // Separate triangle halves bypass SDL software's constant-UV quad shortcut without one call per pixel.
        var calls = software && texture != 0 ? 2 : 1; var perCall = triangleCount / calls;
        for (var i = 0; i < calls; i++) Check(SDL.RenderGeometry(renderer, texture, _attributeTriangles.AsSpan(i * perCall, perCall), perCall, 0, 0), "draw attributed compatibility lines");
        return calls;
    }

    private static int RectPixel(float value) => (int)Math.Clamp(MathF.Ceiling(value - .5f), int.MinValue + 1f, int.MaxValue - 128f);
    private static bool EqualPoint(SDL.FPoint a, SDL.FPoint b) => a.X == b.X && a.Y == b.Y;

    private void AttributePoint(ref int count, int x, int y, SDL.Vertex a, SDL.Vertex b)
    {
        if (_attributePoints.Length == count) Array.Resize(ref _attributePoints, Math.Max(count + 1, count * 2));
        var dx = (double)b.Position.X - a.Position.X; var dy = (double)b.Position.Y - a.Position.Y;
        var t = Math.Clamp(((x - (double)a.Position.X) * dx + (y - (double)a.Position.Y) * dy) / (dx * dx + dy * dy), 0, 1);
        _attributePoints[count++] = new()
        {
            Position = new() { X = x, Y = y },
            Color = new() { R = AttributeLerp(a.Color.R, b.Color.R, t), G = AttributeLerp(a.Color.G, b.Color.G, t), B = AttributeLerp(a.Color.B, b.Color.B, t), A = AttributeLerp(a.Color.A, b.Color.A, t) },
            TexCoord = new() { X = AttributeLerp(a.TexCoord.X, b.TexCoord.X, t), Y = AttributeLerp(a.TexCoord.Y, b.TexCoord.Y, t) }
        };
    }

    private static float AttributeLerp(float a, float b, double t) => (float)(a * (1 - t) + b * t);

    private static SDL.FPoint LinePoint(SDL.FPoint point, bool snap)
    {
        if (!snap) return point;
        var position = CanvasGeometry.Snap(new(point.X, point.Y));
        return new() { X = position.X, Y = position.Y };
    }

    private static bool SameColor(SDL.FColor a, SDL.FColor b) => a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;

    private static void SetPrimitiveColor(nint renderer, SDL.FColor color) =>
        Check(SDL.SetRenderDrawColorFloat(renderer, color.R, color.G, color.B, color.A), "set compatibility primitive color");

    private bool _directPresentation;

    internal void BeginDirectPresentation()
    {
        var renderer = _renderer.DangerousGetHandle();
        Check(SDL.SetRenderTarget(renderer, 0), "bind the native window framebuffer");
        Check(SDL.SetRenderClipRect(renderer, 0), "reset window clipping");
        ClearPresentation(renderer);
    }

    internal void EndDirectPresentation()
    {
        Check(SDL.RenderPresent(_renderer.DangerousGetHandle()), "present direct canvas");
        _directPresentation = true;
        DiscardPresentation();
    }

    internal override Image ReadbackScreen(CanvasRenderTarget? content) => _directPresentation
        ? throw new NotSupportedException("The last window frame was drawn directly to screen.")
        : base.ReadbackScreen(content);

    private void ClearPresentation(nint renderer)
    {
        Check(SDL.SetRenderDrawColorFloat(renderer, 0, 0, 0, _transparentWindow ? 0 : 1), "set presentation margins");
        Check(SDL.RenderClear(renderer), "clear presentation margins");
    }

    internal void CopyPresentation(CanvasPresentation view, Vector2i client)
    {
        if (!PresentationRegion(view.Rect, client, out var clipped, out var uv)) return;
        var source = view.Target.Current.DangerousGetHandle();
        Check(SDL.SetTextureBlendMode(source, SDL.BlendMode.None), "set presentation blending");
        Check(SDL.SetTextureScaleMode(source, SDL.ScaleMode.Nearest), "set presentation filtering");
        var src = new SDL.FRect { X = uv.Position.X * view.Target.Size.X, Y = uv.Position.Y * view.Target.Size.Y, W = uv.Size.X * view.Target.Size.X, H = uv.Size.Y * view.Target.Size.Y };
        var dst = new SDL.FRect { X = clipped.Position.X, Y = clipped.Position.Y, W = clipped.Size.X, H = clipped.Size.Y };
        Check(SDL.RenderTexture(_renderer.DangerousGetHandle(), source, in src, in dst), "copy viewport to presentation");
    }

    internal override void Present(ReadOnlySpan<CanvasPresentation> viewports)
    {
        var renderer = _renderer.DangerousGetHandle(); var presentation = PreparePresentation();
        Check(SDL.SetRenderTarget(renderer, presentation.Next.DangerousGetHandle()), "bind presentation target");
        try
        {
            ClearPresentation(renderer);
            foreach (var view in viewports) CopyPresentation(view, presentation.Size);
            presentation.Commit();
        }
        finally { Check(SDL.SetRenderTarget(renderer, 0), "restore window target"); }
        var texture = presentation.Current.DangerousGetHandle();
        Check(SDL.SetTextureBlendMode(texture, SDL.BlendMode.None), "set presentation copy blending");
        Check(SDL.RenderTexture(renderer, texture, 0, 0), "copy presentation to window");
        Check(SDL.RenderPresent(renderer), "present canvas");
        _directPresentation = false;
    }

    internal override void Sync(CanvasRenderTarget? target)
    {
        var renderer = _renderer.DangerousGetHandle();
        var previous = SDL.GetRenderTarget(renderer);
        if (target?.HasFrame == true) Check(SDL.SetRenderTarget(renderer, target.Current.DangerousGetHandle()), "bind synchronization target");
        try
        {
            // A bounded readback waits for prior driver work on every compatibility backend.
            using var pixel = new RenderHandle(SDL.RenderReadPixels(renderer, new SDL.Rect { W = 1, H = 1 }), SDL.DestroySurface);
        }
        finally { Check(SDL.SetRenderTarget(renderer, previous), "restore synchronization target"); }
    }

    internal override void ReleaseTemporaryTexture(Texture texture)
    { _usedTextures.Remove(texture); if (_textures.Remove(texture, out var value)) value.Handle.Dispose(); }

    internal override void BeginFrame() => _usedTextures.Clear();
    internal override void EndFrame() { foreach (var pair in _textures) if (!_usedTextures.Contains(pair.Key) && ((!pair.Key.RetainRendererCache && !pair.Value.Exported) || pair.Key.IsDisposed)) { pair.Value.Handle.Dispose(); _textures.Remove(pair.Key); } }
    private static Texture CanvasSample(Texture texture)
    {
        for (var depth = 0; depth <= 1024; depth++)
        {
            if (texture is AtlasTexture atlas) { texture = atlas.RenderingTexture ?? RenderingTextureRegistry.WhiteTexture; continue; }
            if (texture is CanvasTexture canvas) { texture = canvas.DiffuseTexture ?? RenderingTextureRegistry.WhiteTexture; continue; }
            if (texture is ServerTexture { IsProxy: true } proxy) { texture = RenderingTextureRegistry.ResolveProxySource(proxy.ProxyTarget) ?? RenderingTextureRegistry.PlaceholderTexture; continue; }
            if (texture is DrawableTexture) throw new NotSupportedException("Writable texture sampling requires the GPU renderer.");
            return texture;
        }
        throw new InvalidOperationException("Texture view depth exceeds 1024.");
    }
    private nint TextureHandle(Texture texture)
    {
        texture = CanvasSample(texture);
        if (texture is ViewportTexture view) { var viewport = view.Bound ?? throw new InvalidOperationException("The sampled viewport texture is unresolved."); return (FindTarget(viewport) ?? throw new InvalidOperationException("The sampled viewport has no native target.")).Current.DangerousGetHandle(); }
        if (texture is ServerTexture { NativeTexture: { } imported }) return imported.Handle;
        return _textures[texture].Handle.DangerousGetHandle();
    }

    internal NativeCanvasTexture ImportNativeTexture(nint native, Vector2i size)
    {
        if (Driver == "direct3d12")
        {
            foreach (var entry in _textures.Values)
                if (D3D12Resource(entry.Handle) == native)
                    throw new ArgumentException("The resource already belongs to this renderer.", "nativeHandle");
            foreach (var target in ViewportTargets)
                if (D3D12Resource(target.Current) == native || D3D12Resource(target.Next) == native)
                    throw new ArgumentException("The resource already belongs to a viewport target.", "nativeHandle");
        }
        return new(this, _renderer, native, size);
    }

    private static nint D3D12Resource(RenderHandle texture) =>
        SDL.GetPointerProperty(SDL.GetTextureProperties(texture.DangerousGetHandle()), SDL.Props.TextureD3D12TexturePointer, 0);

    internal void FlushImportedTexture() => Check(SDL.FlushRenderer(_renderer.DangerousGetHandle()), "flush native texture commands");

    private void ValidateImportedTexture(NativeCanvasTexture texture)
    {
        if (!ReferenceEquals(texture.Backend, this))
            throw new NotSupportedException("The imported texture belongs to a different Compatibility renderer.");
    }
    internal override RenderHandle CreateTarget(Vector2i size, Color clear, bool mipmaps = false, bool HDR = false)
    {
        ValidateHDR(HDR);
        if (mipmaps) throw new NotSupportedException("The compatibility renderer cannot generate canvas backbuffer mipmaps.");
        var renderer = _renderer.DangerousGetHandle(); var target = new RenderHandle(SDL.CreateTexture(renderer, BitConverter.IsLittleEndian ? SDL.PixelFormat.ABGR8888 : SDL.PixelFormat.RGBA8888, SDL.TextureAccess.Target, size.X, size.Y), SDL.DestroyTexture, _renderer, _textureMemory, checked((long)size.X * size.Y * 4));
        try
        {
            Check(SDL.SetTextureBlendMode(target.DangerousGetHandle(), SDL.BlendMode.None), "set framebuffer copy blending"); Check(SDL.SetRenderTarget(renderer, target.DangerousGetHandle()), "initialize canvas target"); Check(SDL.SetRenderClipRect(renderer, 0), "clear initial target clipping"); Check(SDL.SetRenderDrawColorFloat(renderer, clear.R, clear.G, clear.B, clear.A), "set initial target color"); Check(SDL.RenderClear(renderer), "clear initial canvas target"); return target;
        }
        catch { target.Dispose(); throw; }
        finally { Check(SDL.SetRenderTarget(renderer, 0), "restore initialization target"); }
    }

    private static SDL.BlendMode CanvasBlend(BlendMode blend)
    {
        if (blend == BlendMode.Mix) return SDL.BlendMode.Blend;
        if (blend == BlendMode.PremultAlpha) return SDL.BlendMode.BlendPremultiplied;
        var srcColor = blend == BlendMode.Mul ? SDL.BlendFactor.DstColor :
            blend == BlendMode.PremultAlpha ? SDL.BlendFactor.One : SDL.BlendFactor.SrcAlpha;
        var dstColor = blend == BlendMode.Mul ? SDL.BlendFactor.Zero :
            blend == BlendMode.PremultAlpha ? SDL.BlendFactor.OneMinusSrcAlpha : SDL.BlendFactor.One;
        var srcAlpha = blend == BlendMode.Mul ? SDL.BlendFactor.DstAlpha :
            blend == BlendMode.PremultAlpha ? SDL.BlendFactor.One : SDL.BlendFactor.SrcAlpha;
        var dstAlpha = blend == BlendMode.Mul ? SDL.BlendFactor.Zero :
            blend == BlendMode.PremultAlpha ? SDL.BlendFactor.OneMinusSrcAlpha : SDL.BlendFactor.One;
        var operation = blend == BlendMode.Sub ? SDL.BlendOperation.RevSubtract : SDL.BlendOperation.Add;
        return SDL.ComposeCustomBlendMode(srcColor, dstColor, operation, srcAlpha, dstAlpha, operation);
    }

    internal ulong ExportNativeTexture(Resource resource)
    {
        if (resource is ServerTexture { NativeTexture: { } imported })
        {
            ValidateImportedTexture(imported);
            return unchecked((ulong)(nuint)imported.Native);
        }
        var (property, pointer) = Driver switch
        {
            "direct3d11" => (SDL.Props.TextureD3D11TexturePointer, true),
            "direct3d12" => (SDL.Props.TextureD3D12TexturePointer, true),
            "opengl" => (SDL.Props.TextureOpenGLTextureNumber, false),
            "opengles2" => (SDL.Props.TextureOpenGLES2TextureNumber, false),
            "vulkan" => (SDL.Props.TextureVulkanTextureNumber, false),
            _ => throw new NotSupportedException("This compatibility driver has no native texture handle export."),
        };
        nint handle;
        if (resource is ViewportTexture view)
        {
            var viewport = view.Bound;
            var target = viewport is null ? null : FindTarget(viewport);
            var size = view.GetSize();
            if (target is not { HasFrame: true } || size.X == 0 || size.Y == 0) return 0;
            handle = target.Current.DangerousGetHandle();
        }
        else
        {
            if (resource is not Texture texture || texture is TextureRD or DrawableTexture)
                throw new NotSupportedException("This texture role requires the GPU renderer.");
            var pixels = texture.CapturePixels();
            if (pixels is null) return 0;
            PrepareTexture(texture, pixels);
            handle = _textures[texture].Handle.DangerousGetHandle();
        }

        var properties = SDL.GetTextureProperties(handle);
        var native = pointer
            ? unchecked((ulong)(nuint)SDL.GetPointerProperty(properties, property, 0))
            : unchecked((ulong)SDL.GetNumberProperty(properties, property, 0));
        if (native == 0) throw new NotSupportedException("SDL did not expose a native object for this texture allocation.");
        if (resource is Texture source && source is not ViewportTexture)
        {
            var upload = _textures[source];
            if (!upload.Exported)
            {
                upload.Exported = true;
                _textures[source] = upload;
            }
        }
        return native;
    }

    private unsafe void PrepareTexture(Texture texture, TexturePixels? prepared = null)
    {
        var pixels = prepared ?? texture.CapturePixels() ?? RenderingTextureRegistry.PlaceholderPixels;
        if (pixels.PixelType != 0) throw new NotSupportedException("Compatibility cannot sample integer texture values; use GPU rendering.");
        _textures.TryGetValue(texture, out var previous);
        if (ReferenceEquals(previous.Pixels, pixels) && previous.Revision == pixels.Revision) return;
        var replacement = previous.Handle is null || !ReferenceEquals(previous.Pixels.Allocation, pixels.Allocation);
        var handle = previous.Handle;
        if (replacement)
        {
            var format = pixels.Upload.Format == Image.Format.Rgba8
                ? (BitConverter.IsLittleEndian ? SDL.PixelFormat.ABGR8888 : SDL.PixelFormat.RGBA8888) : SDL.PixelFormat.RGBA128Float;
            if (format == SDL.PixelFormat.RGBA128Float)
            {
                var formats = (SDL.PixelFormat*)SDL.GetPointerProperty(SDL.GetRendererProperties(_renderer.DangerousGetHandle()), SDL.Props.RendererTextureFormatsPointer, 0);
                if (formats is null) throw new NotSupportedException("The compatibility driver does not report high-precision texture support.");
                while (*formats != 0 && *formats != format) formats++;
                if (*formats == 0) throw new NotSupportedException("This compatibility driver cannot retain HDR texture precision; use GPU rendering.");
            }
            handle = new RenderHandle(SDL.CreateTexture(_renderer.DangerousGetHandle(), format, SDL.TextureAccess.Static,
                pixels.Upload.Width, pixels.Upload.Height), SDL.DestroyTexture, _renderer, _textureMemory, checked((long)pixels.Upload.Width * pixels.Upload.Height * pixels.BytesPerPixel));
        }
        try
        {
            Check(SDL.SetTextureBlendMode(handle!.DangerousGetHandle(), SDL.BlendMode.Blend), "set texture blending");
            fixed (byte* data = pixels.Upload.Data)
                Check(SDL.UpdateTexture(handle.DangerousGetHandle(), 0, (nint)data, checked(pixels.Upload.Width * pixels.BytesPerPixel)), "upload texture pixels");
        }
        catch { if (replacement) handle!.Dispose(); throw; }
        if (replacement) previous.Handle?.Dispose();
        _textures[texture] = (handle, pixels, pixels.Revision, previous.Exported);
    }

    internal override Image Readback(CanvasRenderTarget output, bool backBuffer = false, bool requireFrame = true)
    {
        if (requireFrame && !output.HasFrame) throw new InvalidOperationException("No canvas frame has completed.");
        return ReadbackTexture(backBuffer ? output.BackBuffer ?? throw new InvalidOperationException("No screen backbuffer is available.") : output.Current);
    }

    internal Image ReadbackTexture(RenderHandle target)
    {
        var renderer = _renderer.DangerousGetHandle();
        Check(SDL.SetRenderTarget(renderer, target.DangerousGetHandle()), "bind readback target");
        try { return ReadCurrentPixels(renderer); }
        finally { Check(SDL.SetRenderTarget(renderer, 0), "restore readback target"); }
    }

    internal Image ReadImportedTexture(nint texture, Vector2i size)
    {
        // SDL owns the Direct3D 12 resource state. Sample 1:1 with blending disabled
        // to preserve straight alpha without introducing an external resource barrier.
        var renderer = _renderer.DangerousGetHandle();
        var previous = SDL.GetRenderTarget(renderer);
        Check(SDL.GetTextureBlendMode(texture, out var blend), "read imported texture blending");
        Check(SDL.GetTextureScaleMode(texture, out var scale), "read imported texture filtering");
        using var target = new RenderHandle(SDL.CreateTexture(renderer, SDL.PixelFormat.ABGR8888,
            SDL.TextureAccess.Target, size.X, size.Y), SDL.DestroyTexture, _renderer);
        try
        {
            Check(SDL.SetTextureBlendMode(texture, SDL.BlendMode.None), "disable imported texture blending");
            Check(SDL.SetTextureScaleMode(texture, SDL.ScaleMode.Nearest), "select exact imported texture samples");
            Check(SDL.SetRenderTarget(renderer, target.DangerousGetHandle()), "bind imported texture readback target");
            Check(SDL.RenderTexture(renderer, texture, 0, 0), "copy imported texture to readback target");
            return ReadCurrentPixels(renderer);
        }
        finally
        {
            var restored = SDL.SetRenderTarget(renderer, previous);
            restored &= SDL.SetTextureBlendMode(texture, blend);
            restored &= SDL.SetTextureScaleMode(texture, scale);
            Check(restored, "restore imported texture readback state");
        }
    }

    private static Image ReadCurrentPixels(nint renderer)
    {
        using var surface = new RenderHandle(SDL.RenderReadPixels(renderer, null), SDL.DestroySurface);
        using var rgba = new RenderHandle(SDL.ConvertSurface(surface.DangerousGetHandle(),
            BitConverter.IsLittleEndian ? SDL.PixelFormat.ABGR8888 : SDL.PixelFormat.RGBA8888), SDL.DestroySurface);
        var data = Marshal.PtrToStructure<SDL.Surface>(rgba.DangerousGetHandle());
        var pixels = new byte[checked(data.Width * data.Height * 4)];
        for (var y = 0; y < data.Height; y++) Marshal.Copy(data.Pixels + y * data.Pitch, pixels, y * data.Width * 4, data.Width * 4);
        return Image.CreateFromData(data.Width, data.Height, false, Image.Format.Rgba8, pixels);
    }

    protected override unsafe void ImportPixels(RenderHandle target, Image pixels)
    {
        fixed (byte* data = pixels.GetData())
            Check(SDL.UpdateTexture(target.DangerousGetHandle(), 0, (nint)data, checked(pixels.Width * 4)), "seed canvas history");
    }

    public override void Dispose()
    {
        _graphics = default;
        foreach (var texture in _textures.Values) texture.Handle.Dispose();
        _textures.Clear(); _usedTextures.Clear(); ReleaseTargets();
        try { _lineCoverage?.Dispose(); _lineComposite?.Dispose(); ReleaseLineGL(); } finally { _renderer.Dispose(); }
    }
}

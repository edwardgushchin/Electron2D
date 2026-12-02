using System.Buffers.Binary;
using Electron2D;
using static Electron2D.RenderingDevice;

internal static class DepthReadbackChecks
{
    private const TextureUsageBits Attachment = TextureUsageBits.DepthStencilAttachment;

    internal static void Run(string driver)
    {
        ProjectSettings.Set(ProjectSettings.RenderingMethod, "gpu");
        ProjectSettings.Set(ProjectSettings.RenderingFallback, false);
        using var window = new Window { Size = new(64, 64) };
        var completed = false;
        window.Ready += _ =>
        {
            Check(RenderingServer.GetCurrentRenderingDriverName() == driver, "Required GPU driver: " + driver);
            var renderer = RenderingServer.GetRenderingDevice()!;
            using var device = renderer.CreateLocalDevice();
            using var view = new RDTextureView();
            VerifyArray(device, view, DataFormat.D32SFLOAT, 69, TextureUsageBits.CPURead);
            VerifyArray(device, view, DataFormat.D32SFLOAT, 64, TextureUsageBits.CanCopyFrom | TextureUsageBits.Sampling);
            VerifyMipsAndGuards(device, view, DataFormat.D32SFLOAT, driver == "direct3d12");

            if (driver == "direct3d12")
            {
                VerifyArray(device, view, DataFormat.D16UNORM, 131, TextureUsageBits.CPURead);
                VerifyArray(device, view, DataFormat.D16UNORM, 128, TextureUsageBits.CanCopyFrom | TextureUsageBits.Sampling);
                VerifyMipsAndGuards(device, view, DataFormat.D16UNORM, true);
                VerifyArray(device, view, DataFormat.X8D24UNORMPACK32, 129, TextureUsageBits.CPURead);
                VerifyArray(device, view, DataFormat.X8D24UNORMPACK32, 128, TextureUsageBits.CanCopyFrom | TextureUsageBits.Sampling);
                VerifyMipsAndGuards(device, view, DataFormat.X8D24UNORMPACK32, true);
                VerifyBC3(device, view, DataFormat.BC3UNORMBLOCK);
                VerifyBC3(device, view, DataFormat.BC3SRGBBLOCK);
                Console.WriteLine("direct3d12: D16UNORM exact 131/128-wide rows, array layers, three mips, readback overloads, usage and refusal guards, and BC3 UNORM/sRGB regression passed.");
                Console.WriteLine("direct3d12: X8D24UNORMPACK32 exact words and zero high bytes, 129/128-wide rows, array layers, three mips, all readback overloads and refusal guards passed.");
            }

            using var cancelled = renderer.CreateLocalDevice();
            using var format = new RDTextureFormat { Format = DataFormat.D32SFLOAT, UsageBits = Attachment | TextureUsageBits.CPURead };
            var texture = cancelled.TextureCreate(format, view);
            var invoked = false;
            cancelled.TextureGetDataAsync(texture, 0, _ => invoked = true);
            cancelled.Submit();
            cancelled.Dispose();
            Check(!invoked, "Disposal cancels submitted callbacks.");
            completed = true;
            window.Tree!.Quit();
        };
        Check(Engine.Run(window) == 0 && completed, "GPU consumer completed.");
        Console.WriteLine($"{driver}: D32SFLOAT array layers, 69/64-wide rows, three mips, all readback overloads, guards, FIFO, retirement and cancellation passed.");
    }

    private static void VerifyArray(RenderingDevice device, RDTextureView view, DataFormat depthFormat, uint width, TextureUsageBits roles)
    {
        const uint height = 5;
        using var format = new RDTextureFormat
        {
            Format = depthFormat,
            Width = width,
            Height = height,
            TextureType = TextureType.TextureArray,
            ArrayLayers = 2,
            UsageBits = Attachment | roles
        };
        Check(device.TextureIsFormatSupportedForUsage(depthFormat, format.UsageBits), $"Readable {depthFormat} format.");
        var texture = device.TextureCreate(format, view);
        var firstLayer = device.FramebufferCreate([texture]);
        var bothLayers = device.FramebufferCreate([texture], viewCount: 2);
        Clear(device, firstLayer, 0.3125f);
        var expected = Encoded(depthFormat, width * height, 0.3125f, 0x5000);
        var zero = Encoded(depthFormat, width * height, 0);
        Equal(device.TextureGetData(texture, 0), expected, "First layer contains the clear.");
        var destination = new byte[expected.Length];
        device.TextureGetData(texture, 1, destination.AsSpan());
        Equal(destination, zero, "Second layer retains its initial depth.");
        Reject<ArgumentOutOfRangeException>(() => device.TextureGetData(texture, 2));
        Reject<ArgumentOutOfRangeException>(() => device.TextureGetDataAsync(texture, 2, _ => { }));
        Reject<ArgumentException>(() => device.TextureGetDataAsync(texture, 0, destination.AsMemory(1), () => { }));

        var callbacks = 0;
        device.TextureGetDataAsync(texture, 0, bytes =>
        {
            Check(!device.TextureIsValid(texture) && ++callbacks == 1, "First request completes after RID retirement.");
            Equal(bytes, expected, "Queued read preserves the pre-clear depth.");
        });
        Clear(device, bothLayers, 0.6875f);
        Clear(device, firstLayer, 0.8125f);
        device.TextureGetDataAsync(texture, 1, destination.AsMemory(), () =>
        {
            Check(++callbacks == 2, "Memory callback follows the array callback.");
            Equal(destination, Encoded(depthFormat, width * height, 0.6875f, 0xAFFF), "Queued Memory read selects the cleared second layer.");
        });
        Check(callbacks == 0, "Readback delivery is deferred.");
        device.FreeRID(texture);
        Reject<ArgumentException>(() => device.TextureGetData(texture, 0));
        device.Submit();
        device.Sync();
        Check(callbacks == 2, "Both requests survive RID retirement.");
    }

    private static void VerifyMipsAndGuards(RenderingDevice device, RDTextureView view, DataFormat depthFormat, bool d3d12)
    {
        using var format = new RDTextureFormat
        {
            Format = depthFormat,
            Width = 7,
            Height = 5,
            MIPMaps = 3,
            UsageBits = Attachment | TextureUsageBits.CPURead
        };
        var mips = device.TextureCreate(format, view);
        var expected = Encoded(depthFormat, 7 * 5 + 3 * 2 + 1, 0);
        Equal(device.TextureGetData(mips, 0), expected, "Mip chain contains no row or mip padding.");
        byte[]? mipSnapshot = null;
        device.TextureGetDataAsync(mips, 0, bytes => mipSnapshot = bytes);
        device.Submit();
        device.Sync();
        Equal(mipSnapshot ?? [], expected, "Queued mip chain uses the same packed layout.");

        format.UsageBits = Attachment;
        var unreadable = device.TextureCreate(format, view);
        Reject<InvalidOperationException>(() => device.TextureGetData(unreadable, 0));
        Reject<InvalidOperationException>(() => device.TextureGetDataAsync(unreadable, 0, _ => { }));
        if (!d3d12)
            return;

        format.UsageBits = Attachment | TextureUsageBits.CPURead;
        format.Format = DataFormat.D32SFLOATS8UINT;
        Check(!device.TextureIsFormatSupportedForUsage(format.Format, format.UsageBits), "Depth/stencil readback remains unsupported.");
        Reject<NotSupportedException>(() => device.TextureCreate(format, view));
        format.Format = DataFormat.D24UNORMS8UINT;
        Check(!device.TextureIsFormatSupportedForUsage(format.Format, format.UsageBits), "The packed depth/stencil format does not expose depth-only readback.");
        Reject<NotSupportedException>(() => device.TextureCreate(format, view));
        format.Format = depthFormat;
        format.MIPMaps = 1;
        Reject<NotSupportedException>(() => device.TextureCreate(format, view, [Encoded(depthFormat, 7 * 5, 0.5f, 0x8000)]));
        format.UsageBits |= TextureUsageBits.CanUpdate;
        Check(!device.TextureIsFormatSupportedForUsage(format.Format, format.UsageBits), "Readback does not enable upload.");
        Reject<NotSupportedException>(() => device.TextureCreate(format, view));
        format.UsageBits = Attachment | TextureUsageBits.CanCopyFrom | TextureUsageBits.CanCopyTo;
        Check(!device.TextureIsFormatSupportedForUsage(format.Format, format.UsageBits), "Readback does not enable depth copy destinations.");
        Reject<NotSupportedException>(() => device.TextureCreate(format, view));
        format.UsageBits = Attachment | TextureUsageBits.CPURead;
        format.Samples = TextureSamples.Samples4;
        Reject<NotSupportedException>(() => device.TextureCreate(format, view));
        format.UsageBits = Attachment | TextureUsageBits.CanCopyFrom;
        Reject<NotSupportedException>(() => device.TextureCreate(format, view));
    }

    private static void VerifyBC3(RenderingDevice device, RDTextureView view, DataFormat blockFormat)
    {
        using var format = new RDTextureFormat
        {
            Format = blockFormat,
            Width = 69,
            Height = 9,
            MIPMaps = 3,
            UsageBits = TextureUsageBits.CPURead | TextureUsageBits.CanUpdate
        };
        var expected = new byte[(18 * 3 + 9 + 5) * 16];
        for (var offset = 0; offset < expected.Length; offset++)
            expected[offset] = (byte)(offset * 17);

        var texture = device.TextureCreate(format, view, [expected]);
        Equal(device.TextureGetData(texture, 0), expected, $"Packed {blockFormat} mip chain.");
        byte[]? snapshot = null;
        device.TextureGetDataAsync(texture, 0, bytes => snapshot = bytes);
        device.Submit();
        device.Sync();
        Equal(snapshot ?? [], expected, $"Queued {blockFormat} mip chain.");
    }

    private static void Clear(RenderingDevice device, RID framebuffer, float value)
    {
        device.DrawListBegin(framebuffer, DrawFlags.ClearDepth, clearDepthValue: value);
        device.DrawListEnd();
    }

    private static byte[] Encoded(DataFormat format, uint pixels, float value, ushort word = 0)
    {
        if (format == DataFormat.D16UNORM)
        {
            var words = new byte[pixels * sizeof(ushort)];
            for (var offset = 0; offset < words.Length; offset += sizeof(ushort))
                BinaryPrimitives.WriteUInt16LittleEndian(words.AsSpan(offset), word);

            return words;
        }

        var bytes = new byte[pixels * sizeof(float)];
        if (format == DataFormat.X8D24UNORMPACK32)
        {
            var depthWord = value switch
            {
                0f => 0u,
                0.3125f => 0x00500000u,
                0.6875f => 0x00afffffu,
                0.5f => 0x00800000u,
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };
            for (var offset = 0; offset < bytes.Length; offset += sizeof(uint))
            {
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset), depthWord);
            }
            return bytes;
        }

        for (var offset = 0; offset < bytes.Length; offset += sizeof(float))
        {
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(offset), value);
        }
        return bytes;
    }

    private static void Equal(byte[] actual, byte[] expected, string message) =>
        Check(actual.AsSpan().SequenceEqual(expected), message);

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Reject<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}

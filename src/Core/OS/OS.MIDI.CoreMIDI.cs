using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Electron2D;

public sealed partial class OS
{
    private sealed partial class MIDIInputOwner
    {
        private sealed unsafe partial class CoreMIDIInputSession : CallbackInputSession
        {
            private const int MIDI1 = 1;
            private const int UnknownEndpoint = -10834;
            private const int UnknownProperty = -10835;
            private const int ObjectNotFound = -10842;
            private const int NotPermitted = -10844;

            private static readonly ConcurrentDictionary<nint, (CoreMIDIInputSession Session, int Device)> Callbacks = new();
            private static long _lastToken;
            private static ReadOnlySpan<byte> UMPWordCounts => [1, 1, 1, 2, 2, 4, 1, 1, 2, 2, 2, 3, 3, 4, 4, 4];

            private readonly List<(uint Endpoint, nint Token)> _sources = [];
            private uint _client;
            private uint _port;
            private string? _inputFailure;

            internal static CoreMIDIInputSession Open()
            {
                var session = new CoreMIDIInputSession();
                var name = Native.CreateString("Electron2D MIDI input");
                if (name == 0)
                    throw new IOException("Could not create the CoreMIDI input client name.");

                try
                {
                    Check(Native.MIDIClientCreate(name, 0, 0, out session._client), "create the client");
                    Check(Native.MIDIInputPortCreateWithProtocol(session._client, name, MIDI1, out session._port, Native.ReceiveBlock), "create the input port");

                    var count = Native.MIDIGetNumberOfSources();
                    if (count != 0)
                        session.Messages.EnsureCapacity(QueueCapacity);
                    for (nuint index = 0; index < count; index++)
                    {
                        var endpoint = Native.MIDIGetSource(index);
                        if (endpoint == 0)
                            throw new IOException("A CoreMIDI source disappeared while opening MIDI inputs.");
                        if (IsOffline(endpoint))
                            continue;

                        var device = session.Names.Count;
                        session.Names.Add(GetName(endpoint));
                        // The opaque refCon can outlive a connection without ever addressing a later session.
                        var token = checked((nint)Interlocked.Increment(ref _lastToken));
                        session._sources.Add((endpoint, token));
                        if (!Callbacks.TryAdd(token, (session, device)))
                            throw new InvalidOperationException("CoreMIDI callback token already in use.");
                        Check(Native.MIDIPortConnectSource(session._port, endpoint, token), "connect a source");
                    }

                    session.ValidateSources();
                    return session;
                }
                catch (Exception error)
                {
                    try
                    {
                        session.Close();
                    }
                    catch (IOException cleanup)
                    {
                        throw new AggregateException(error, cleanup);
                    }
                    throw;
                }
                finally
                {
                    Native.CFRelease(name);
                }
            }

            internal override void ValidateSources()
            {
                foreach (var source in _sources)
                {
                    if (IsOffline(source.Endpoint))
                        throw new IOException("A CoreMIDI source disconnected; reset note state and reopen inputs.");
                }
            }

            internal override InputEventMIDI? Read(out bool available)
            {
                (int Device, uint Packed) entry;
                lock (QueueGate)
                {
                    if (_inputFailure is { } reason)
                        throw new IOException($"CoreMIDI input failed because {reason}; reset note state and reopen inputs.");
                    available = Messages.TryDequeue(out entry);
                }
                return available ? Decode(entry.Device, entry.Packed, "CoreMIDI") : null;
            }

            internal override void Close()
            {
                RetireQueue();
                foreach (var source in _sources)
                    Callbacks.TryRemove(source.Token, out _);
                _sources.Clear();

                // Disposing the port disconnects all of its sources, including partial acquisition.
                var port = _port;
                var client = _client;
                _port = 0;
                _client = 0;
                var portResult = port == 0 ? 0 : Native.MIDIPortDispose(port);
                var clientResult = client == 0 ? 0 : Native.MIDIClientDispose(client);
                if (portResult != 0 || clientResult != 0)
                    throw new IOException($"Could not close CoreMIDI input (port OSStatus {portResult}, client OSStatus {clientResult}).");
            }

            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void Receive(nint block, uint* list, nint token)
            {
                if (!Callbacks.TryGetValue(token, out var target))
                    return;

                var session = target.Session;
                lock (session.QueueGate)
                {
                    if (session.Closed || session._inputFailure is not null)
                        return;
                    if (list[0] != MIDI1)
                    {
                        session._inputFailure = "the input port supplied an unexpected protocol";
                        return;
                    }

                    var packet = list + 2; // MIDIEventList starts with the protocol and packet count.
                    for (uint index = 0; index < list[1]; index++)
                    {
                        var count = packet[2]; // MIDIEventPacket starts with a 64-bit timestamp.
                        var words = packet + 3;
                        for (uint wordIndex = 0; wordIndex < count;)
                        {
                            var word = words[wordIndex];
                            var type = word >> 28;
                            var length = UMPWordCounts[(int)type];
                            if (length > count - wordIndex)
                            {
                                session._inputFailure = "a source supplied an incomplete Universal MIDI Packet";
                                return;
                            }

                            if (type is 1 or 2)
                            {
                                if (session.Messages.Count == QueueCapacity)
                                {
                                    session._inputFailure = "the input queue overflowed";
                                    return;
                                }

                                // System and MIDI 1 Channel Voice UMPs hold status, data 1 and data 2 in that order.
                                var packed = ((word >> 16) & 0xff) | (word & 0xff00) | ((word & 0xff) << 16);
                                session.Messages.Enqueue((target.Device, packed));
                            }
                            wordIndex += length;
                        }
                        packet = words + count;
                    }
                }
            }

            private static bool IsOffline(uint endpoint)
            {
                var status = Native.MIDIObjectGetIntegerProperty(endpoint, Native.OfflineProperty, out var offline);
                if (status is UnknownEndpoint or ObjectNotFound)
                    return true;
                if (status == UnknownProperty)
                    return false; // Virtual endpoints need not expose the driver-owned offline property.
                Check(status, "query the source state");
                return offline != 0;
            }

            private static string GetName(uint endpoint)
            {
                var status = Native.MIDIObjectGetStringProperty(endpoint, Native.DisplayNameProperty, out var name);
                if (status == UnknownProperty)
                    status = Native.MIDIObjectGetStringProperty(endpoint, Native.NameProperty, out name);
                Check(status, "query the source name");
                try
                {
                    return string.Create(checked((int)Native.CFStringGetLength(name)), name, static (target, value) =>
                    {
                        fixed (char* characters = target)
                            Native.CFStringGetCharacters(value, new CFRange(0, target.Length), characters);
                    });
                }
                finally
                {
                    Native.CFRelease(name);
                }
            }

            private static void Check(int status, string operation)
            {
                if (status == NotPermitted)
                    throw new UnauthorizedAccessException($"CoreMIDI denied permission to {operation} (OSStatus {status}).");
                if (status != 0)
                    throw new IOException($"Could not {operation} for CoreMIDI input (OSStatus {status}).");
            }

            [StructLayout(LayoutKind.Sequential)]
            private readonly struct CFRange(nint location, nint length)
            {
                internal readonly nint Location = location;
                internal readonly nint Length = length;
            }

            private static partial class Native
            {
                private const string CoreMIDI = "/System/Library/Frameworks/CoreMIDI.framework/CoreMIDI";
                private const string Foundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
                private const string SystemLibrary = "/usr/lib/libSystem.B.dylib";
                private const int BlockIsGlobal = 1 << 28;

                private static readonly Lazy<nint> Framework = new(() => NativeLibrary.Load(CoreMIDI, typeof(OS).Assembly, null));
                private static readonly Lazy<nint> DisplayName = new(() => ReadProperty("kMIDIPropertyDisplayName"));
                private static readonly Lazy<nint> Name = new(() => ReadProperty("kMIDIPropertyName"));
                private static readonly Lazy<nint> Offline = new(() => ReadProperty("kMIDIPropertyOffline"));
                private static readonly Lazy<nint> Block = new(CreateReceiveBlock);

                internal static nint DisplayNameProperty => DisplayName.Value;
                internal static nint NameProperty => Name.Value;
                internal static nint OfflineProperty => Offline.Value;
                internal static nint ReceiveBlock => Block.Value;

                private static nint ReadProperty(string name) =>
                    Marshal.ReadIntPtr(NativeLibrary.GetExport(Framework.Value, name));

                private static nint CreateReceiveBlock()
                {
                    var system = NativeLibrary.Load(SystemLibrary);
                    var blockClass = NativeLibrary.GetExport(system, "_NSConcreteGlobalBlock");
                    // A capture-free global block has process lifetime. Source identity is in the CoreMIDI refCon.
                    var descriptor = (BlockDescriptor*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(Native), sizeof(BlockDescriptor));
                    *descriptor = new BlockDescriptor { Size = (nuint)sizeof(BlockLiteral) };
                    var block = (BlockLiteral*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(Native), sizeof(BlockLiteral));
                    *block = new BlockLiteral
                    {
                        Class = blockClass,
                        Flags = BlockIsGlobal,
                        Invoke = &Receive,
                        Descriptor = descriptor,
                    };
                    return (nint)block;
                }

                [StructLayout(LayoutKind.Sequential)]
                private struct BlockDescriptor
                {
                    internal nuint Reserved;
                    internal nuint Size;
                }

                [StructLayout(LayoutKind.Sequential)]
                private struct BlockLiteral
                {
                    internal nint Class;
                    internal int Flags;
                    internal int Reserved;
                    internal delegate* unmanaged[Cdecl]<nint, uint*, nint, void> Invoke;
                    internal BlockDescriptor* Descriptor;
                }

                internal static nint CreateString(string value)
                {
                    fixed (char* characters = value)
                        return CFStringCreateWithCharacters(0, characters, value.Length);
                }

                [LibraryImport(CoreMIDI)] internal static partial int MIDIClientCreate(nint name, nint notify, nint context, out uint client);
                [LibraryImport(CoreMIDI)] internal static partial int MIDIInputPortCreateWithProtocol(uint client, nint name, int protocol, out uint port, nint receive);
                [LibraryImport(CoreMIDI)] internal static partial int MIDIPortConnectSource(uint port, uint source, nint context);
                [LibraryImport(CoreMIDI)] internal static partial int MIDIPortDispose(uint port);
                [LibraryImport(CoreMIDI)] internal static partial int MIDIClientDispose(uint client);
                [LibraryImport(CoreMIDI)] internal static partial nuint MIDIGetNumberOfSources();
                [LibraryImport(CoreMIDI)] internal static partial uint MIDIGetSource(nuint index);
                [LibraryImport(CoreMIDI)] internal static partial int MIDIObjectGetIntegerProperty(uint endpoint, nint property, out int value);
                [LibraryImport(CoreMIDI)] internal static partial int MIDIObjectGetStringProperty(uint endpoint, nint property, out nint value);
                [LibraryImport(Foundation)] private static partial nint CFStringCreateWithCharacters(nint allocator, char* characters, nint length);
                [LibraryImport(Foundation)] internal static partial nint CFStringGetLength(nint value);
                [LibraryImport(Foundation)] internal static partial void CFStringGetCharacters(nint value, CFRange range, char* characters);
                [LibraryImport(Foundation)] internal static partial void CFRelease(nint value);
            }
        }
    }
}

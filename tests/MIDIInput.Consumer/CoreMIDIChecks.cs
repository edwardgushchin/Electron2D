using System.Diagnostics;
using System.Runtime.InteropServices;
using Electron2D;

internal static partial class MIDIInputTests
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void SetRefusal(int step);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint GetOwnership();

    internal static void CoreMIDIRefusal(string fixturePath)
    {
        var library = NativeLibrary.Load(fixturePath);
        try
        {
            var refuse = Marshal.GetDelegateForFunctionPointer<SetRefusal>(NativeLibrary.GetExport(library, "e2d_midi_refuse"));
            var ownership = Marshal.GetDelegateForFunctionPointer<GetOwnership>(NativeLibrary.GetExport(library, "e2d_midi_ownership"));
            var connectionAttempts = Marshal.GetDelegateForFunctionPointer<GetOwnership>(NativeLibrary.GetExport(library, "e2d_midi_connection_attempts"));

            refuse(1);
            Reject<UnauthorizedAccessException>(OS.OpenMIDIInputs);
            Check(ownership() == 0, "Permission refusal leaves no client or port.");
            refuse(2);
            Reject<IOException>(OS.OpenMIDIInputs);
            Check(ownership() == 0, "Port creation refusal releases the acquired client.");
            refuse(3);
            ExpectSecondConnectionRefusal(connectionAttempts);
            Check(connectionAttempts() == 2 && ownership() == 0 && OS.GetConnectedMIDIInputs().Length == 0,
                "Second connection refusal releases the acquired port, client and first connection.");

            refuse(0);
            OS.OpenMIDIInputs();
            OS.OpenMIDIInputs();
            Check(ownership() == 11 && OS.GetConnectedMIDIInputs().SequenceEqual(["Fixture A", "Fixture B"]),
                "Retry owns exactly one client and port with two connections.");
            OS.CloseMIDIInputs();
            OS.CloseMIDIInputs();
            Check(ownership() == 0, "Repeated close releases both handles.");
        }
        finally
        {
            OS.CloseMIDIInputs();
            NativeLibrary.Free(library);
        }
        Console.WriteLine($"MIDI CoreMIDI refusal PASS {_checks}");
    }

    private static void ExpectSecondConnectionRefusal(GetOwnership connectionAttempts)
    {
        try
        {
            OS.OpenMIDIInputs();
        }
        catch (IOException error) when (error.Message.Contains("OSStatus -10834", StringComparison.Ordinal))
        {
            return;
        }
        throw new InvalidOperationException($"Expected second CoreMIDI connection to fail. Fixture connection attempts: {connectionAttempts()}.");
    }

    internal static void CoreMIDIVirtual(string fixturePath)
    {
        using var fixture = new CoreMIDISource(System.IO.Path.GetFullPath(fixturePath));
        var label = $"E2D MIDI {Environment.ProcessId}";
        var firstName = $"{label} A";
        var secondName = $"{label} B Ω";
        var first = fixture.Create(firstName);
        var second = fixture.Create(secondName);

        OS.CloseMIDIInputs();
        Check(OS.GetConnectedMIDIInputs().Length == 0, "Closed session has no names.");
        OS.OpenMIDIInputs();
        OS.OpenMIDIInputs();
        var names = OS.GetConnectedMIDIInputs();
        var a = Array.IndexOf(names, firstName);
        var b = Array.IndexOf(names, secondName);
        Check(a >= 0 && b >= 0 && a != b, "Two system sources expose distinct Device indices and their full names.");
        names[a] = "changed";
        Check(OS.GetConnectedMIDIInputs()[a] == firstName, "An active session returns a copy of the names.");

        using var root = new Node();
        var probe = new Probe { InputEnabled = true, UnhandledInputEnabled = true, ProcessEnabled = true };
        root.AddChild(probe);
        using var tree = new SceneTree(root);
        var ownerThread = Environment.CurrentManagedThreadId;
        probe.Callback = () => Check(Environment.CurrentManagedThreadId == ownerThread, "MIDI callback ran on the MainLoop owner.");
        Engine.Start(tree);
        try
        {
            fixture.Send(first, 0x209f007f, 0x209f3c00, 0x208f7f01, 0x20af3b7e, 0x20bf7f01, 0x20cf7f00,
                0x20df7f00, 0x20ef0000, 0x20ef7f7f, 0x10f80000);
            PumpUntil(() => probe.Events.Count >= 10, () => Engine.AdvanceFrame(1d / 60));
            Check(probe.Events.Count == 10 && probe.Unhandled == 10 && probe.ProcessEventCount == 10,
                "Frame entry delivers the batch before the process callback and sends each event to both input lanes.");
            var events = probe.Events;
            Check(events.All(value => value.Device == a), "The entire first batch has the same source index.");
            Check(events[0].Message == MIDIMessage.NoteOn && events[0].Channel == 15 &&
                events[0].Pitch == 0 && events[0].Velocity == 127, "Note, channel and velocity boundaries are preserved.");
            Check(events[1].Message == MIDIMessage.NoteOn && events[1].Pitch == 60 && events[1].Velocity == 0,
                "Zero velocity retains the original note-on status.");
            Check(events[2].Message == MIDIMessage.NoteOff && events[2].Pitch == 127 && events[2].Velocity == 1 &&
                events[3].Message == MIDIMessage.Aftertouch && events[3].Pitch == 59 && events[3].Pressure == 126,
                "Release and polyphonic pressure have the expected fields.");
            Check(events[4].Message == MIDIMessage.ControlChange && events[4].ControllerNumber == 127 && events[4].ControllerValue == 1 &&
                events[5].Message == MIDIMessage.ProgramChange && events[5].Instrument == 127 &&
                events[6].Message == MIDIMessage.ChannelPressure && events[6].Pressure == 127,
                "Controller, program and channel pressure use their dedicated fields.");
            Check(events[7].Message == MIDIMessage.PitchBend && events[7].Pitch == 0 &&
                events[8].Message == MIDIMessage.PitchBend && events[8].Pitch == 16383 &&
                events[9].Message == MIDIMessage.TimingClock && events[9].Channel == 0,
                "Both pitch bend boundaries and a system status survive conversion.");
            Clear(probe);

            fixture.Send(second, 0x20914064, 0x20814010);
            var reopenCount = 0;
            probe.Callback = () =>
            {
                Check(Environment.CurrentManagedThreadId == ownerThread, "Flush dispatch ran on the MainLoop owner.");
                if (reopenCount++ != 0)
                    return;
                OS.CloseMIDIInputs();
                OS.CloseMIDIInputs();
                Check(OS.GetConnectedMIDIInputs().Length == 0, "Closing twice from an input callback retires the session.");
                OS.OpenMIDIInputs();
                OS.OpenMIDIInputs();
            };
            PumpUntil(() => probe.Events.Count > 0, Input.FlushBufferedEvents);
            Check(probe.Events.Count == 1 && probe.Events[0].Device == b && probe.Events[0].Channel == 1 &&
                probe.Events[0].Pitch == 64 && probe.Events[0].Velocity == 100, "The second source maps to its own index.");
            Clear(probe);
            probe.Callback = null;
            fixture.Send(first, 0x20904755);
            PumpUntil(() => probe.Events.Count > 0, Input.FlushBufferedEvents);
            Check(probe.Events.Count == 1 && probe.Events[0].Pitch == 71 && probe.Events[0].Velocity == 85,
                "Closing and reopening inside a callback discards the rest of the old batch.");
            Clear(probe);

            fixture.Remove(second);
            var disconnected = false;
            PumpUntil(() => disconnected, () =>
            {
                try
                {
                    Input.FlushBufferedEvents();
                }
                catch (IOException)
                {
                    disconnected = true;
                }
            });
            Reject<IOException>(() => OS.GetConnectedMIDIInputs());
            OS.OpenMIDIInputs();
            names = OS.GetConnectedMIDIInputs();
            a = Array.IndexOf(names, firstName);
            Check(a >= 0 && !names.Contains(secondName), "A fresh snapshot contains only the remaining test source.");
            fixture.Send(first, 0x20904856);
            PumpUntil(() => probe.Events.Count > 0, Input.FlushBufferedEvents);
            Check(probe.Events.Count == 1 && probe.Events[0].Device == a && probe.Events[0].Pitch == 72,
                "The remaining source delivers using its new session index.");
        }
        finally
        {
            Engine.Stop();
            Clear(probe);
            OS.CloseMIDIInputs();
        }
        Check(OS.GetConnectedMIDIInputs().Length == 0, "Shutdown and a repeated close leave no session.");
        Console.WriteLine($"MIDI CoreMIDI virtual PASS {_checks}");
    }

    private static void PumpUntil(Func<bool> ready, Action pump)
    {
        var timer = Stopwatch.StartNew();
        while (!ready())
        {
            pump();
            if (timer.Elapsed > TimeSpan.FromSeconds(5))
                throw new TimeoutException("CoreMIDI did not reach the expected state.");
            if (!ready())
                Thread.Sleep(1);
        }
    }

    private sealed class CoreMIDISource : IDisposable
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CreateClient(out uint client);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CreateSource(uint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string label, out uint source);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SendWords(uint source, [In] uint[] words, uint count);

        private const string CoreMIDI = "/System/Library/Frameworks/CoreMIDI.framework/CoreMIDI";
        private readonly nint _library;
        private readonly uint _client;
        private readonly CreateSource _create;
        private readonly SendWords _send;

        internal CoreMIDISource(string path)
        {
            _library = NativeLibrary.Load(path);
            try
            {
                _create = GetExport<CreateSource>("e2d_midi_source");
                _send = GetExport<SendWords>("e2d_midi_send");
                RequireSuccess(GetExport<CreateClient>("e2d_midi_client")(out _client), "create test client");
            }
            catch
            {
                NativeLibrary.Free(_library);
                throw;
            }
        }

        internal uint Create(string name)
        {
            RequireSuccess(_create(_client, name, out var source), "create virtual source");
            return source;
        }

        internal void Send(uint source, params uint[] words) =>
            RequireSuccess(_send(source, words, (uint)words.Length), "publish MIDI 1 events");

        internal void Remove(uint source) => RequireSuccess(MIDIEndpointDispose(source), "remove virtual source");

        public void Dispose()
        {
            try
            {
                RequireSuccess(MIDIClientDispose(_client), "dispose test client and remaining endpoints");
            }
            finally
            {
                NativeLibrary.Free(_library);
            }
        }

        private T GetExport<T>(string name) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_library, name));

        private static void RequireSuccess(int status, string operation)
        {
            if (status != 0)
                throw new IOException($"Could not {operation}. OSStatus {status}.");
        }

        [DllImport(CoreMIDI)]
        private static extern int MIDIEndpointDispose(uint source);
        [DllImport(CoreMIDI)]
        private static extern int MIDIClientDispose(uint client);
    }
}

using Android.App;
using Android.Content;
using Android.OS;
using Android.Runtime;
using Android.Util;
using Electron2D;

namespace HostPlatformAndroid;

[Instrumentation(Name = "org.electron2d.hostplatform.SandboxProbe", TargetPackage = "org.electron2d.hostplatform")]
public sealed class SandboxProbe(nint handle, JniHandleOwnership ownership) : Instrumentation(handle, ownership)
{
    public override void OnCreate(Bundle? arguments)
    {
        base.OnCreate(arguments);
        Start();
    }

    public override void OnStart()
    {
        base.OnStart();
        using var results = new Bundle();
        try
        {
            var context = TargetContext ?? throw new InvalidOperationException("No target context.");
            var applicationUid = context.ApplicationInfo?.Uid ?? throw new InvalidOperationException("No application UID.");
            SandboxCheck.Run(applicationUid, isolated: false);

            using var connection = new ProbeConnection();
            using var intent = new Intent(context, typeof(IsolatedSandboxService));
            if (!context.BindService(intent, connection, Bind.AutoCreate))
            {
                throw new InvalidOperationException("Could not bind the isolated service.");
            }

            try
            {
                connection.Bound.Task.WaitAsync(TimeSpan.FromSeconds(20)).GetAwaiter().GetResult();
            }
            finally
            {
                context.UnbindService(connection);
            }

            results.PutString("sandbox", "PASS");
            Finish(Result.Ok, results);
        }
        catch (Exception error)
        {
            results.PutString("sandbox", error.ToString());
            Finish(Result.Canceled, results);
        }
    }

    private sealed class ProbeConnection : Java.Lang.Object, IServiceConnection
    {
        internal TaskCompletionSource Bound { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void OnServiceConnected(ComponentName? name, IBinder? service)
        {
            if (service is not null)
            {
                Bound.TrySetResult();
            }
        }

        public void OnServiceDisconnected(ComponentName? name)
        {
            Bound.TrySetException(new InvalidOperationException("The isolated service disconnected."));
        }
    }
}

[Service(Name = "org.electron2d.hostplatform.IsolatedSandboxService", Exported = false, IsolatedProcess = true)]
public sealed class IsolatedSandboxService : Service
{
    public override IBinder? OnBind(Intent? intent)
    {
        try
        {
            var applicationUid = ApplicationInfo?.Uid ?? throw new InvalidOperationException("No application UID.");
            SandboxCheck.Run(applicationUid, isolated: true);
            return new Binder();
        }
        catch (Exception error)
        {
            Log.Error(SandboxCheck.Tag, error.ToString());
            return null;
        }
    }
}

internal static class SandboxCheck
{
    internal const string Tag = "Electron2DSandbox";

    internal static void Run(int applicationUid, bool isolated)
    {
        var kernelUid = File.ReadLines("/proc/self/status")
            .Single(line => line.StartsWith("Uid:", StringComparison.Ordinal))
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[1];
        var uidMatchesPackage = kernelUid == applicationUid.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (uidMatchesPackage == isolated)
        {
            throw new InvalidOperationException($"Unexpected kernel UID {kernelUid} for package UID {applicationUid}.");
        }

        var api = (int)Build.VERSION.SdkInt;
        var expected = api >= (isolated ? 28 : 24) ? "true" : "unsupported";
        if (DisplayServer.IsAvailable)
        {
            throw new InvalidOperationException("DisplayServer was already initialized.");
        }

        string actual;
        try
        {
            actual = OS.IsSandboxed() ? "true" : "false";
        }
        catch (PlatformNotSupportedException)
        {
            actual = "unsupported";
        }

        if (actual != expected || DisplayServer.IsAvailable)
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}. Display available: {DisplayServer.IsAvailable}.");
        }

        Log.Info(Tag, $"PASS api={api} isolated={isolated} pid={Android.OS.Process.MyPid()} kernelUid={kernelUid} packageUid={applicationUid} result={actual}");
    }
}

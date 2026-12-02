using System.Reflection;
using System.Runtime.Loader;

internal sealed class MIDIFixtureHost(string fixturePath, string consumerPath, bool coreMIDI) : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver = new(consumerPath);

    internal static void Run(string fixturePath, bool coreMIDI)
    {
        var consumerPath = typeof(MIDIFixtureHost).Assembly.Location;
        var fixture = Path.GetFullPath(fixturePath);
        var context = new MIDIFixtureHost(fixture, consumerPath, coreMIDI);
        var consumer = context.LoadFromAssemblyPath(consumerPath);
        var profile = coreMIDI ? "coremidi-refusal-child" : "winmm-fixture-child";
        consumer.EntryPoint!.Invoke(null, [new[] { profile, fixture }]);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        var isFixture = coreMIDI
            ? unmanagedDllName == "/System/Library/Frameworks/CoreMIDI.framework/CoreMIDI"
            : unmanagedDllName is "winmm.dll" or "cfgmgr32.dll";
        return isFixture ? LoadUnmanagedDllFromPath(fixturePath) : 0;
    }
}

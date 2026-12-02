using Android.App;
using Android.Content.PM;
using Android.Util;
using Electron2D;
using Electron2D.Platform.Android;
using System.Runtime.InteropServices;

namespace Electron2DAndroidTests;

[Activity(Name = "org.electron2d.tests.MainActivity")]
internal sealed class MainActivity : SDLActivity
{
    protected override string[] GetLibraries() => ["SDL3"];

    private void CheckScreenDPI()
    {
        using var display = DisplayServer.Open("Android screen density", new(64, 64));
        var expected = (int)(Resources?.Configuration?.DensityDpi ?? 0);
        var explicitScreen = DisplayServer.ScreenGetDPI(0);
        var mainWindow = DisplayServer.ScreenGetDPI(DisplayServer.ScreenOfMainWindow);
        var defaultScreen = DisplayServer.ScreenGetDPI();
        var invalid = DisplayServer.ScreenGetDPI(int.MaxValue);
        var result = $"Screen DPI: Android configuration={expected}, index 0={explicitScreen}, " +
            $"main window={mainWindow}, default={defaultScreen}, invalid={invalid}";
        Log.Info("Electron2DTests", result);
        if (expected <= 0 || explicitScreen != expected || mainWindow != expected ||
            defaultScreen != expected || invalid != 96)
        {
            throw new InvalidOperationException(result);
        }
    }

    protected override void Main()
    {
        var run = Intent?.GetStringExtra("run") ?? "manual";
        try
        {
            using var activity = PackageManager!.GetActivityInfo(ComponentName!, PackageInfoFlags.MetaData)!;
            // AssetsPaths is the sign bit even on Android versions before its public SDK constant.
            if ((int)activity.ConfigChanges >= 0)
                throw new InvalidOperationException("The installed SDL activity must handle resource overlay changes without recreation.");
            using var launcher = PackageManager!.GetLaunchIntentForPackage(PackageName!);
            if (!activity.Exported || launcher?.Component?.ClassName != ComponentName!.ClassName)
                throw new InvalidOperationException("The installed SDL activity must be an exported launcher entry point.");
            var expected = Intent?.GetStringExtra("rid") switch
            {
                "android-arm" => Architecture.Arm,
                "android-arm64" => Architecture.Arm64,
                "android-x86" => Architecture.X86,
                "android-x64" => Architecture.X64,
                null => RuntimeInformation.ProcessArchitecture,
                _ => throw new ArgumentException("Unknown test RID.")
            };
            if (RuntimeInformation.ProcessArchitecture != expected)
                throw new InvalidOperationException("The app did not execute the requested runtime architecture.");
            if (Intent?.GetBooleanExtra("screen-dpi-only", false) == true)
            {
                CheckScreenDPI();
                Log.Info("Electron2DTests", $"RESULT {run} PASS");
                return;
            }
            var sdk = (int)Android.OS.Build.VERSION.SdkInt;
            var build = Android.OS.Build.VERSION.Incremental;
            var release = OperatingSystem.IsAndroidVersionAtLeast(30)
                ? Android.OS.Build.VERSION.ReleaseOrCodename : Android.OS.Build.VERSION.Release;
            var version = string.IsNullOrEmpty(build) ? $"{sdk}" : $"{sdk}.{build}";
            if (Electron2D.OS.GetModelName() != Android.OS.Build.Model ||
                (Electron2D.OS.GetDistributionName() == "Android" && Electron2D.OS.GetVersion() != version) ||
                Electron2D.OS.GetVersionAlias() != $"{release} (SDK {sdk} build {build})")
                throw new InvalidOperationException("Engine OS identity disagrees with Android Build metadata.");
            var expectUnavailableStorage = Intent?.GetBooleanExtra("unavailable-storage", false) == true;
            var expectExcludedVolume = Intent?.GetBooleanExtra("excluded-volume", false) == true;
            DriveChecks.Run(this, expectUnavailableStorage, expectExcludedVolume);
            SystemDirectoryChecks.Run(this, expectUnavailableStorage);
            if (Intent?.GetBooleanExtra("drive-menu", false) == true)
            {
                DriveMenuChecks.Run(this, run);
            }
            if (expectUnavailableStorage || Intent?.GetBooleanExtra("storage-only", false) == true)
            {
                Log.Info("Electron2DTests", $"RESULT {run} PASS");
                return;
            }
            CheckScreenDPI();
            Log.Info("Electron2DTests", "CHECK managed contracts");
            ContractChecks.Run(message => Log.Info("Electron2DTests", message));
            Log.Info("Electron2DTests", "CHECK native font precision");
            var latin = FontTestFixtures.OpenSans; var arabic = FontTestFixtures.Arabic;
            Log.Info("Electron2DTests", "CHECK native font fixtures ready");
            NativeFontPrecisionTests.Run(latin, arabic, message => Log.Info("Electron2DTests", message));
            // Match the desktop headless PCM profile; emulator hardware output is a separate gate.
            SDL3.SDL.SetHint("SDL_AUDIODRIVER", "dummy");
            Log.Info("Electron2DTests", "CHECK native TLS/audio lifecycle");
            NativeChecks.Run();
            Log.Info("Electron2DTests", $"RESULT {run} PASS");
        }
        catch (Exception error)
        {
            Log.Error("Electron2DTests", $"RESULT {run} FAIL {error}");
        }
        finally { RunOnUiThread(Finish); }
    }
}

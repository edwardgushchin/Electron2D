#if ANDROID
using AndroidProcess = Android.OS.Process;

namespace Electron2D;

public sealed partial class OS
{
    private static bool IsAndroidSandboxed()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(24))
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33) && AndroidProcess.IsSdkSandbox)
            {
                return true;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(28) && AndroidProcess.IsIsolated)
            {
                return true;
            }

            var uid = AndroidProcess.MyUid();
            if (AndroidProcess.IsApplicationUid(uid))
            {
                return true;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(29) &&
                uid is AndroidProcess.RootUid or AndroidProcess.ShellUid)
            {
                return false;
            }
        }

        throw new PlatformNotSupportedException("Android cannot confirm the application sandbox profile of the current process.");
    }
}
#endif

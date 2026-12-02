using IOPath = System.IO.Path;

namespace Electron2D;

internal static class BrowserUserFileSystem
{
    internal const string Root = "/electron2d-user";
    private const string ReadyPath = "/.electron2d-userfs-ready";

    internal static bool IsPersistent(string path) =>
        (IOPath.TrimEndingDirectorySeparator(path) == Root || path.StartsWith(Root + "/", StringComparison.Ordinal)) &&
        System.IO.File.Exists(ReadyPath);
}

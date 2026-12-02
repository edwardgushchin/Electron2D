using Electron2D;
using IOPath = System.IO.Path;
using UserFile = Electron2D.FileAccess;

internal static class BrowserUserFileChecks
{
    private const string UserPath = "user://test-slot/save.txt";
    private const string OrdinaryPath = "/electron2d-ordinary-path-check.txt";

    internal static void Run(string phase, string value)
    {
        switch (phase)
        {
            case "write":
                RequirePersistence(true);
                WriteUserFile(value);
                CheckOrdinaryFile(value);
                break;
            case "read-update":
                RequireValue(UserPath, value);
                RequirePersistence(true);
                if (UserFile.FileExists(OrdinaryPath))
                {
                    throw new InvalidOperationException("An ordinary Web path persisted across tabs.");
                }
                WriteUserFile(value + "-changed");
                break;
            case "denied":
                RequirePersistence(false);
                WriteUserFile("temporary-" + value);
                RequireValue(UserPath, "temporary-" + value);
                CheckOrdinaryFile(value);
                break;
            case "read-updated":
                RequireValue(UserPath, value + "-changed");
                RequirePersistence(true);
                break;
            default:
                throw new InvalidOperationException($"Unexpected browser file test phase '{phase}'.");
        }
    }

    private static void WriteUserFile(string value)
    {
        Directory.CreateDirectory(IOPath.GetDirectoryName(ProjectSettings.GlobalizePath(UserPath))!);
        using var file = UserFile.Open(UserPath, FileAccessModeFlags.Write);
        file.WriteString(value);
    }

    private static void CheckOrdinaryFile(string value)
    {
        using (var file = UserFile.Open(OrdinaryPath, FileAccessModeFlags.Write))
        {
            file.WriteString(value);
        }
        RequireValue(OrdinaryPath, value);
    }

    private static void RequireValue(string path, string expected)
    {
        // A missing file throws on this first read and fails the browser phase.
        var actual = UserFile.GetFileAsString(path);
        if (actual != expected)
        {
            throw new InvalidOperationException($"First read of {path}: expected '{expected}', got '{actual}'.");
        }

        Console.WriteLine($"First read of {path}: '{actual}'.");
    }

    private static void RequirePersistence(bool expected)
    {
        var actual = OS.IsUserFSPersistent();
        if (actual != expected)
        {
            throw new InvalidOperationException($"Expected OS.IsUserFSPersistent() == {expected}, got {actual}.");
        }
    }
}

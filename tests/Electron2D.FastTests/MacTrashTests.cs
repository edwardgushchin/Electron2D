using Electron2D;
using IOPath = System.IO.Path;

internal static class MacTrashTests
{
    internal static void Run()
    {
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException("This test requires the macOS desktop trash service.");

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var trash = IOPath.Combine(home, ".Trash");
        // Keep fixtures on the home volume so their destination is the user's system Trash.
        var prefix = $"electron2d-trash-{Guid.NewGuid():N}-";
        var project = Directory.CreateDirectory(IOPath.Combine(home, prefix + "project")).FullName;
        try
        {
            var user = Directory.CreateDirectory(IOPath.Combine(project, "user")).FullName;
            ProjectSettings.ConfigurePaths(project, user);

            var fileName = prefix + "file %23 café.txt";
            var file = IOPath.Combine(project, fileName);
            File.WriteAllText(file, "file payload");
            OS.MoveToTrash(file);
            Check(!File.Exists(file), "File remains at the source path.");
            var trashedFile = IOPath.Combine(trash, fileName);
            Check(File.ReadAllText(trashedFile) == "file payload", "File payload differs in Trash.");
            File.Move(trashedFile, file);
            Check(File.ReadAllText(file) == "file payload", "Restored file payload differs.");
            Console.WriteLine("Physical file restored from system Trash with its content.");

            var directoryName = prefix + "directory";
            var directory = Directory.CreateDirectory(IOPath.Combine(project, directoryName)).FullName;
            File.WriteAllText(IOPath.Combine(directory, "child"), "directory payload");
            OS.MoveToTrash("res://" + directoryName);
            Check(!Directory.Exists(directory), "Directory remains at the source path.");
            var trashedDirectory = IOPath.Combine(trash, directoryName);
            Check(File.ReadAllText(IOPath.Combine(trashedDirectory, "child")) == "directory payload", "Directory payload differs in Trash.");
            Directory.Move(trashedDirectory, directory);
            Check(File.ReadAllText(IOPath.Combine(directory, "child")) == "directory payload", "Restored directory payload differs.");
            Console.WriteLine("Populated res:// directory restored from system Trash.");

            var linkName = prefix + "link";
            var link = IOPath.Combine(user, linkName);
            Directory.CreateSymbolicLink(link, directory);
            OS.MoveToTrash("user://" + linkName + "/");
            Check(new DirectoryInfo(link).LinkTarget is null, "Symbolic link remains at the source path.");
            Check(File.ReadAllText(IOPath.Combine(directory, "child")) == "directory payload", "Symbolic link target was changed.");
            var trashedLink = IOPath.Combine(trash, linkName);
            Check(new DirectoryInfo(trashedLink).LinkTarget == directory, "Trash entry is not the original symbolic link.");
            Directory.Move(trashedLink, link);
            Check(new DirectoryInfo(link).LinkTarget == directory, "Restored symbolic link target differs.");
            Console.WriteLine("user:// directory symlink restored and target preserved.");

            var absent = IOPath.Combine(project, prefix + "absent");
            var danglingName = prefix + "dangling-link";
            var dangling = IOPath.Combine(project, danglingName);
            File.CreateSymbolicLink(dangling, absent);
            OS.MoveToTrash(dangling);
            Check(new FileInfo(dangling).LinkTarget is null, "Dangling link remains at the source path.");
            var trashedDangling = IOPath.Combine(trash, danglingName);
            Check(new FileInfo(trashedDangling).LinkTarget == absent, "Trash entry is not the original dangling link.");
            File.Move(trashedDangling, dangling);
            Check(new FileInfo(dangling).LinkTarget == absent, "Restored dangling link target differs.");
            Console.WriteLine("Dangling symlink restored from system Trash.");

            Reject<IOException>(() => OS.MoveToTrash(absent));
            Check(!File.Exists(absent) && !File.Exists(IOPath.Combine(trash, IOPath.GetFileName(absent))), "The absent entry was created.");

            var restricted = Directory.CreateDirectory(IOPath.Combine(project, "restricted")).FullName;
            var protectedName = prefix + "protected";
            var protectedFile = IOPath.Combine(restricted, protectedName);
            File.WriteAllText(protectedFile, "retained");
            var originalMode = File.GetUnixFileMode(restricted);
            File.SetUnixFileMode(restricted, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                Reject<IOException>(() => OS.MoveToTrash(protectedFile));
                Check(File.ReadAllText(protectedFile) == "retained", "The refused file was changed.");
                Check(!File.Exists(IOPath.Combine(trash, protectedName)), "A refused file appeared in Trash.");
            }
            finally
            {
                File.SetUnixFileMode(restricted, originalMode);
            }

            Reject<ArgumentNullException>(() => OS.MoveToTrash(null!));
            Reject<ArgumentException>(() => OS.MoveToTrash(""));
            Reject<ArgumentException>(() => OS.MoveToTrash("invalid\0suffix"));
            Console.WriteLine("Missing path, permission refusal and invalid arguments returned typed errors.");
        }
        finally
        {
            Directory.Delete(project, recursive: true);
        }
    }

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

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}

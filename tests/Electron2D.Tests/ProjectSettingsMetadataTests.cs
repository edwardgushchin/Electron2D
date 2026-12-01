using Electron2D;
using Path = System.IO.Path;

internal static class ProjectSettingsMetadataTests
{
    internal static void Run()
    {
        var root = Directory.CreateTempSubdirectory("e2d-metadata-");
        try
        {
            var user = Path.Combine(root.FullName, "user");
            VerifyPropertyHints(root.FullName, user);
            VerifyStaticPropertyHints(root.FullName, user);
            using var registry = new ProjectSettingsRegistry(root.FullName, user);
            var a = new ProjectSetting<int>("audit/a", 1);
            var b = new ProjectSetting<int>("audit/b", 2);
            registry.Register(b);
            registry.Register(a);
            registry.Save();
            registry.FlushChanges();
            var version = registry.Version;
            var notifications = 0;
            registry.PropertyListChanged += sender =>
            {
                Check(ReferenceEquals(sender, registry), "Exact metadata sender.");
                notifications++;
                registry.SetOrder(a, registry.GetOrder(a)); // Reentry with the committed value terminates.
            };
            registry.SetOrder(a, int.MinValue);
            registry.SetOrder(b, int.MinValue);
            registry.SetAsBasic(a, true);
            registry.SetAsInternal(a, true);
            registry.SetRestartIfChanged(a, true);
            Check(notifications == 5 && registry.Version == version && !registry.FlushChanges(),
                "Metadata changes notify tooling without value version or notification changes.");
            registry.SetOrder(a, int.MinValue);
            registry.SetAsBasic(a, true);
            registry.SetAsInternal(a, true);
            registry.SetRestartIfChanged(a, true);
            Check(notifications == 5 && registry.IsBasic(a) && registry.IsInternal(a) && registry.IsRestartRequired(a),
                "Repeated metadata values are silent.");
            var names = registry.GetSettingNames();
            Check(names.Take(2).SequenceEqual([a.Name, b.Name]) &&
                  !registry.GetSettingNames(false).Contains(a.Name) &&
                  registry.GetPropertyList().All(p => p.Name != a.Name), "Ordinal ties and internal discovery filtering.");
            registry.SetAsInternal(a, false);
            var descriptor = registry.GetPropertyList().OfType<PropertyDescriptor<ProjectSettingsRegistry, int>>()
                .Single(p => p.Name == a.Name);
            registry.SetAsBasic(a, false);
            registry.SetRestartIfChanged(a, false);
            Check(!registry.IsBasic(a) && !registry.IsRestartRequired(a), "Flags can be cleared.");
            using (var independent = new ProjectSettingsRegistry(root.FullName, user))
            {
                independent.Register(a);
                Check(independent.GetOrder(a) != int.MinValue && !independent.IsBasic(a) &&
                      !independent.IsRestartRequired(a), "Metadata is registry-local.");
            }
            foreach (var definition in new[] { new ProjectSetting<int>(a.Name, 1), new ProjectSetting<int>("audit/missing", 1) })
            {
                Action[] operations = [() => registry.GetOrder(definition), () => registry.SetOrder(definition, 0),
                    () => registry.SetAsBasic(definition, true), () => registry.SetAsInternal(definition, true),
                    () => registry.SetRestartIfChanged(definition, true)];
                foreach (var operation in operations)
                    if (definition.Name == a.Name) Reject<InvalidOperationException>(operation);
                    else Reject<KeyNotFoundException>(operation);
            }
            Reject<ArgumentNullException>(() => registry.GetOrder<int>(null!));
            Reject<ArgumentNullException>(() => registry.SetOrder<int>(null!, 0));
            Reject<ArgumentNullException>(() => registry.SetAsBasic<int>(null!, true));
            Reject<ArgumentNullException>(() => registry.SetAsInternal<int>(null!, true));
            Reject<ArgumentNullException>(() => registry.SetRestartIfChanged<int>(null!, true));
            Action<ElectronObject> fail = _ => throw new ApplicationException("metadata listener");
            registry.PropertyListChanged += fail;
            Reject<ApplicationException>(() => registry.SetOrder(a, -99));
            registry.PropertyListChanged -= fail;
            Check(registry.GetOrder(a) == -99, "Listener failure preserves committed metadata.");
            registry.SetOrder(a, int.MinValue);

            using (var unknown = new ConfigFile())
            {
                unknown.SetValue(new ConfigKey<string>("unknown", "entry"), "preserve");
                unknown.Save(Path.Combine(root.FullName, "unknown.cfg"));
            }
            registry.LoadCustom("res://unknown.cfg");
            registry.Set(a, 7);
            registry.SetFeatureOverride(a, "second", 9);
            registry.SetFeatureOverride(a, "first", 10);
            registry.Set(b, 8);
            registry.SetInitialValue(b, 8);
            registry.SetFeatureOverride(b, "second", 8);
            registry.Save();
            var original = File.ReadAllBytes(registry.ProjectFilePath);
            registry.Save();
            Check(original.SequenceEqual(File.ReadAllBytes(registry.ProjectFilePath)), "Repeated save is byte deterministic.");
            using (var saved = new ConfigFile())
            {
                saved.Load(registry.ProjectFilePath);
                Check(saved.GetSectionKeys("audit").SequenceEqual(["a", "a.second", "a.first", "b.second"]) &&
                      saved.GetValue(new ConfigKey<string>("unknown", "entry")) == "preserve",
                    "Save preserves override precedence and unknown entries while omitting current initial values.");
            }
            foreach (var path in new[] { "res://copy.cfg", "user://copy.cfg", Path.Combine(root.FullName, "physical.cfg") })
            {
                if (path.StartsWith("user://", StringComparison.Ordinal)) Directory.CreateDirectory(registry.UserDataRoot);
                registry.SaveCustom(path);
                using var loaded = new ProjectSettingsRegistry(root.FullName, user);
                loaded.Register(a);
                loaded.Register(b);
                loaded.LoadCustom(registry.GlobalizePath(path));
                Check(loaded.Get(a) == 7 && loaded.Get(b) == 2 &&
                      loaded.GetWithOverride(a, ["first", "second"]) == 9,
                    "Custom round-trip uses receiver defaults and stored override precedence.");
            }
            Check(registry.GetChangedSettings().Contains(a.Name), "Save leaves the pending notification intact.");
            registry.Set(a, 11);
            if (OperatingSystem.IsWindows())
            {
                using var locked = new FileStream(registry.ProjectFilePath, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read);
                try
                {
                    registry.Save();
                    throw new InvalidOperationException("A locked destination must reject replacement.");
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
                Check(original.SequenceEqual(File.ReadAllBytes(registry.ProjectFilePath)), "Failed replacement preserves previous bytes.");
            }
            Reject<InvalidOperationException>(() => registry.ConfigurePaths(root.FullName));
            Check(registry.Get(a) == 11 && registry.GetChangedSettings().Contains(a.Name) &&
                  !Directory.EnumerateFiles(root.FullName, ".*.tmp").Any(), "Failure preserves live state and removes temporary files.");
            Reject<DirectoryNotFoundException>(() => registry.SaveCustom("res://missing/file.cfg"));
            Reject<UnauthorizedAccessException>(() => registry.SaveCustom("res://../escape.cfg"));
            Reject<ArgumentNullException>(() => registry.SaveCustom(null!));
            Reject<ArgumentException>(() => registry.SaveCustom(""));
            registry.SaveCustom("res://copy.cfg");
            registry.ConfigurePaths(root.FullName); // Successful custom save clears dirty tracking.
            registry.Dispose();
            Reject<ObjectDisposedException>(() => registry.GetOrder(a));
            Reject<ObjectDisposedException>(() => registry.SetOrder(a, 0));
            Reject<ObjectDisposedException>(() => registry.SetAsBasic(a, true));
            Reject<ObjectDisposedException>(() => registry.SetAsInternal(a, true));
            Reject<ObjectDisposedException>(() => registry.SetRestartIfChanged(a, true));
            Reject<ObjectDisposedException>(registry.Save);
            Reject<ObjectDisposedException>(() => registry.SaveCustom("res://copy.cfg"));

            var global = new ProjectSetting<int>("audit/global_metadata", 1);
            ProjectSettings.Register(global);
            try
            {
                ProjectSettings.SetOrder(global, -1);
                ProjectSettings.SetAsBasic(global, true);
                ProjectSettings.SetAsInternal(global, true);
                ProjectSettings.SetRestartIfChanged(global, true);
                Check(ProjectSettings.GetOrder(global) == -1 && ProjectSettings.IsBasic(global) &&
                      ProjectSettings.IsInternal(global) && ProjectSettings.IsRestartRequired(global), "Static service delegates metadata.");
                ProjectSettings.SaveCustom(Path.Combine(root.FullName, "global.cfg"));
            }
            finally { ProjectSettings.Unregister(global); ProjectSettings.FlushChanges(); }
            Console.WriteLine("ProjectSettings metadata and atomic persistence checks passed.");
        }
        finally { root.Delete(recursive: true); }
    }

    private static void VerifyPropertyHints(string root, string user)
    {
        using var registry = new ProjectSettingsRegistry(root, user);
        using var independent = new ProjectSettingsRegistry(root, user);
        using var other = new ProjectSettingsRegistry(root, user);
        var setting = new ProjectSetting<int>("audit/hinted", 1);
        var foreign = new ProjectSetting<int>(setting.Name, 1);
        var missing = new ProjectSetting<int>("audit/not_registered", 1);
        registry.Register(setting);
        independent.Register(setting);
        other.Register(foreign);

        registry.Set(setting, 7);
        registry.SetFeatureOverride(setting, "first", 9);
        registry.SetFeatureOverride(setting, "second", 10);
        registry.Save();
        registry.FlushChanges();
        var projectFile = registry.ProjectFilePath;
        var original = File.ReadAllBytes(projectFile);
        var version = registry.Version;
        var before = GetDescriptor(registry, setting);
        var notifications = 0;
        var visible = true;
        var expectedHint = PropertyHint.Range;
        var expectedText = "0,5";
        registry.PropertyListChanged += sender =>
        {
            Check(ReferenceEquals(sender, registry), "Property hint changes notify the exact registry.");
            notifications++;
            if (visible)
            {
                var descriptor = GetDescriptor(registry, setting);
                Check(descriptor.Hint == expectedHint && descriptor.HintString == expectedText,
                    "A listener sees the committed hint pair.");
                registry.AddPropertyInfo(setting, descriptor.Hint, descriptor.HintString);
            }
            else
            {
                Check(registry.GetPropertyList().All(property => property.Name != setting.Name),
                    "Changing a hidden setting does not expose it.");
            }
        };

        registry.AddPropertyInfo(setting, expectedHint, expectedText);
        var first = GetDescriptor(registry, setting);
        Check(first.GetValue(registry) == 7 && first.TryGetRevertValue(registry, out var initial) && initial == 1,
            "The hinted descriptor keeps its typed value and revert access.");

        expectedText = " 0,3,1 ";
        registry.AddPropertyInfo(setting, expectedHint, expectedText);
        registry.AddPropertyInfo(setting, expectedHint, expectedText);
        Check(notifications == 2 && first.HintString == "0,5" &&
              before.Hint == PropertyHint.None && before.HintString == "",
            "Text-only changes notify once and existing descriptors keep their snapshots.");

        Reject<ArgumentOutOfRangeException>(() => registry.AddPropertyInfo(setting, (PropertyHint)(-1)));
        Reject<ArgumentOutOfRangeException>(() => registry.AddPropertyInfo(setting, PropertyHint.Max));
        Reject<ArgumentNullException>(() => registry.AddPropertyInfo(setting, PropertyHint.Range, null!));
        Reject<ArgumentNullException>(() => registry.AddPropertyInfo<int>(null!, PropertyHint.Range));
        Reject<InvalidOperationException>(() => registry.AddPropertyInfo(foreign, PropertyHint.Range, "0,5"));
        Reject<KeyNotFoundException>(() => registry.AddPropertyInfo(missing, PropertyHint.Range));
        var afterFailure = GetDescriptor(registry, setting);
        Check(notifications == 2 && afterFailure.Hint == expectedHint && afterFailure.HintString == expectedText,
            "Rejected hint changes preserve committed metadata and stay silent.");

        visible = false;
        registry.SetAsInternal(setting, true);
        expectedHint = PropertyHint.Enum;
        registry.AddPropertyInfo(setting, expectedHint, expectedText);
        registry.AddPropertyInfo(setting, expectedHint, expectedText);
        visible = true;
        registry.SetAsInternal(setting, false);
        Check(notifications == 5, "A hidden hint change notifies once and is visible after unhiding.");

        expectedHint = PropertyHint.None;
        expectedText = "";
        registry.AddPropertyInfo(setting, PropertyHint.None);
        Check(notifications == 6 && GetDescriptor(independent, setting).Hint == PropertyHint.None &&
              GetDescriptor(independent, setting).HintString == "",
            "Hints can be reset and are local to each registry.");
        Check(registry.Get(setting) == 7 && registry.GetWithOverride(setting, ["second", "first"]) == 9 &&
              registry.GetWithOverride(setting, ["second"]) == 10 &&
              registry.Version == version && registry.GetChangedSettings().Count == 0 && !registry.FlushChanges(),
            "Hints do not edit values, override priority, versions or value notifications.");

        expectedHint = PropertyHint.Range;
        expectedText = "0,3";
        registry.AddPropertyInfo(setting, expectedHint, expectedText);
        Check(GetDescriptor(independent, setting).Hint == PropertyHint.None,
            "An active hint does not appear in an independent registry with the same definition.");
        registry.Save();
        Check(File.ReadAllBytes(registry.ProjectFilePath).SequenceEqual(original),
            "Saving with an active hint preserves the exact ConfigFile bytes.");
        independent.Load();
        Check(independent.Get(setting) == 7 && independent.GetWithOverride(setting, ["first"]) == 9 &&
              GetDescriptor(independent, setting).Hint == PropertyHint.None,
            "Loading restores values and overrides without importing hints.");
        registry.Load();
        Check(GetDescriptor(registry, setting).HintString == expectedText,
            "Loading values into the same registry retains its in-memory hint.");
        registry.Dispose();
        Reject<ObjectDisposedException>(() => registry.AddPropertyInfo(setting, PropertyHint.Range));
        File.Delete(projectFile);
    }

    private static void VerifyStaticPropertyHints(string root, string user)
    {
        var setting = new ProjectSetting<int>("audit/global_hint", 1);
        using var independent = new ProjectSettingsRegistry(root, user);
        independent.Register(setting);
        ProjectSettings.Register(setting);
        try
        {
            var runtime = Engine.GetSingleton<ProjectSettingsRegistry>(nameof(ProjectSettings));
            ProjectSettings.AddPropertyInfo(setting, PropertyHint.Range, "0,5");
            Check(GetDescriptor(runtime, setting).Hint == PropertyHint.Range &&
                  GetDescriptor(runtime, setting).HintString == "0,5",
                "The static API supplies metadata to the retained registry descriptor.");
            ProjectSettings.AddPropertyInfo(setting, PropertyHint.Enum, "One:1,Two:2");
            var descriptor = GetDescriptor(runtime, setting);
            Check(descriptor.Hint == PropertyHint.Enum && descriptor.HintString == "One:1,Two:2" &&
                  GetDescriptor(independent, setting).Hint == PropertyHint.None,
                "The static API replaces hints in the runtime registry only.");
            ProjectSettings.Unregister(setting);
            ProjectSettings.Register(setting);
            Check(GetDescriptor(runtime, setting).Hint == PropertyHint.None,
                "A new registration starts without presentation metadata.");
        }
        finally
        {
            ProjectSettings.Unregister(setting);
            ProjectSettings.FlushChanges();
        }
    }

    private static PropertyDescriptor<ProjectSettingsRegistry, int> GetDescriptor(
        ProjectSettingsRegistry registry, ProjectSetting<int> setting) =>
        registry.GetPropertyList().OfType<PropertyDescriptor<ProjectSettingsRegistry, int>>()
            .Single(property => property.Name == setting.Name);

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}

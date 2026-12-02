using IOPath = System.IO.Path;
using System.Globalization;
using System.Runtime.InteropServices;
using static Electron2D.ProjectSettings;

namespace Electron2D;

/// <summary>Owns an independent typed project settings registry and its persistence state.</summary>
/// <remarks>Use ProjectSettings for the permanent runtime registry. Caller-created registries are disposable and independent.</remarks>
public partial class ProjectSettingsRegistry : ElectronObject
{

    private readonly object _gate = new();
    private readonly Dictionary<string, SettingEntry> _settings = new(StringComparer.Ordinal);
    private readonly HashSet<string> _changedSettings = new(StringComparer.Ordinal);
    private readonly HashSet<string> _dirtySettings = new(StringComparer.Ordinal);
    private readonly HashSet<string> _builtInFeatures = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _customFeatures = new(StringComparer.OrdinalIgnoreCase);
    private readonly bool _processWide;

    private ConfigFile _document = new();
    private string _projectRoot;
    private string _userDataRoot;
    private bool _automaticUserDataRoot;
    private ulong _version = 1;
    private HashSet<string>? _deliveringChanges;
    private bool _validatingDocument;
    private int _nextOrder;

    /// <summary>Initializes an isolated registry using a platform-appropriate user-data directory.</summary>
    /// <param name="projectRoot">An existing project directory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="projectRoot"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="projectRoot"/> is empty or invalid.</exception>
    /// <exception cref="DirectoryNotFoundException"><paramref name="projectRoot"/> does not exist.</exception>
    public ProjectSettingsRegistry(string projectRoot)
        : this(projectRoot, GetDefaultUserDataRoot(projectRoot), processWide: false, automaticUserDataRoot: true)
    {
    }

    /// <summary>Initializes an isolated registry with explicit project and user-data directories.</summary>
    /// <param name="projectRoot">An existing project directory.</param>
    /// <param name="userDataRoot">The user-writable data directory; it is not created automatically.</param>
    /// <exception cref="ArgumentNullException"><paramref name="projectRoot"/> or <paramref name="userDataRoot"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A path is empty or invalid, or both paths resolve to the same directory.</exception>
    /// <exception cref="DirectoryNotFoundException"><paramref name="projectRoot"/> does not exist.</exception>
    public ProjectSettingsRegistry(string projectRoot, string userDataRoot)
        : this(projectRoot, userDataRoot, processWide: false)
    {
    }

    internal ProjectSettingsRegistry(string projectRoot, string userDataRoot, bool processWide, bool automaticUserDataRoot = false)
    {
        (_projectRoot, _userDataRoot) = NormalizeRoots(projectRoot, userDataRoot);
        _processWide = processWide;
        _automaticUserDataRoot = automaticUserDataRoot;
        AddBuiltInFeatures(_builtInFeatures);
        RegisterInternal(WebPCompressionMethod, isBasic: false);
        RegisterInternal(WebPLosslessCompressionFactor, isBasic: false);
        RegisterInternal(BootSplashBackgroundColor, isBasic: true);
        RegisterInternal(BootSplashImage, isBasic: true);
        RegisterInternal(BootSplashMinimumDisplayTimeMSEC, isBasic: false);
        RegisterInternal(BootSplashShowImage, isBasic: true);
        RegisterInternal(BootSplashStretchMode, isBasic: true);
        RegisterInternal(BootSplashUseFilter, isBasic: true);
        RegisterInternal(ProjectSettingsOverride, isBasic: false);
        RegisterInternal(DisableProjectSettingsOverride, isBasic: false);
        RegisterInternal(UseCustomUserDir, isBasic: false);
        RegisterInternal(CustomUserDirName, isBasic: false);
        RegisterInternal(ApplicationName, isBasic: true);
        RegisterInternal(ApplicationIcon, isBasic: true);
        RegisterInternal(WindowsNativeIcon, isBasic: true);
        RegisterInternal(MainScene, isBasic: true);
        RegisterInternal(ViewportWidth, isBasic: true);
        RegisterInternal(ViewportHeight, isBasic: true);
        RegisterInternal(WindowWidthOverride, isBasic: false);
        RegisterInternal(WindowHeightOverride, isBasic: false);
        RegisterInternal(WindowStretchMode, isBasic: false);
        RegisterInternal(WindowInitialMode, isBasic: true);
        RegisterInternal(WindowInitialPositionType, isBasic: false);
        RegisterInternal(WindowInitialPosition, isBasic: false);
        RegisterInternal(WindowInitialScreen, isBasic: false);
        RegisterInternal(WindowResizable, isBasic: true);
        RegisterInternal(WindowBorderless, isBasic: true);
        RegisterInternal(WindowAlwaysOnTop, isBasic: false);
        RegisterInternal(WindowNoFocus, isBasic: false);
        RegisterInternal(WindowSharpCorners, isBasic: false);
        RegisterInternal(WindowMinimizeDisabled, isBasic: false);
        RegisterInternal(WindowMaximizeDisabled, isBasic: false);
        RegisterInternal(AllowPerPixelTransparency, isBasic: false);
        _settings[AllowPerPixelTransparency.Name].RestartIfChanged = true;
        RegisterInternal(WindowTransparent, isBasic: false);
        RegisterInternal(ViewportTransparentBackground, isBasic: false);
        RegisterInternal(WindowVSyncMode, isBasic: true);
        RegisterInternal(KeepScreenOn, isBasic: false);
        RegisterInternal(WindowStretchAspect, isBasic: false);
        RegisterInternal(WindowStretchScale, isBasic: false);
        RegisterInternal(WindowStretchScaleMode, isBasic: false);
        RegisterInternal(MainLoopType, isBasic: false);
        RegisterInternal(AutoAcceptQuit, isBasic: true);
        RegisterInternal(QuitOnGoBack, isBasic: true);
        RegisterInternal(EnableAltSpaceMenu, isBasic: false);
        RegisterInternal(DeltaSmoothing, isBasic: false);
        RegisterInternal(ProjectSettings.AccessibilitySupport, isBasic: false);
        RegisterInternal(AccessibilityDriver, isBasic: false);
        RegisterInternal(AccessibilityUpdatesPerSecond, isBasic: false);
        _settings[AccessibilityDriver.Name].RestartIfChanged = true;
        _settings[AccessibilityUpdatesPerSecond.Name].RestartIfChanged = true;
        RegisterInternal(LowProcessorMode, isBasic: false);
        RegisterInternal(LowProcessorModeSleepUsec, isBasic: false);
        RegisterInternal(MaxTimestampQueryElements, isBasic: false);
        RegisterInternal(VerboseSTDOUT, isBasic: false);
        RegisterInternal(DisableSTDOUT, isBasic: false);
        RegisterInternal(DisableSTDERR, isBasic: false);
        RegisterInternal(FlushSTDOUTOnPrint, isBasic: false);
        _settings[FlushSTDOUTOnPrint.Name].RestartIfChanged = true;
        RegisterInternal(PrintHeader, isBasic: false);
        RegisterInternal(MaxFPS, isBasic: false);
        RegisterInternal(FrameDelayMsec, isBasic: false);
        RegisterInternal(GZIPCompressionLevel, isBasic: false);
        RegisterInternal(ZLibCompressionLevel, isBasic: false);
        RegisterInternal(ZstandardCompressionLevel, isBasic: false);
        RegisterInternal(ZstandardLongDistanceMatching, isBasic: false);
        RegisterInternal(ZstandardWindowLogSize, isBasic: false);
        RegisterInternal(PrintFPS, isBasic: false);
        RegisterInternal(PrintGPUProfile, isBasic: false);
        RegisterInternal(DebugRedrawColor, isBasic: false);
        RegisterInternal(DebugRedrawTime, isBasic: false);
        RegisterInternal(ApplicationVersion, isBasic: true);
        RegisterInternal(GUIThemeCustom, isBasic: true);
        RegisterInternal(GUIThemeCustomFont, isBasic: true);
        RegisterInternal(AudioDriverEnableInput, isBasic: true);
        RegisterInternal(AudioGeneralTextToSpeech, isBasic: true);
        _settings[AudioGeneralTextToSpeech.Name].RestartIfChanged = true;
        RegisterInternal(AudioGeneralDefaultPlaybackType, isBasic: true);
        RegisterInternal(AudioGeneral2DPanningStrength, isBasic: false);
        RegisterInternal(AudioBusesChannelDisableThresholdDB, isBasic: false);
        RegisterInternal(AudioBusesChannelDisableTime, isBasic: false);
        RegisterInternal(AudioBusesDefaultBusLayout, isBasic: true);
        RegisterInternal(NodeNameNumberSeparator, isBasic: false);
        RegisterInternal(AudioVideoDelayCompensationMSEC, isBasic: false);
        RegisterInternal(MovieWriterFPS, isBasic: false);
        RegisterInternal(MovieWriterFile, isBasic: false);
        RegisterInternal(MovieWriterDisableVSync, isBasic: false);
        RegisterInternal(MovieWriterMixRate, isBasic: false);
        RegisterInternal(MovieWriterSpeakerMode, isBasic: false);
        RegisterInternal(MovieWriterVideoQuality, isBasic: false);
        RegisterInternal(MovieWriterAudioBitDepth, isBasic: false);
        RegisterInternal(MovieWriterOGVAudioQuality, isBasic: false);
        RegisterInternal(MovieWriterOGVEncodingSpeed, isBasic: false);
        RegisterInternal(MovieWriterOGVKeyframeInterval, isBasic: false);
        RegisterInternal(PhysicsTicksPerSecond, isBasic: true);
        RegisterInternal(Physics2DEngine, isBasic: true);
        RegisterInternal(Physics2DAllowCPUFallback, isBasic: false);
        RegisterInternal(Physics2DRunOnSeparateThread, isBasic: false);
        RegisterInternal(Physics2DDefaultGravity, isBasic: true);
        RegisterInternal(Physics2DDefaultGravityVector, isBasic: true);
        RegisterInternal(Physics2DDefaultLinearDamp, isBasic: false);
        RegisterInternal(Physics2DDefaultAngularDamp, isBasic: false);
        RegisterInternal(Physics2DSleepThresholdLinear, isBasic: false);
        RegisterInternal(Physics2DSleepThresholdAngular, isBasic: false);
        RegisterInternal(Physics2DTimeBeforeSleep, isBasic: false);
        RegisterInternal(Physics2DDefaultContactBias, isBasic: false);
        RegisterInternal(Physics2DContactMaxAllowedPenetration, isBasic: false);
        RegisterInternal(Physics2DDefaultConstraintBias, isBasic: false);
        RegisterInternal(Physics2DSolverIterations, isBasic: false);
        RegisterInternal(Physics2DContactRecycleRadius, isBasic: false);
        RegisterInternal(Physics2DContactMaxSeparation, isBasic: false);
        RegisterInternal(MaxPhysicsStepsPerFrame, isBasic: false);
        RegisterInternal(PhysicsJitterFix, isBasic: false);
        RegisterInternal(RenderingMethod, isBasic: true);
        RegisterInternal(RenderingFallback, isBasic: false);
        RegisterInternal(FrameQueueSize, isBasic: false);
        RegisterInternal(CanvasShadowAtlasSize, isBasic: false);
        _settings[CanvasShadowAtlasSize.Name].RestartIfChanged = true;
        RegisterInternal(MSAA2D, isBasic: false);
        RegisterInternal(ScreenSpaceAA, isBasic: false);
        RegisterInternal(MeshLODThreshold, isBasic: false);
        RegisterInternal(HDR2D, isBasic: false);
        RegisterInternal(HDROutputRequested, isBasic: false);
        RegisterInternal(UseDebanding, isBasic: false);
        RegisterInternal(LCDSubpixelLayout, isBasic: false);
        _settings[LCDSubpixelLayout.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDefaultCellSize, isBasic: true);
        RegisterInternal(NavigationDefaultEdgeConnectionMargin, isBasic: true);
        RegisterInternal(NavigationDefaultLinkConnectionRadius, isBasic: true);
        RegisterInternal(NavigationMergeRasterizerCellScale, isBasic: false);
        RegisterInternal(NavigationUseEdgeConnections, isBasic: false);
        RegisterInternal(NavigationMapAsyncIterations, isBasic: false);
        RegisterInternal(NavigationRegionAsyncIterations, isBasic: false);
        RegisterInternal(WorkerPoolMaxThreads, isBasic: false);
        RegisterInternal(WorkerPoolLowPriorityThreadRatio, isBasic: false);
        RegisterInternal(WorkerPoolMaxPendingTasks, isBasic: false);
        RegisterInternal(RenderingTimeRolloverSeconds, isBasic: false);
        RegisterInternal(SnapTransformsToPixel, isBasic: false);
        RegisterInternal(SnapVerticesToPixel, isBasic: false);
        RegisterInternal(UseNearestMIPMapFilter, isBasic: false);
        RegisterInternal(AnisotropicFilteringLevel, isBasic: false);
        RegisterInternal(TextureMIPMapBias, isBasic: false);
        RegisterInternal(DefaultClearColor, isBasic: true);
        RegisterInternal(DebugPathsColor, isBasic: false);
        RegisterInternal(NavigationDebugEdgeConnectionColor, isBasic: false);
        _settings[NavigationDebugEdgeConnectionColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugGeometryEdgeColor, isBasic: false);
        _settings[NavigationDebugGeometryEdgeColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugGeometryFaceColor, isBasic: false);
        _settings[NavigationDebugGeometryFaceColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugGeometryEdgeDisabledColor, isBasic: false);
        _settings[NavigationDebugGeometryEdgeDisabledColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugGeometryFaceDisabledColor, isBasic: false);
        _settings[NavigationDebugGeometryFaceDisabledColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugLinkConnectionColor, isBasic: false);
        _settings[NavigationDebugLinkConnectionColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugLinkConnectionDisabledColor, isBasic: false);
        _settings[NavigationDebugLinkConnectionDisabledColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugEdgeConnections, isBasic: false);
        _settings[NavigationDebugEdgeConnections.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugEdgeLines, isBasic: false);
        _settings[NavigationDebugEdgeLines.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugGeometryFaceRandomColor, isBasic: false);
        _settings[NavigationDebugGeometryFaceRandomColor.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugLinkConnections, isBasic: false);
        _settings[NavigationDebugLinkConnections.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugAgentsRadiusColor, isBasic: false);
        _settings[AvoidanceDebugAgentsRadiusColor.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugObstaclesRadiusColor, isBasic: false);
        _settings[AvoidanceDebugObstaclesRadiusColor.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugStaticFacePushInColor, isBasic: false);
        _settings[AvoidanceDebugStaticFacePushInColor.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugStaticEdgePushInColor, isBasic: false);
        _settings[AvoidanceDebugStaticEdgePushInColor.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugStaticFacePushOutColor, isBasic: false);
        _settings[AvoidanceDebugStaticFacePushOutColor.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugStaticEdgePushOutColor, isBasic: false);
        _settings[AvoidanceDebugStaticEdgePushOutColor.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugAgentsRadius, isBasic: false);
        _settings[AvoidanceDebugAgentsRadius.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugObstaclesRadius, isBasic: false);
        _settings[AvoidanceDebugObstaclesRadius.Name].RestartIfChanged = true;
        RegisterInternal(AvoidanceDebugObstaclesStatic, isBasic: false);
        _settings[AvoidanceDebugObstaclesStatic.Name].RestartIfChanged = true;
        RegisterInternal(NavigationDebugAgentPaths, isBasic: false);
        RegisterInternal(NavigationDebugAgentPathColor, isBasic: false);
        RegisterInternal(NavigationDebugAgentPathPointSize, isBasic: false);
        _settings[NavigationDebugAgentPaths.Name].RestartIfChanged = true;
        _settings[NavigationDebugAgentPathColor.Name].RestartIfChanged = true;
        _settings[NavigationDebugAgentPathPointSize.Name].RestartIfChanged = true;
        RegisterInternal(DebugCollisionShapeColor, isBasic: false);
        RegisterInternal(DebugCollisionDrawOutlines, isBasic: false);
        RegisterInternal(DebugCollisionContactColor, isBasic: false);
        RegisterInternal(DebugCollisionMaxContacts, isBasic: false);
        RegisterInternal(LineBreakingStrictness, isBasic: false);
        RegisterInternal(TextDriver, isBasic: false);
        _settings[TextDriver.Name].RestartIfChanged = true;
        _settings[LineBreakingStrictness.Name].RestartIfChanged = true;
        RegisterInternal(LocaleTest, isBasic: false);
        RegisterInternal(LocaleResourceRemaps, isBasic: false);
        RegisterInternal(LocaleFallback, isBasic: false);
        RegisterInternal(RootNodeAutoTranslate, isBasic: false);
        RegisterInternal(RootNodeLayoutDirection, isBasic: false);
        RegisterInternal(ForceRightToLeftLayoutDirection, isBasic: false);
        RegisterInternal(PhysicsInterpolation, isBasic: false);
        RegisterInternal(PhysicsObjectPicking, isBasic: false);
        RegisterInternal(PseudolocalizationEnabled, isBasic: false);
        RegisterInternal(PseudolocalizationReplaceWithAccents, isBasic: false);
        RegisterInternal(PseudolocalizationDoubleVowels, isBasic: false);
        RegisterInternal(PseudolocalizationFakeBIDI, isBasic: false);
        RegisterInternal(PseudolocalizationOverride, isBasic: false);
        RegisterInternal(PseudolocalizationExpansionRatio, isBasic: false);
        RegisterInternal(PseudolocalizationPrefix, isBasic: false);
        RegisterInternal(PseudolocalizationSuffix, isBasic: false);
        RegisterInternal(PseudolocalizationSkipPlaceholders, isBasic: false);
        RegisterInternal(IgnoreJoypadOnUnfocusedApplication, isBasic: false);
        RegisterInternal(InputUIFocusNext, isBasic: false);
        RegisterInternal(InputUIFocusPrev, isBasic: false);
        RegisterInternal(InputUILeft, isBasic: false);
        RegisterInternal(InputUIUp, isBasic: false);
        RegisterInternal(InputUIRight, isBasic: false);
        RegisterInternal(InputUIDown, isBasic: false);
        RegisterInternal(InputUIHome, isBasic: false);
        RegisterInternal(InputUIEnd, isBasic: false);
        RegisterInternal(InputUISelect, isBasic: false);
        RegisterInternal(InputUIPageUp, isBasic: false);
        RegisterInternal(InputUIPageDown, isBasic: false);
        RegisterInternal(InputUIMenu, isBasic: false);
        RegisterInternal(InputUIAccessibilityDragAndDrop, isBasic: false);
        RegisterInternal(InputUIAccept, isBasic: false);
        RegisterInternal(InputUICancel, isBasic: false);
        RegisterInternal(InputUIColorPickerDeletePreset, isBasic: false);
        RegisterInternal(InputUICloseDialog, isBasic: false);
        RegisterInternal(InputUIFileDialogDelete, isBasic: false);
        RegisterInternal(InputUIFileDialogUpOneLevel, isBasic: false);
        RegisterInternal(InputUIFileDialogRefresh, isBasic: false);
        RegisterInternal(InputUIFileDialogShowHidden, isBasic: false);
        RegisterInternal(InputUIFileDialogFind, isBasic: false);
        RegisterInternal(InputUIFileDialogFocusPath, isBasic: false);

        RegisterInternal(SwapCancelOK, isBasic: false);
        RegisterInternal(TCPConnectTimeoutSeconds, isBasic: false);
        RegisterInternal(UDSConnectTimeoutSeconds, isBasic: false);
        RegisterInternal(InputUITextSubmit, isBasic: false);
        RegisterInternal(TextEditUndoStackMaxSize, isBasic: false);
        RegisterInternal(TextEditIdleDetectSeconds, isBasic: false);
        RegisterInternal(InputUITextNewline, isBasic: false);
        RegisterInternal(InputUITextCompletionQuery, isBasic: false);
        RegisterInternal(InputUITextIndent, isBasic: false);
        RegisterInternal(InputUITextDedent, isBasic: false);
        RegisterInternal(InputUITextCompletionAccept, isBasic: false);
        RegisterInternal(InputUITextCompletionReplace, isBasic: false);
        RegisterInternal(InputUITextNewlineBlank, isBasic: false);
        RegisterInternal(InputUITextNewlineAbove, isBasic: false);

        RegisterInternal(InputUITextCaretDocumentStart, isBasic: false);
        RegisterInternal(InputUITextCaretDocumentEnd, isBasic: false);
        RegisterInternal(InputUITextToggleInsertMode, isBasic: false);

        RegisterInternal(InputUITextSelectAll, isBasic: false);
        RegisterInternal(InputUIGraphDuplicate, isBasic: false);
        RegisterInternal(InputUIGraphDelete, isBasic: false);
        RegisterInternal(InputUIGraphFollowLeft, isBasic: false);
        RegisterInternal(InputUIGraphFollowRight, isBasic: false);
        RegisterInternal(InputUICopy, isBasic: false);
        RegisterInternal(InputUICut, isBasic: false);
        RegisterInternal(InputUIPaste, isBasic: false);
        RegisterInternal(InputUIUndo, isBasic: false);
        RegisterInternal(InputUIRedo, isBasic: false);
        RegisterInternal(InputUITextBackspace, isBasic: false);
        RegisterInternal(InputUITextBackspaceWord, isBasic: false);
        RegisterInternal(InputUITextBackspaceAllToLeft, isBasic: false);
        RegisterInternal(InputUITextDelete, isBasic: false);
        RegisterInternal(InputUITextDeleteWord, isBasic: false);
        RegisterInternal(InputUITextDeleteAllToRight, isBasic: false);
        RegisterInternal(InputUITextCaretLeft, isBasic: false);
        RegisterInternal(InputUITextCaretRight, isBasic: false);
        RegisterInternal(InputUITextCaretWordLeft, isBasic: false);
        RegisterInternal(InputUITextCaretWordRight, isBasic: false);
        RegisterInternal(InputUITextCaretLineStart, isBasic: false);
        RegisterInternal(InputUITextCaretLineEnd, isBasic: false);
        RegisterInternal(InputUITextCaretUp, isBasic: false);
        RegisterInternal(InputUITextCaretDown, isBasic: false);
        RegisterInternal(InputUITextCaretPageUp, isBasic: false);
        RegisterInternal(InputUITextCaretPageDown, isBasic: false);
        RegisterInternal(InputUISwapInputDirection, isBasic: false);

        RegisterInternal(ButtonShortcutFeedbackHighlightTime, isBasic: false);
        RegisterInternal(TooltipDelaySeconds, isBasic: false);
        RegisterInternal(IncrementalSearchMaxIntervalMsec, isBasic: false);
        RegisterInternal(TooltipPositionOffset, isBasic: false);
        RegisterInternal(DefaultScrollDeadzone, isBasic: false);
        RegisterInternal(DefaultGUIDragThreshold, isBasic: false);
    }

    internal string ProjectRootCore
    {
        get
        {
            ThrowIfDisposed();
            lock (_gate)
            {
                ThrowIfDisposed();
                return _projectRoot;
            }
        }
    }

    internal string UserDataRootCore
    {
        get
        {
            ThrowIfDisposed();
            lock (_gate)
            {
                ThrowIfDisposed();
                return _userDataRoot;
            }
        }
    }

    internal string ProjectFilePathCore => IOPath.Combine(ProjectRootCore, ProjectFileName);

    internal string OverrideFilePathCore => IOPath.Combine(ProjectRootCore, OverrideFileName);

    internal string ProjectDataPathCore => IOPath.Combine(ProjectRootCore, ProjectDataDirectoryName);

    internal ulong VersionCore
    {
        get
        {
            ThrowIfDisposed();
            lock (_gate)
            {
                ThrowIfDisposed();
                return _version;
            }
        }
    }

    internal event Action<ProjectSettingsRegistry>? SettingsChangedCore
    {
        add
        {
            lock (_gate)
            {
                ThrowIfDisposed();
                _publisherSettingsChangedCore.Add(value);
            }
        }
        remove => _publisherSettingsChangedCore.Remove(value);
    }
    private EventPublisher<Action<ProjectSettingsRegistry>> _publisherSettingsChangedCore;

    internal void ConfigurePathsCore(string projectRoot, string userDataRoot, bool automaticUserDataRoot = false)
    {
        var roots = NormalizeRoots(projectRoot, userDataRoot);
        ThrowIfDisposed();

        ConfigFile oldDocument;
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            if (_dirtySettings.Count != 0)
                throw new InvalidOperationException("Project paths cannot change while unsaved settings exist.");

            oldDocument = _document;
            _document = new ConfigFile();
            _projectRoot = roots.ProjectRoot;
            _userDataRoot = roots.UserDataRoot;
            _automaticUserDataRoot = automaticUserDataRoot;
            _changedSettings.Clear();
            _dirtySettings.Clear();
            foreach (var entry in _settings.Values)
                entry.OverrideFeatures.Clear();
            _version++;
        }

        oldDocument.Dispose();
    }

    internal void RegisterCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);

        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            if (_settings.ContainsKey(setting.Name))
                throw new InvalidOperationException($"Project setting '{setting.Name}' is already registered.");

            _validatingDocument = true;
            try
            {
                RegisterInternal(setting, isBasic: false);
                _version++;
            }
            finally
            {
                _validatingDocument = false;
            }
        }

        NotifyPropertyListChanged();
    }

    internal void UnregisterCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);

        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var entry = GetEntry(setting);
            if (entry.IsBuiltIn)
                throw new InvalidOperationException($"Built-in project setting '{setting.Name}' cannot be unregistered.");

            entry.RemoveStoredValues(_document);
            _settings.Remove(setting.Name);
            MarkChangedLocked(setting.Name);
        }

        NotifyPropertyListChanged();
    }

    internal bool HasSettingCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);

        lock (_gate)
        {
            ThrowIfDisposed();
            return _settings.TryGetValue(setting.Name, out var entry) && ReferenceEquals(entry.Definition, setting);
        }
    }

    internal IReadOnlyList<string> GetSettingNamesCore(bool includeInternal = true)
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            return Array.AsReadOnly(_settings.Values
                .Where(entry => includeInternal || !entry.IsInternal)
                .OrderBy(entry => entry.Order)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .Select(entry => entry.Name)
                .ToArray());
        }
    }

    internal (string Name, T Value)[] GetRegisteredSettingsInGroup<T>(string prefix)
        where T : notnull
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            return _settings.Values
                .Where(entry => entry.Name.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(entry => entry.Order)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .Select(entry =>
                {
                    if (entry is not SettingEntry<T> typed)
                        throw new InvalidDataException($"Project setting '{entry.Name}' has the wrong value type for '{prefix}'.");
                    return (entry.Name, GetWithOverrideCore((ProjectSetting<T>)typed.Definition));
                })
                .ToArray();
        }
    }

    internal (float CellSize, float EdgeMargin, float LinkRadius, float RasterScale, bool UseEdgeConnections) ReadWorldNavigationDefaults()
    {
        lock (_gate)
            return (GetWithOverrideCore(NavigationDefaultCellSize),
                GetWithOverrideCore(NavigationDefaultEdgeConnectionMargin),
                GetWithOverrideCore(NavigationDefaultLinkConnectionRadius),
                GetWithOverrideCore(NavigationMergeRasterizerCellScale),
                GetWithOverrideCore(NavigationUseEdgeConnections));
    }

    internal (Vector2i ViewportSize, Vector2i ClientOverride, ContentScaleMode Mode, ContentScaleAspect Aspect,
        float Scale, ContentScaleStretch ScaleMode) ReadProjectWindowContent()
    {
        lock (_gate)
            return (new(GetWithOverrideCore(ViewportWidth), GetWithOverrideCore(ViewportHeight)),
                new(GetWithOverrideCore(WindowWidthOverride), GetWithOverrideCore(WindowHeightOverride)),
                GetWithOverrideCore(WindowStretchMode), GetWithOverrideCore(WindowStretchAspect),
                GetWithOverrideCore(WindowStretchScale), GetWithOverrideCore(WindowStretchScaleMode));
    }

    internal (WindowMode Mode, Window.WindowInitialPosition Policy, Vector2i Position, int Screen) ReadProjectWindowPlacement()
    {
        lock (_gate)
            return (GetWithOverrideCore(WindowInitialMode), GetWithOverrideCore(WindowInitialPositionType),
                GetWithOverrideCore(WindowInitialPosition), GetWithOverrideCore(WindowInitialScreen));
    }

    internal (bool Resizable, bool Borderless, bool AlwaysOnTop, bool NoFocus, bool SharpCorners,
        bool MinimizeDisabled, bool MaximizeDisabled) ReadProjectWindowChrome()
    {
        lock (_gate)
            return (GetWithOverrideCore(WindowResizable), GetWithOverrideCore(WindowBorderless),
                GetWithOverrideCore(WindowAlwaysOnTop), GetWithOverrideCore(WindowNoFocus),
                GetWithOverrideCore(WindowSharpCorners), GetWithOverrideCore(WindowMinimizeDisabled),
                GetWithOverrideCore(WindowMaximizeDisabled));
    }

    internal (bool Allowed, bool NativeWindow, bool Viewport) ReadProjectWindowTransparency()
    {
        lock (_gate)
            return (GetWithOverrideCore(AllowPerPixelTransparency), GetWithOverrideCore(WindowTransparent),
                GetWithOverrideCore(ViewportTransparentBackground));
    }

    internal T GetCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        var serialized = GetSerialized(setting, applyOverrides: false, features: null);
        return setting.Deserialize(serialized);
    }

    internal T GetWithOverrideCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        var serialized = GetSerialized(setting, applyOverrides: true, features: null);
        return setting.Deserialize(serialized);
    }

    internal T GetWithOverrideCore<T>(ProjectSetting<T> setting, IEnumerable<string> features)
    where T : notnull
    {
        ArgumentNullException.ThrowIfNull(features);
        var normalized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var feature in features)
            normalized.Add(NormalizeFeature(feature));

        var serialized = GetSerialized(setting, applyOverrides: true, normalized);
        return setting.Deserialize(serialized);
    }

    internal void SetCore<T>(ProjectSetting<T> setting, T value)
    where T : notnull
    {
        EnsureWritableSetting(setting);
        var serialized = setting.SerializeAndValidate(value);
        SetSerialized(setting, feature: null, serialized);
    }

    internal void ResetCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);

        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var entry = GetEntry(setting);
            var key = entry.BaseKey;
            if (!_document.TryGetSerializedValue(key, out _))
                return;

            _document.SetSerializedValue(key, null);
            MarkChangedLocked(setting.Name);
        }
    }

    internal void SetInitialValueCore<T>(ProjectSetting<T> setting, T value)
    where T : notnull
    {
        EnsureWritableSetting(setting);
        var serialized = setting.SerializeAndValidate(value);
        ThrowIfDisposed();

        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var entry = GetEntry(setting);
            if (StringComparer.Ordinal.Equals(entry.InitialSerialized, serialized))
                return;

            var current = _document.TryGetSerializedValue(entry.BaseKey, out var stored)
                ? stored
                : entry.InitialSerialized;
            _document.SetSerializedValue(
                entry.BaseKey,
                StringComparer.Ordinal.Equals(current, serialized) ? null : current);
            entry.InitialSerialized = serialized;
        }

        NotifyPropertyListChanged();
    }

    internal void SetFeatureOverrideCore<T>(ProjectSetting<T> setting, string feature, T value)
    where T : notnull
    {
        ArgumentNullException.ThrowIfNull(setting);
        var normalizedFeature = NormalizeFeature(feature);
        var serialized = setting.SerializeAndValidate(value);
        SetSerialized(setting, normalizedFeature, serialized);
    }

    internal bool ClearFeatureOverrideCore<T>(ProjectSetting<T> setting, string feature)
    where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);
        var normalizedFeature = NormalizeFeature(feature);

        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var entry = GetEntry(setting);
            if (!entry.OverrideFeatures.Remove(normalizedFeature))
                return false;

            _document.SetSerializedValue(entry.GetOverrideKey(normalizedFeature), null);
            MarkChangedLocked(setting.Name);
            return true;
        }
    }

    internal IReadOnlyList<string> GetFeatureOverridesCore<T>(ProjectSetting<T> setting)
    where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);

        lock (_gate)
        {
            ThrowIfDisposed();
            return Array.AsReadOnly(GetEntry(setting).OverrideFeatures.ToArray());
        }
    }

    internal bool AddCustomFeatureCore(string feature) => ChangeCustomFeature(feature, add: true);

    internal bool RemoveCustomFeatureCore(string feature) => ChangeCustomFeature(feature, add: false);

    internal bool HasFeatureCore(string feature)
    {
        ThrowIfDisposed();
        var normalized = NormalizeFeature(feature);
        lock (_gate)
        {
            ThrowIfDisposed();
            return _builtInFeatures.Contains(normalized) || _customFeatures.Contains(normalized);
        }
    }

    internal bool HasFeatureQueryCore(string feature)
    {
        lock (_gate) { ThrowIfDisposed(); return _builtInFeatures.Contains(feature) || _customFeatures.Contains(feature); }
    }

    internal IReadOnlyList<string> GetActiveFeaturesCore()
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            return Array.AsReadOnly(_builtInFeatures
                .Concat(_customFeatures)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(feature => feature, StringComparer.Ordinal)
                .ToArray());
        }
    }

    internal int GetOrderCore<T>(ProjectSetting<T> setting)
    where T : notnull => ReadMetadata(setting, entry => entry.Order);

    internal void SetOrderCore<T>(ProjectSetting<T> setting, int order)
    where T : notnull => UpdateMetadata(setting, entry => entry.Order = order, entry => entry.Order == order);

    internal void AddPropertyInfoCore<T>(ProjectSetting<T> setting, PropertyHint hint, string hintString)
        where T : notnull
    {
        if (!Enum.IsDefined(hint) || hint == PropertyHint.Max)
            throw new ArgumentOutOfRangeException(nameof(hint));
        ArgumentNullException.ThrowIfNull(hintString);

        UpdateMetadata(setting,
            entry =>
            {
                entry.Hint = hint;
                entry.HintString = hintString;
            },
            entry => entry.Hint == hint && entry.HintString == hintString);
    }

    internal bool IsBasicCore<T>(ProjectSetting<T> setting)
    where T : notnull => ReadMetadata(setting, entry => entry.IsBasic);

    internal void SetAsBasicCore<T>(ProjectSetting<T> setting, bool basic)
    where T : notnull => UpdateMetadata(setting, entry => entry.IsBasic = basic, entry => entry.IsBasic == basic);

    internal bool IsInternalCore<T>(ProjectSetting<T> setting)
    where T : notnull => ReadMetadata(setting, entry => entry.IsInternal);

    internal void SetAsInternalCore<T>(ProjectSetting<T> setting, bool internalSetting)
    where T : notnull => UpdateMetadata(
        setting,
        entry => entry.IsInternal = internalSetting,
        entry => entry.IsInternal == internalSetting);

    internal bool IsRestartRequiredCore<T>(ProjectSetting<T> setting)
    where T : notnull => ReadMetadata(setting, entry => entry.RestartIfChanged);

    internal void SetRestartIfChangedCore<T>(ProjectSetting<T> setting, bool restart)
    where T : notnull => UpdateMetadata(
        setting,
        entry => entry.RestartIfChanged = restart,
        entry => entry.RestartIfChanged == restart);

    internal IReadOnlyList<string> GetChangedSettingsCore()
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            var names = _deliveringChanges is null
                ? _changedSettings
                : _deliveringChanges.Concat(_changedSettings);
            return Array.AsReadOnly(names.Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());
        }
    }

    internal bool CheckChangedSettingsInGroupCore(string prefix)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(prefix);
        lock (_gate)
        {
            ThrowIfDisposed();
            return _changedSettings.Any(name => name.StartsWith(prefix, StringComparison.Ordinal)) ||
                   (_deliveringChanges?.Any(name => name.StartsWith(prefix, StringComparison.Ordinal)) ?? false);
        }
    }

    internal void LoadCore()
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            _validatingDocument = true;
            try
            {
                var projectFile = IOPath.Combine(_projectRoot, ProjectFileName);
                if (!File.Exists(projectFile))
                    throw new FileNotFoundException("The project settings file does not exist.", projectFile);

                using var candidate = new ConfigFile();
                candidate.Load(projectFile);
                if (!ReadLoadPolicy(candidate, DisableProjectSettingsOverride))
                {
                    LoadOptionalOverride(candidate, "res://" + OverrideFileName);
                    if (!ReadLoadPolicy(candidate, DisableProjectSettingsOverride))
                    {
                        var path = ReadLoadPolicy(candidate, ProjectSettingsOverride);
                        if (path.Length != 0)
                            LoadOptionalOverride(candidate, path, SelectUserDataRoot(candidate));
                    }
                }

                var userDataRoot = SelectUserDataRoot(candidate);
                ReplaceDocumentLocked(candidate.EncodeToText(), clearChanges: true);
                _userDataRoot = userDataRoot;
            }
            finally
            {
                _validatingDocument = false;
            }
        }
    }

    private T ReadLoadPolicy<T>(ConfigFile candidate, ProjectSetting<T> setting) where T : notnull
    {
        var entry = GetEntry(setting);
        foreach (var feature in entry.ValidateAndFindOverrides(candidate, EnumerateFullNames(candidate)))
        {
            if (_builtInFeatures.Contains(feature) || _customFeatures.Contains(feature))
                return candidate.GetValue(entry.GetOverrideKey(feature));
        }
        return candidate.GetValue(entry.BaseKey, setting.Deserialize(entry.InitialSerialized));
    }

    private void LoadOptionalOverride(ConfigFile candidate, string path, string? userDataRoot = null)
    {
        path = ResourceUID.EnsurePath(path);
        if (!IOPath.IsPathRooted(path) && !path.Contains("://", StringComparison.Ordinal))
            path = "res://" + path;
        var globalPath = userDataRoot is not null && path.StartsWith("user://", StringComparison.Ordinal)
            ? ResolveWithinRoot(userDataRoot, path[7..])
            : GlobalizePathCore(path);
        if (_processWide && path.StartsWith("res://", StringComparison.Ordinal) &&
            ResourcePacks.Runtime.TryOpen(ToVirtualPath("res://", IOPath.GetRelativePath(_projectRoot, globalPath)), out var packed))
        {
            using (packed) candidate.Load(packed);
            return;
        }

        try { candidate.Load(globalPath); }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    internal void LoadCustomCore(string path)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length == 0)
            throw new ArgumentException("A path cannot be empty.", nameof(path));

        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var globalPath = GlobalizePathCore(path);
            _validatingDocument = true;
            try
            {
                using var candidate = new ConfigFile();
                candidate.Parse(_document.EncodeToText());
                candidate.Load(globalPath);
                ReplaceDocumentLocked(candidate.EncodeToText(), clearChanges: false);
            }
            finally
            {
                _validatingDocument = false;
            }
        }
    }

    internal void SaveCore() => SaveCore(path: null);

    internal void SaveCustomCore(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length == 0)
            throw new ArgumentException("A path cannot be empty.", nameof(path));
        SaveCore(path);
    }

    internal bool FlushChangesCore()
    {
        ThrowIfDisposed();
        Action<ProjectSettingsRegistry>? handler;
        lock (_gate)
        {
            ThrowIfDisposed();
            if (_deliveringChanges is not null || _changedSettings.Count == 0)
                return false;

            EnsureNotLoading();
            _deliveringChanges = new HashSet<string>(_changedSettings, StringComparer.Ordinal);
            _changedSettings.Clear();
            handler = BeginEventEmission(_publisherSettingsChangedCore.Handlers);
        }

        try
        {
            handler?.Invoke(this);
            return true;
        }
        finally
        {
            lock (_gate)
                _deliveringChanges = null;
        }
    }

    internal string GlobalizePathCore(string path)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length == 0)
            throw new ArgumentException("A path cannot be empty.", nameof(path));

        string projectRoot;
        string userDataRoot;
        lock (_gate)
        {
            ThrowIfDisposed();
            projectRoot = _projectRoot;
            userDataRoot = _userDataRoot;
        }

        if (path.StartsWith("uid://", StringComparison.Ordinal)) return GlobalizePathCore(ResourceUID.EnsurePath(path));
        if (path.StartsWith("res://", StringComparison.Ordinal))
            return ResolveWithinRoot(projectRoot, path[6..]);
        if (path.StartsWith("user://", StringComparison.Ordinal))
            return ResolveWithinRoot(userDataRoot, path[7..]);
        if (path.Contains("://", StringComparison.Ordinal))
            throw new NotSupportedException($"Virtual path scheme in '{path}' is not supported.");

        return IOPath.GetFullPath(path);
    }

    internal string LocalizePathCore(string path)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length == 0)
            throw new ArgumentException("A path cannot be empty.", nameof(path));
        var isKnownVirtualPath = path.StartsWith("res://", StringComparison.Ordinal) ||
                                 path.StartsWith("user://", StringComparison.Ordinal);
        if (!isKnownVirtualPath && path.Contains("://", StringComparison.Ordinal))
            throw new NotSupportedException($"Virtual path scheme in '{path}' is not supported.");

        string fullPath;
        string projectRoot;
        string userDataRoot;
        lock (_gate)
        {
            ThrowIfDisposed();
            // Keep virtual expansion and reverse root selection on the same configuration.
            fullPath = isKnownVirtualPath ? GlobalizePathCore(path) : IOPath.GetFullPath(path);
            projectRoot = _projectRoot;
            userDataRoot = _userDataRoot;
        }

        var projectRelative = TryGetRelative(projectRoot, fullPath);
        var userRelative = TryGetRelative(userDataRoot, fullPath);
        if (userRelative is not null && (projectRelative is null || userDataRoot.Length > projectRoot.Length))
            return ToVirtualPath("user://", userRelative);
        if (projectRelative is not null)
            return ToVirtualPath("res://", projectRelative);
        return fullPath;
    }

    internal (string ProjectRoot, string UserDataRoot) GetPathRootsSnapshot()
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            return (_projectRoot, _userDataRoot);
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<PropertyDescriptor> GetPropertyDescriptors()
    {
        foreach (var property in base.GetPropertyDescriptors())
            yield return property;

        PropertyDescriptor[] settings;
        lock (_gate)
        {
            ThrowIfDisposed();
            settings = _settings.Values
                .Where(entry => !entry.IsInternal)
                .OrderBy(entry => entry.Order)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .Select(entry => entry.CreateDescriptor())
                .ToArray();
        }

        foreach (var property in settings)
            yield return property;
    }

    /// <inheritdoc />
    protected override void ValidateDisposal()
    {
        if (_processWide)
            throw new InvalidOperationException("The process-wide ProjectSettingsRegistry instance cannot be disposed.");

        lock (_gate)
        {
            EnsureNotLoading();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (_gate)
            {
                _document.Dispose();
                _settings.Clear();
                _changedSettings.Clear();
                _dirtySettings.Clear();
                _customFeatures.Clear();
                _publisherSettingsChangedCore.Handlers = null;
            }
        }

        base.Dispose(disposing);
    }

    private static void AddBuiltInFeatures(HashSet<string> features) => OS.AddHostFeatures(features);

    private bool ChangeCustomFeature(string feature, bool add)
    {
        ThrowIfDisposed();
        var normalized = NormalizeFeature(feature);
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            if (_builtInFeatures.Contains(normalized))
                return false;

            var previousSelections = _settings.Values.ToDictionary(
                entry => entry,
                entry => entry.GetActiveOverride(_builtInFeatures, _customFeatures));
            var changed = add ? _customFeatures.Add(normalized) : _customFeatures.Remove(normalized);
            if (!changed)
                return false;

            foreach (var entry in _settings.Values)
            {
                if (!StringComparer.Ordinal.Equals(
                        previousSelections[entry],
                        entry.GetActiveOverride(_builtInFeatures, _customFeatures)))
                {
                    QueueChangedLocked(entry.Name);
                }
            }

            _version++;
            return true;
        }
    }

    internal static ConfigKey<T> CreateConfigKey<T>(string fullName, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>? typeInfo = null)
    {
        var separator = fullName.IndexOf('/');
        return typeInfo is null ? new ConfigKey<T>(fullName[..separator], fullName[(separator + 1)..])
            : new ConfigKey<T>(fullName[..separator], fullName[(separator + 1)..], typeInfo);
    }

    internal static ProjectSetting<InputActionSettings> CreateDefaultKeyAction(
        string name, Key key, KeyModifierMask modifiers = 0) =>
        new($"input/{name}", new InputActionSettings
        {
            Bindings = [new InputBindingSettings { Kind = InputBindingKind.Key, Keycode = key, Modifiers = modifiers }],
        });

    internal static ProjectSetting<InputActionSettings> CreateDefaultDirectionalAction(
        string name, Key key, JoyButton button, JoyAxis axis, float axisValue) =>
        new($"input/{name}", new InputActionSettings
        {
            Bindings =
            [
                new InputBindingSettings { Kind = InputBindingKind.Key, Keycode = key },
                new InputBindingSettings { Kind = InputBindingKind.JoypadButton, JoyButtonIndex = button, Device = InputMap.AllDevices },
                new InputBindingSettings { Kind = InputBindingKind.JoypadMotion, JoyAxis = axis, AxisValue = axisValue, Device = InputMap.AllDevices },
            ],
        });

    private void EnsureNotLoading()
    {
        if (_validatingDocument)
            throw new InvalidOperationException("Project settings cannot be mutated re-entrantly while validating a load or registration.");
    }

    private void EnsureWritableSetting<T>(ProjectSetting<T> setting) where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            GetEntry(setting);
        }
    }

    private SettingEntry<T> GetEntry<T>(ProjectSetting<T> setting)
        where T : notnull
    {
        if (!_settings.TryGetValue(setting.Name, out var entry))
            throw new KeyNotFoundException($"Project setting '{setting.Name}' is not registered.");
        if (entry is not SettingEntry<T> typed || !ReferenceEquals(entry.Definition, setting))
            throw new InvalidOperationException($"A different project setting definition owns the name '{setting.Name}'.");
        return typed;
    }

    private T GetInitialValue<T>(ProjectSetting<T> setting)
        where T : notnull
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            return setting.Deserialize(GetEntry(setting).InitialSerialized);
        }
    }

    private string GetSerialized<T>(ProjectSetting<T> setting, bool applyOverrides, HashSet<string>? features)
        where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);

        lock (_gate)
        {
            ThrowIfDisposed();
            var entry = GetEntry(setting);
            if (applyOverrides)
            {
                foreach (var feature in entry.OverrideFeatures)
                {
                    var active = features is null
                        ? _builtInFeatures.Contains(feature) || _customFeatures.Contains(feature)
                        : features.Contains(feature);
                    if (!active)
                        continue;

                    var overrideKey = entry.GetOverrideKey(feature);
                    if (_document.TryGetSerializedValue(overrideKey, out var overrideValue))
                        return overrideValue;
                }

                if (ReferenceEquals(setting, FlushSTDOUTOnPrint) &&
                    (features?.Contains("debug") ?? (_builtInFeatures.Contains("debug") || _customFeatures.Contains("debug"))))
                    return "true";
            }

            return _document.TryGetSerializedValue(entry.BaseKey, out var value)
                ? value
                : entry.InitialSerialized;
        }
    }

    private string SelectUserDataRoot(ConfigFile candidate)
    {
        if (!_automaticUserDataRoot) return _userDataRoot;
        var applicationName = NormalizeUserDirectoryName(ReadLoadPolicy(candidate, ApplicationName), allowSubdirectories: false);
        var custom = ReadLoadPolicy(candidate, UseCustomUserDir);
        if (!custom) return GetDefaultUserDataRoot(_projectRoot, applicationName);

        var directory = NormalizeUserDirectoryName(ReadLoadPolicy(candidate, CustomUserDirName), allowSubdirectories: true);
        if (directory.Length == 0)
            directory = applicationName.Length == 0 ? GetProjectFolderName(_projectRoot) : applicationName;
        var localData = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ||
            (OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid()) ? OS.GetDataDir() : GetLocalDataDirectory();
        return AvoidProjectDirectory(_projectRoot, ResolveWithinRoot(localData, directory));
    }

    private static string NormalizeUserDirectoryName(string name, bool allowSubdirectories)
    {
        name = name.Trim();
        if (allowSubdirectories)
            return string.Join('/', name.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Trim() == ".." ? "-" : NormalizeUserDirectoryName(part, false))
                .Where(part => part.Length != 0));
        if (name is "." or "..") return name.Length == 1 ? "dot" : "twodots";
        var result = new string(name.Select(character => char.IsControl(character) || ":*?\"<>|/\\".Contains(character)
            ? '-' : character).ToArray()).TrimEnd('.', ' ');
        var stem = result.Split('.', 2)[0].TrimEnd();
        if (stem.Equals("CON", StringComparison.OrdinalIgnoreCase) ||
            stem.Equals("PRN", StringComparison.OrdinalIgnoreCase) ||
            stem.Equals("AUX", StringComparison.OrdinalIgnoreCase) ||
            stem.Equals("NUL", StringComparison.OrdinalIgnoreCase) ||
            (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ||
                stem.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)) && "123456789¹²³".Contains(stem[3])))
            result = "_" + result;
        return result;
    }

    private static string GetProjectFolderName(string fullRoot)
    {
        var name = NormalizeUserDirectoryName(IOPath.GetFileName(IOPath.TrimEndingDirectorySeparator(fullRoot)), allowSubdirectories: false);
        return name.Length == 0 ? "project" : name;
    }

    private static string GetLocalDataDirectory()
    {
        if (OperatingSystem.IsBrowser())
        {
            return BrowserUserFileSystem.Root;
        }

        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return localData.Length == 0 ? IOPath.GetTempPath() : localData;
    }

    private static string AvoidProjectDirectory(string projectRoot, string userDataRoot) =>
        PathComparer.Equals(IOPath.TrimEndingDirectorySeparator(projectRoot), IOPath.TrimEndingDirectorySeparator(userDataRoot))
            ? IOPath.Combine(userDataRoot, "user")
            : userDataRoot;

    internal static string GetDefaultUserDataRoot(string projectRoot, string applicationName = "")
    {
        ArgumentNullException.ThrowIfNull(projectRoot);
        if (projectRoot.Length == 0)
            throw new ArgumentException("A project root cannot be empty.", nameof(projectRoot));

        var fullRoot = IOPath.GetFullPath(projectRoot);
        var name = applicationName.Length == 0 ? GetProjectFolderName(fullRoot) : applicationName;
        var userDataRoot = IOPath.GetFullPath(IOPath.Combine(GetLocalDataDirectory(), "Electron2D", name));
        return AvoidProjectDirectory(fullRoot, userDataRoot);
    }

    private void MarkChangedLocked(string name)
    {
        _dirtySettings.Add(name);
        QueueChangedLocked(name);
        _version++;
    }

    private void QueueChangedLocked(string name)
    {
        if (_processWide) RenderingServer.NotifyRenderMutation();
        _changedSettings.Add(name);
    }

    private static string NormalizeFeature(string feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        if (feature.Length == 0 || !char.IsAsciiLetterOrDigit(feature[0]) ||
            !char.IsAsciiLetterOrDigit(feature[^1]) || feature.Contains("..", StringComparison.Ordinal) ||
            feature.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.')))
        {
            throw new ArgumentException(
                "A feature tag must start and end with an ASCII letter or digit and contain only letters, digits, periods, underscores, or hyphens.",
                nameof(feature));
        }

        return feature.ToLowerInvariant();
    }

    private static (string ProjectRoot, string UserDataRoot) NormalizeRoots(string projectRoot, string userDataRoot)
    {
        ArgumentNullException.ThrowIfNull(projectRoot);
        ArgumentNullException.ThrowIfNull(userDataRoot);
        if (projectRoot.Length == 0)
            throw new ArgumentException("A project root cannot be empty.", nameof(projectRoot));
        if (userDataRoot.Length == 0)
            throw new ArgumentException("A user-data root cannot be empty.", nameof(userDataRoot));

        var normalizedProject = IOPath.TrimEndingDirectorySeparator(IOPath.GetFullPath(projectRoot));
        var normalizedUser = IOPath.TrimEndingDirectorySeparator(IOPath.GetFullPath(userDataRoot));
        if (!Directory.Exists(normalizedProject))
            throw new DirectoryNotFoundException($"Project root '{normalizedProject}' does not exist.");
        if (PathComparer.Equals(normalizedProject, normalizedUser))
            throw new ArgumentException("Project and user-data roots must be different directories.", nameof(userDataRoot));

        return (normalizedProject, normalizedUser);
    }

    private TResult ReadMetadata<T, TResult>(ProjectSetting<T> setting, Func<SettingEntry<T>, TResult> read)
        where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);
        lock (_gate)
        {
            ThrowIfDisposed();
            return read(GetEntry(setting));
        }
    }

    private void RegisterInternal<T>(ProjectSetting<T> setting, bool isBasic)
        where T : notnull
    {
        var entry = new SettingEntry<T>(setting, _nextOrder, isBasic, isBuiltIn: IsBuiltIn(setting));
        entry.ReloadOverrides(_document, EnumerateFullNames(_document));
        _settings.Add(setting.Name, entry);
        _nextOrder++;
    }

    private void ReplaceDocumentLocked(string encodedDocument, bool clearChanges)
    {
        var replacement = new ConfigFile();
        try
        {
            replacement.Parse(encodedDocument);
            var names = EnumerateFullNames(replacement);
            var overrides = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var entry in _settings.Values)
                overrides.Add(entry.Name, entry.ValidateAndFindOverrides(replacement, names));

            var old = _document;
            _document = replacement;
            replacement = null!;
            foreach (var entry in _settings.Values)
            {
                entry.OverrideFeatures.Clear();
                entry.OverrideFeatures.AddRange(overrides[entry.Name]);
            }

            if (clearChanges)
            {
                _changedSettings.Clear();
                _dirtySettings.Clear();
            }
            _version++;
            old.Dispose();
        }
        finally
        {
            replacement?.Dispose();
        }
    }

    private void SaveCore(string? path)
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var destination = path is null ? IOPath.Combine(_projectRoot, ProjectFileName) : GlobalizePathCore(path);
            var preferredOrder = new List<(string Section, string Name)>();
            var candidate = new ConfigFile();
            try
            {
                candidate.Parse(_document.EncodeToText());
                foreach (var entry in _settings.Values
                             .OrderBy(entry => entry.Order)
                             .ThenBy(entry => entry.Name, StringComparer.Ordinal))
                {
                    entry.RemoveRedundantBaseValue(candidate);
                    preferredOrder.Add(SplitFullName(entry.Name));
                    foreach (var feature in entry.OverrideFeatures)
                        preferredOrder.Add(SplitFullName($"{entry.Name}.{feature}"));
                }

                candidate.ReorderEntries(preferredOrder);
                candidate.Save(destination);
                var old = _document;
                _document = candidate;
                candidate = null!;
                _dirtySettings.Clear();
                old.Dispose();
            }
            finally
            {
                candidate?.Dispose();
            }
        }
    }

    private static (string Section, string Name) SplitFullName(string fullName)
    {
        var separator = fullName.IndexOf('/');
        return (fullName[..separator], fullName[(separator + 1)..]);
    }

    private void SetSerialized<T>(ProjectSetting<T> setting, string? feature, string serialized)
        where T : notnull
    {
        ThrowIfDisposed();
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var entry = GetEntry(setting);
            var key = feature is null ? entry.BaseKey : entry.GetOverrideKey(feature);
            var current = _document.TryGetSerializedValue(key, out var value)
                ? value
                : feature is null ? entry.InitialSerialized : null;
            if (StringComparer.Ordinal.Equals(current, serialized))
                return;

            _document.SetSerializedValue(
                key,
                feature is null && StringComparer.Ordinal.Equals(serialized, entry.InitialSerialized)
                    ? null
                    : serialized);
            if (feature is not null && !entry.OverrideFeatures.Contains(feature, StringComparer.OrdinalIgnoreCase))
                entry.OverrideFeatures.Add(feature);
            MarkChangedLocked(setting.Name);
        }
    }

    private void UpdateMetadata<T>(
        ProjectSetting<T> setting,
        Action<SettingEntry<T>> update,
        Func<SettingEntry<T>, bool> unchanged)
        where T : notnull
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(setting);
        lock (_gate)
        {
            ThrowIfDisposed();
            EnsureNotLoading();
            var entry = GetEntry(setting);
            if (unchanged(entry))
                return;
            update(entry);
        }

        NotifyPropertyListChanged();
    }

    private static List<string> EnumerateFullNames(ConfigFile document)
    {
        var names = new List<string>();
        foreach (var section in document.GetSections())
        {
            foreach (var key in document.GetSectionKeys(section))
                names.Add(section.Length == 0 ? key : $"{section}/{key}");
        }

        return names;
    }

    internal static bool IsValidProjectLocale(string locale)
    {
        if (locale is null) return false;
        locale = locale.Trim();
        if (locale.Length == 0) return true;
        try { _ = TranslationServer.GetRuntimeLocale(locale); return true; }
        catch (CultureNotFoundException) { return false; }
    }

    private static bool IsBuiltIn<T>(ProjectSetting<T> setting)
        where T : notnull =>
        ReferenceEquals(setting, NodeNameNumberSeparator) ||
        ReferenceEquals(setting, AudioVideoDelayCompensationMSEC) ||
        ReferenceEquals(setting, MovieWriterFPS) ||
        ReferenceEquals(setting, MovieWriterFile) ||
        ReferenceEquals(setting, MovieWriterDisableVSync) ||
        ReferenceEquals(setting, MovieWriterMixRate) ||
        ReferenceEquals(setting, MovieWriterSpeakerMode) ||
        ReferenceEquals(setting, MovieWriterVideoQuality) ||
        ReferenceEquals(setting, MovieWriterAudioBitDepth) ||
        ReferenceEquals(setting, MovieWriterOGVAudioQuality) ||
        ReferenceEquals(setting, MovieWriterOGVEncodingSpeed) ||
        ReferenceEquals(setting, MovieWriterOGVKeyframeInterval) ||
        ReferenceEquals(setting, BootSplashBackgroundColor) ||
        ReferenceEquals(setting, BootSplashImage) ||
        ReferenceEquals(setting, BootSplashMinimumDisplayTimeMSEC) ||
        ReferenceEquals(setting, BootSplashShowImage) ||
        ReferenceEquals(setting, BootSplashStretchMode) ||
        ReferenceEquals(setting, BootSplashUseFilter) ||
        ReferenceEquals(setting, ProjectSettingsOverride) ||
        ReferenceEquals(setting, DisableProjectSettingsOverride) ||
        ReferenceEquals(setting, UseCustomUserDir) ||
        ReferenceEquals(setting, CustomUserDirName) ||
        ReferenceEquals(setting, ApplicationName) ||
        ReferenceEquals(setting, ApplicationIcon) ||
        ReferenceEquals(setting, WindowsNativeIcon) ||
        ReferenceEquals(setting, WindowVSyncMode) ||
        ReferenceEquals(setting, WindowMinimizeDisabled) ||
        ReferenceEquals(setting, WindowMaximizeDisabled) ||
        ReferenceEquals(setting, KeepScreenOn) ||
        ReferenceEquals(setting, MainScene) ||
        ReferenceEquals(setting, MainLoopType) ||
        ReferenceEquals(setting, AutoAcceptQuit) ||
        ReferenceEquals(setting, QuitOnGoBack) ||
        ReferenceEquals(setting, EnableAltSpaceMenu) ||
        ReferenceEquals(setting, DeltaSmoothing) ||
        ReferenceEquals(setting, ProjectSettings.AccessibilitySupport) ||
        ReferenceEquals(setting, AccessibilityDriver) ||
        ReferenceEquals(setting, AccessibilityUpdatesPerSecond) ||
        ReferenceEquals(setting, LowProcessorMode) ||
        ReferenceEquals(setting, LowProcessorModeSleepUsec) ||
        ReferenceEquals(setting, MaxTimestampQueryElements) ||
        ReferenceEquals(setting, VerboseSTDOUT) ||
        ReferenceEquals(setting, DisableSTDOUT) ||
        ReferenceEquals(setting, DisableSTDERR) ||
        ReferenceEquals(setting, FlushSTDOUTOnPrint) ||
        ReferenceEquals(setting, PrintHeader) ||
        ReferenceEquals(setting, MaxFPS) ||
        ReferenceEquals(setting, FrameDelayMsec) ||
        ReferenceEquals(setting, GZIPCompressionLevel) ||
        ReferenceEquals(setting, ZLibCompressionLevel) ||
        ReferenceEquals(setting, ZstandardCompressionLevel) ||
        ReferenceEquals(setting, ZstandardLongDistanceMatching) ||
        ReferenceEquals(setting, ZstandardWindowLogSize) ||
        ReferenceEquals(setting, PrintFPS) ||
        ReferenceEquals(setting, PrintGPUProfile) ||
        ReferenceEquals(setting, DebugRedrawColor) ||
        ReferenceEquals(setting, DebugRedrawTime) ||
        ReferenceEquals(setting, ApplicationVersion) ||
        ReferenceEquals(setting, AudioDriverEnableInput) ||
        ReferenceEquals(setting, AudioGeneralTextToSpeech) ||
        ReferenceEquals(setting, AudioGeneralDefaultPlaybackType) ||
        ReferenceEquals(setting, AudioGeneral2DPanningStrength) ||
        ReferenceEquals(setting, AudioBusesChannelDisableThresholdDB) ||
        ReferenceEquals(setting, AudioBusesChannelDisableTime) ||
        ReferenceEquals(setting, AudioBusesDefaultBusLayout) ||
        ReferenceEquals(setting, GUIThemeCustom) || ReferenceEquals(setting, GUIThemeCustomFont) ||
        ReferenceEquals(setting, PhysicsTicksPerSecond) ||
        ReferenceEquals(setting, Physics2DRunOnSeparateThread) ||
        ReferenceEquals(setting, Physics2DDefaultGravity) ||
        ReferenceEquals(setting, Physics2DDefaultGravityVector) ||
        ReferenceEquals(setting, Physics2DDefaultLinearDamp) ||
        ReferenceEquals(setting, Physics2DDefaultAngularDamp) ||
        ReferenceEquals(setting, Physics2DSleepThresholdLinear) ||
        ReferenceEquals(setting, Physics2DSleepThresholdAngular) ||
        ReferenceEquals(setting, Physics2DTimeBeforeSleep) ||
        ReferenceEquals(setting, Physics2DDefaultContactBias) ||
        ReferenceEquals(setting, Physics2DContactMaxAllowedPenetration) ||
        ReferenceEquals(setting, Physics2DDefaultConstraintBias) ||
        ReferenceEquals(setting, Physics2DSolverIterations) ||
        ReferenceEquals(setting, Physics2DContactRecycleRadius) ||
        ReferenceEquals(setting, Physics2DContactMaxSeparation) ||
        ReferenceEquals(setting, MaxPhysicsStepsPerFrame) ||
        ReferenceEquals(setting, PhysicsJitterFix) ||
        ReferenceEquals(setting, RenderingMethod) ||
        ReferenceEquals(setting, RenderingFallback) ||
        ReferenceEquals(setting, FrameQueueSize) ||
        ReferenceEquals(setting, CanvasShadowAtlasSize) ||
        ReferenceEquals(setting, MSAA2D) ||
        ReferenceEquals(setting, ScreenSpaceAA) ||
        ReferenceEquals(setting, MeshLODThreshold) ||
        ReferenceEquals(setting, HDR2D) ||
        ReferenceEquals(setting, HDROutputRequested) ||
        ReferenceEquals(setting, UseDebanding) ||
        ReferenceEquals(setting, LCDSubpixelLayout) ||
        ReferenceEquals(setting, WorkerPoolMaxThreads) ||
        ReferenceEquals(setting, WorkerPoolLowPriorityThreadRatio) ||
        ReferenceEquals(setting, WorkerPoolMaxPendingTasks) ||
        ReferenceEquals(setting, RenderingTimeRolloverSeconds) ||
        ReferenceEquals(setting, SnapTransformsToPixel) ||
        ReferenceEquals(setting, SnapVerticesToPixel) ||
        ReferenceEquals(setting, UseNearestMIPMapFilter) ||
        ReferenceEquals(setting, AnisotropicFilteringLevel) ||
        ReferenceEquals(setting, TextureMIPMapBias) ||
        ReferenceEquals(setting, DefaultClearColor) ||
        ReferenceEquals(setting, DebugPathsColor) ||
        ReferenceEquals(setting, NavigationDebugEdgeConnectionColor) ||
        ReferenceEquals(setting, NavigationDebugGeometryEdgeColor) ||
        ReferenceEquals(setting, NavigationDebugGeometryFaceColor) ||
        ReferenceEquals(setting, NavigationDebugGeometryEdgeDisabledColor) ||
        ReferenceEquals(setting, NavigationDebugGeometryFaceDisabledColor) ||
        ReferenceEquals(setting, NavigationDebugLinkConnectionColor) ||
        ReferenceEquals(setting, NavigationDebugLinkConnectionDisabledColor) ||
        ReferenceEquals(setting, NavigationDebugEdgeConnections) ||
        ReferenceEquals(setting, NavigationDebugEdgeLines) ||
        ReferenceEquals(setting, NavigationDebugGeometryFaceRandomColor) ||
        ReferenceEquals(setting, NavigationDebugLinkConnections) ||
        ReferenceEquals(setting, AvoidanceDebugAgentsRadiusColor) ||
        ReferenceEquals(setting, AvoidanceDebugObstaclesRadiusColor) ||
        ReferenceEquals(setting, AvoidanceDebugStaticFacePushInColor) ||
        ReferenceEquals(setting, AvoidanceDebugStaticEdgePushInColor) ||
        ReferenceEquals(setting, AvoidanceDebugStaticFacePushOutColor) ||
        ReferenceEquals(setting, AvoidanceDebugStaticEdgePushOutColor) ||
        ReferenceEquals(setting, AvoidanceDebugAgentsRadius) ||
        ReferenceEquals(setting, AvoidanceDebugObstaclesRadius) ||
        ReferenceEquals(setting, AvoidanceDebugObstaclesStatic) ||
        ReferenceEquals(setting, NavigationDebugAgentPaths) ||
        ReferenceEquals(setting, NavigationDebugAgentPathColor) ||
        ReferenceEquals(setting, NavigationDebugAgentPathPointSize) ||
        ReferenceEquals(setting, DebugCollisionShapeColor) ||
        ReferenceEquals(setting, DebugCollisionDrawOutlines) ||
        ReferenceEquals(setting, DebugCollisionContactColor) ||
        ReferenceEquals(setting, DebugCollisionMaxContacts) ||
        ReferenceEquals(setting, LineBreakingStrictness) ||
        ReferenceEquals(setting, TextDriver) ||
        ReferenceEquals(setting, LocaleTest) ||
        ReferenceEquals(setting, LocaleResourceRemaps) ||
        ReferenceEquals(setting, LocaleFallback) ||
        ReferenceEquals(setting, RootNodeAutoTranslate) ||
        ReferenceEquals(setting, RootNodeLayoutDirection) ||
        ReferenceEquals(setting, ForceRightToLeftLayoutDirection) ||
        ReferenceEquals(setting, PhysicsInterpolation) ||
        ReferenceEquals(setting, PhysicsObjectPicking) ||
        ReferenceEquals(setting, PseudolocalizationEnabled) ||
        ReferenceEquals(setting, PseudolocalizationReplaceWithAccents) ||
        ReferenceEquals(setting, PseudolocalizationDoubleVowels) ||
        ReferenceEquals(setting, PseudolocalizationFakeBIDI) ||
        ReferenceEquals(setting, PseudolocalizationOverride) ||
        ReferenceEquals(setting, PseudolocalizationExpansionRatio) ||
        ReferenceEquals(setting, PseudolocalizationPrefix) ||
        ReferenceEquals(setting, PseudolocalizationSuffix) ||
        ReferenceEquals(setting, PseudolocalizationSkipPlaceholders) ||
        ReferenceEquals(setting, IgnoreJoypadOnUnfocusedApplication) ||
        ReferenceEquals(setting, InputUIFocusNext) ||
        ReferenceEquals(setting, InputUIFocusPrev) ||
        ReferenceEquals(setting, InputUILeft) ||
        ReferenceEquals(setting, InputUIUp) ||
        ReferenceEquals(setting, InputUIRight) ||
        ReferenceEquals(setting, InputUIDown) ||
        ReferenceEquals(setting, InputUIHome) ||
        ReferenceEquals(setting, InputUIEnd) ||
        ReferenceEquals(setting, InputUISelect) ||
        ReferenceEquals(setting, InputUIPageUp) ||
        ReferenceEquals(setting, InputUIPageDown) ||
        ReferenceEquals(setting, InputUIMenu) ||
        ReferenceEquals(setting, InputUIAccessibilityDragAndDrop) ||
        ReferenceEquals(setting, InputUIAccept) ||
        ReferenceEquals(setting, InputUICancel) ||
        ReferenceEquals(setting, InputUIColorPickerDeletePreset) ||
        ReferenceEquals(setting, InputUICloseDialog) ||
        ReferenceEquals(setting, InputUIFileDialogDelete) ||
        ReferenceEquals(setting, InputUIFileDialogUpOneLevel) ||
        ReferenceEquals(setting, InputUIFileDialogRefresh) ||
        ReferenceEquals(setting, InputUIFileDialogShowHidden) ||
        ReferenceEquals(setting, InputUIFileDialogFind) ||
        ReferenceEquals(setting, InputUIFileDialogFocusPath) ||

        ReferenceEquals(setting, SwapCancelOK) ||
        ReferenceEquals(setting, TCPConnectTimeoutSeconds) ||
        ReferenceEquals(setting, UDSConnectTimeoutSeconds) ||
        ReferenceEquals(setting, InputUITextSubmit) ||
        ReferenceEquals(setting, TextEditUndoStackMaxSize) ||
        ReferenceEquals(setting, InputUITextNewline) ||
        ReferenceEquals(setting, InputUITextCompletionQuery) ||
        ReferenceEquals(setting, InputUITextIndent) ||
        ReferenceEquals(setting, InputUITextDedent) ||
        ReferenceEquals(setting, InputUITextCompletionAccept) ||
        ReferenceEquals(setting, InputUITextCompletionReplace) ||
        ReferenceEquals(setting, InputUITextNewlineBlank) ||
        ReferenceEquals(setting, InputUITextNewlineAbove) ||

        ReferenceEquals(setting, InputUITextCaretDocumentStart) ||
        ReferenceEquals(setting, InputUITextCaretDocumentEnd) ||
        ReferenceEquals(setting, InputUITextToggleInsertMode) ||

        ReferenceEquals(setting, InputUITextSelectAll) ||
        ReferenceEquals(setting, InputUIGraphDuplicate) ||
        ReferenceEquals(setting, InputUIGraphDelete) ||
        ReferenceEquals(setting, InputUIGraphFollowLeft) ||
        ReferenceEquals(setting, InputUIGraphFollowRight) ||
        ReferenceEquals(setting, InputUICopy) ||
        ReferenceEquals(setting, InputUICut) ||
        ReferenceEquals(setting, InputUIPaste) ||
        ReferenceEquals(setting, InputUIUndo) ||
        ReferenceEquals(setting, InputUIRedo) ||
        ReferenceEquals(setting, InputUITextBackspace) ||
        ReferenceEquals(setting, InputUITextBackspaceWord) ||
        ReferenceEquals(setting, InputUITextBackspaceAllToLeft) ||
        ReferenceEquals(setting, InputUITextDelete) ||
        ReferenceEquals(setting, InputUITextDeleteWord) ||
        ReferenceEquals(setting, InputUITextDeleteAllToRight) ||
        ReferenceEquals(setting, InputUITextCaretLeft) ||
        ReferenceEquals(setting, InputUITextCaretRight) ||
        ReferenceEquals(setting, InputUITextCaretWordLeft) ||
        ReferenceEquals(setting, InputUITextCaretWordRight) ||
        ReferenceEquals(setting, InputUITextCaretLineStart) ||
        ReferenceEquals(setting, InputUITextCaretLineEnd) ||
        ReferenceEquals(setting, InputUITextCaretUp) ||
        ReferenceEquals(setting, InputUITextCaretDown) ||
        ReferenceEquals(setting, InputUITextCaretPageUp) ||
        ReferenceEquals(setting, InputUITextCaretPageDown) ||
        ReferenceEquals(setting, InputUISwapInputDirection) ||

        ReferenceEquals(setting, ButtonShortcutFeedbackHighlightTime) ||
        ReferenceEquals(setting, TooltipDelaySeconds) ||
        ReferenceEquals(setting, IncrementalSearchMaxIntervalMsec) ||
        ReferenceEquals(setting, DefaultScrollDeadzone) ||
        ReferenceEquals(setting, DefaultGUIDragThreshold) ||
        ReferenceEquals(setting, TooltipPositionOffset);

    private static string ResolveWithinRoot(string root, string relativePath)
    {
        var nativeRelative = relativePath.Replace('/', IOPath.DirectorySeparatorChar)
            .Replace('\\', IOPath.DirectorySeparatorChar);
        if (IOPath.IsPathRooted(nativeRelative))
            throw new UnauthorizedAccessException("A virtual path cannot contain an absolute suffix.");

        var resolved = IOPath.GetFullPath(IOPath.Combine(root, nativeRelative));
        if (TryGetRelative(root, resolved) is null)
            throw new UnauthorizedAccessException("A virtual path cannot escape its configured root.");
        return resolved;
    }

    private static string? TryGetRelative(string root, string fullPath)
    {
        var relative = IOPath.GetRelativePath(root, fullPath);
        if (relative == ".")
            return string.Empty;
        if (IOPath.IsPathRooted(relative) || relative == ".." ||
            relative.StartsWith($"..{IOPath.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            relative.StartsWith($"..{IOPath.AltDirectorySeparatorChar}", StringComparison.Ordinal))
        {
            return null;
        }

        return relative;
    }

    private static string ToVirtualPath(string prefix, string relative) =>
        relative.Length == 0 ? prefix : prefix + relative.Replace('\\', '/');

    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

    private abstract class SettingEntry
    {
        protected SettingEntry(object definition, string name, string initialSerialized, int order, bool isBasic, bool isBuiltIn)
        {
            Definition = definition;
            Name = name;
            InitialSerialized = initialSerialized;
            Order = order;
            IsBasic = isBasic;
            IsBuiltIn = isBuiltIn;
        }

        internal object Definition { get; }

        internal string Name { get; }

        internal string InitialSerialized { get; set; }

        internal int Order { get; set; }

        internal bool IsBasic { get; set; }

        internal bool IsInternal { get; set; }

        internal bool RestartIfChanged { get; set; }

        internal PropertyHint Hint { get; set; }

        internal string HintString { get; set; } = "";

        internal bool IsBuiltIn { get; }

        internal List<string> OverrideFeatures { get; } = [];

        internal abstract PropertyDescriptor CreateDescriptor();

        internal abstract List<string> ValidateAndFindOverrides(ConfigFile document, IReadOnlyList<string> names);

        internal abstract void RemoveStoredValues(ConfigFile document);

        internal abstract void RemoveRedundantBaseValue(ConfigFile document);

        internal string? GetActiveOverride(IReadOnlySet<string> builtInFeatures, IReadOnlySet<string> customFeatures) =>
            OverrideFeatures.FirstOrDefault(feature =>
                builtInFeatures.Contains(feature) || customFeatures.Contains(feature)) ??
            (ReferenceEquals(Definition, FlushSTDOUTOnPrint) &&
                (builtInFeatures.Contains("debug") || customFeatures.Contains("debug")) ? "debug" : null);

        internal void ReloadOverrides(ConfigFile document, IReadOnlyList<string> names)
        {
            OverrideFeatures.Clear();
            OverrideFeatures.AddRange(ValidateAndFindOverrides(document, names));
        }
    }

    private sealed class SettingEntry<T> : SettingEntry
        where T : notnull
    {
        private readonly Dictionary<string, ConfigKey<T>> _overrideKeys = new(StringComparer.OrdinalIgnoreCase);

        internal SettingEntry(ProjectSetting<T> setting, int order, bool isBasic, bool isBuiltIn)
            : base(setting, setting.Name, setting.DefaultSerialized, order, isBasic, isBuiltIn)
        {
            BaseKey = CreateConfigKey(setting.Name, setting.JSONTypeInfo);
        }

        private ProjectSetting<T> Setting => (ProjectSetting<T>)Definition;

        internal ConfigKey<T> BaseKey { get; }

        internal ConfigKey<T> GetOverrideKey(string feature)
        {
            if (_overrideKeys.TryGetValue(feature, out var key))
                return key;

            key = CreateConfigKey($"{Name}.{feature}", Setting.JSONTypeInfo);
            _overrideKeys.Add(feature, key);
            return key;
        }

        internal override PropertyDescriptor CreateDescriptor() =>
            new PropertyDescriptor<ProjectSettingsRegistry, T>(
                Name,
                owner => owner.GetCore(Setting),
                (owner, value) => owner.SetCore(Setting, value),
                owner => owner.GetInitialValue(Setting))
            {
                Hint = Hint,
                HintString = HintString
            };

        internal override List<string> ValidateAndFindOverrides(ConfigFile document, IReadOnlyList<string> names)
        {
            Setting.ValidateSerialized(document.TryGetSerializedValue(BaseKey, out var baseValue)
                ? baseValue
                : Setting.DefaultSerialized);

            var features = new List<string>();
            var prefix = Name + ".";
            foreach (var name in names)
            {
                if (!name.StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                var persistedFeature = name[prefix.Length..];
                var feature = NormalizeFeature(persistedFeature);
                if (!StringComparer.Ordinal.Equals(persistedFeature, feature))
                    throw new FormatException($"Project setting '{Name}' feature override '{persistedFeature}' must use lowercase.");
                if (features.Contains(feature, StringComparer.OrdinalIgnoreCase))
                    throw new FormatException($"Project setting '{Name}' contains duplicate feature override '{feature}'.");

                var key = GetOverrideKey(feature);
                if (!document.TryGetSerializedValue(key, out var serialized))
                    continue;
                Setting.ValidateSerialized(serialized);
                features.Add(feature);
            }

            return features;
        }

        internal override void RemoveStoredValues(ConfigFile document)
        {
            document.SetSerializedValue(BaseKey, null);
            foreach (var feature in OverrideFeatures)
                document.SetSerializedValue(GetOverrideKey(feature), null);
        }

        internal override void RemoveRedundantBaseValue(ConfigFile document)
        {
            if (document.TryGetSerializedValue(BaseKey, out var value) &&
                StringComparer.Ordinal.Equals(value, InitialSerialized))
            {
                document.SetSerializedValue(BaseKey, null);
            }
        }
    }
}

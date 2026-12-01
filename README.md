<p align="right">English · <a href="README.ru.md">Русский</a> · <a href="README.zh-CN.md">简体中文</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (BR)</a></p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark) and (max-width: 480px)" srcset="docs/design/assets/sprite/logo-compact-dark.svg">
    <source media="(prefers-color-scheme: light) and (max-width: 480px)" srcset="docs/design/assets/sprite/logo-compact-light.svg">
    <source media="(prefers-color-scheme: dark)" srcset="docs/design/assets/sprite/logo-primary-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="docs/design/assets/sprite/logo-primary-light.svg">
    <img alt="Electron2D - Agent-native cross-platform 2D game engine" src="docs/design/assets/sprite/logo-primary-light.svg" width="640" height="148">
  </picture>
</h1>

<p align="center">
  <a href="#installation"><img alt="Required .NET version" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2FElectron2D.csproj&amp;query=substring-after%28%2FProject%2FPropertyGroup%2FTargetFramework%5Bnot%28%40Condition%29%5D%5B1%5D%2C+%27net%27%29&amp;label=.NET&amp;suffix=+SDK&amp;color=brightgreen" height="28"></a>
  <a href="#license"><img alt="Engine license" src="https://img.shields.io/badge/dynamic/regex?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2Flicence%2FElectron2D-LICENSE.txt&amp;search=%5E%5Cs%2A%28%5CS%2B%29%5Cs%2BLicense&amp;replace=%241&amp;label=License&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/releases"><img alt="Latest published release" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fgithub.com%2Fedwardgushchin%2FElectron2D%2Freleases.atom&amp;query=concat%28substring-after%28string%28%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%5B1%5D%2F%2A%5Blocal-name%28%29%3D%22link%22%5D%2F%40href%29%5B1%5D%29%2C+%22%2Ftag%2F%22%29%2C+substring%28%22no+releases%22%2C+1+div+not%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%29%29%29&amp;label=Release&amp;color=brightgreen" height="28"></a>
</p>

<p align="center">
  <a href="https://github.com/edwardgushchin/Electron2D/commits/main"><img alt="Last commit on main" src="https://img.shields.io/github/last-commit/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Last+commit&amp;display_timestamp=committer&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Automated build status" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Build&amp;nameFilter=Build" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Tests (GitHub Actions)" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Tests&amp;nameFilter=Tests" height="28"></a>
</p>

<p align="center">
  <a href="#quick-start">Get started</a> ·
  <a href="#philosophy">Philosophy</a> ·
  <a href="#features">Features</a> ·
  <a href="#platforms">Platforms</a> ·
  <a href="#documentation">Documentation</a> ·
  <a href="#feedback-and-contributing">Contribute</a>
</p>

<p align="center">⭐ <a href="https://github.com/edwardgushchin/Electron2D">Star us on GitHub</a> - it motivates us a lot!</p>

<a id="about"></a>

## <img src="docs/design/assets/sprite/readme-about.svg" width="24" height="28" align="absmiddle" alt=""> About

Electron2D is a **free and open-source cross-platform 2D engine written in C# for developers and AI agents to build games together**.

Build game worlds and mechanics with familiar .NET tools, on your own or with a coding assistant.

<a id="philosophy"></a>

## Philosophy

Electron2D is built around a **tree of nodes — a node-tree**. A node can represent a character, an image, a sound source, a timer or a UI element. Combining nodes defines the structure of a game object; the engine provides the active hierarchy's lifecycle, frame processing and input.

For example, a character can consist of these parts:

```text
Player (CharacterBody)
├── Sprite
├── CollisionShape
├── AudioStreamPlayer
└── Timer
```

The character's movement and collisions, visuals, sound and timer are divided between nodes. You can replace the visuals, add a weapon or change the sound while keeping the rest of the structure. The tree makes the object's composition visible and helps separate the responsibilities of its parts.

A branch of the tree can become a **reusable scene**, saved and instantiated in different parts of the game. A scene can be a button, a weapon, an enemy or an entire level. Small scenes combine into larger game systems.

Three principles complement this approach:

- **Standard, strongly typed C#.** Game logic uses .NET classes, properties and events. Familiar IDE tools help catch type errors, explore the API and change code.
- **A focus on 2D.** Scenes, cameras, graphics, physics and tools are designed around the needs of two-dimensional games.
- **One project for humans and agents.** The architecture is designed for working with the same scenes, resources and code through shared editing, build, run and result-verification operations.

<a id="features"></a>

## <img src="docs/design/assets/sprite/readme-features.svg" width="24" height="28" align="absmiddle" alt=""> Features

Scenes and game logic are created in C#. The following tools support the other parts of your game.

### Worlds, visuals and game mechanics

- **[Scenes and levels](docs/domains/scene.md).** Build characters, items and levels from node hierarchies; save and instantiate scenes again. Events, groups, timers and deferred calls support game logic.
- **[C# scripts](docs/components/scripting.md).** Attach compiled scripts to nodes and save them as resources alongside scenes. Code changes require a rebuild.
- **[Graphics and cameras](docs/domains/rendering.md).** Sprites and atlases, shapes and text, parallax, clipping and independent viewports support game worlds, minimaps and multiple camera views.
- **[Images](docs/components/images.md) and [textures](docs/components/compressed-textures.md).** Load PNG, WebP, SVG and HDR EXR images. Texture formats include DDS, KTX2 and Basis.
- **[Shaders and effects](docs/components/shader-materials.md).** HLSL/GLSL materials, [visual shader graphs](docs/components/visual-shaders.md), lighting, shadows, HDR and CPU/GPU particles let you define the appearance of objects and environments.
- **[Maps](docs/components/tiles.md) and [geometry](docs/components/meshes.md).** Square, isometric and hexagonal grids, animated tiles, terrain connections, collision and navigation layers. Meshes can be generated procedurally and drawn as many instances.
- **[Animation](docs/components/scene-animation.md).** Frame and property animation, Bézier curves, tweens, blending and state machines; [skeletons and IK](docs/components/skeletal-animation.md) support bones and character deformation.
- **[2D physics on CPU and GPU](docs/domains/physics.md).** CPU and independent GPU backends provide rigid bodies, controllable characters, trigger areas, forces, joints and springs. Ray and shape queries help inspect surroundings and collisions.
- **[Pathfinding](docs/domains/navigation.md).** A-star on graphs or grids, navigation regions and links, navigation baking from geometry, path following and obstacle avoidance support character movement.

### Interface and player interaction

- **[UI and text](docs/domains/scene.md).** Build menus, HUDs, inventories and dialogs from buttons, lists, trees, containers and text fields. Themes, scrolling, text/code editors, rich text, Unicode, bidirectional layout and font fallbacks are available.
- **[Input](docs/domains/input.md) and [windows](docs/domains/display.md).** Keyboard, mouse, touch, controllers, action mappings and IME input. Windowed and fullscreen modes, scaling, multiple windows and embedded or native popups. [Pen input](docs/components/input-runtime.md) includes pressure, tilt and eraser state. [MIDI input](docs/components/midi-input.md) is available on Windows and desktop Linux.
- **System integration.** Use the [system file picker on Windows or the file portal on Linux](docs/components/native-file-portal.md). [Native menus](docs/components/native-menus.md) are available on Windows.
- **[Audio](docs/domains/audio.md) and [video](docs/components/video-playback.md).** Positional audio, buses, mixing, effects, microphone input and procedural streams; Ogg Theora playback with audio. [Movie recording](docs/components/movie-writing.md) saves frames and audio to PNG/WAV, AVI or OGV without a real-time constraint.
- **[Localization](docs/domains/localization.md) and [accessibility](docs/components/accessibility.md).** Translations, contexts, plural forms, PO/MO catalogs and localized resources. Linux AT-SPI exposes UI semantics and supports actions, text and scrolling; other platform adapters remain in development.

### Resources, networking and developer tools

- **[Resources and scene saving](docs/domains/resources.md).** Typed and background loading, scenes saved with their resources, and [PCK/ZIP packs](docs/components/resource-packs.md). Images, gradients, curves and noise textures provide building blocks for procedural content.
- **[Files, settings and background tasks](docs/domains/core.md).** JSON/XML, configuration files and file I/O support settings and saved-game data. Compression, encryption, ZIP archives, math, random generation, worker threads and runtime diagnostics are available.
- **[Networking and multiplayer](docs/domains/networking.md).** TCP/UDP, TLS/DTLS, HTTP/HTTPS, WebSocket, ENet and WebRTC. Networked game objects can use RPC, node authority, spawning and [property replication](docs/components/scene-replication.md).
- **[GPU compute and low-level graphics](docs/components/local-compute.md).** RenderingDevice provides buffers, textures, compute and graphics pipelines for custom GPU algorithms and procedural data processing.
- **[Shared project and result verification](docs/components/project-jobs.md).** Shared unsaved scenes and C# code, change history, immutable snapshot builds/runs and capture of real frames. The current profile requires Linux; capture needs a native window and renderer.

Shader materials, GPU particles, lighting with shadows and HDR require the GPU renderer. Support depends on the platform and selected backend; exact capabilities and limits are documented in the links above and the [platform report](docs/platform-verification.md).

<a id="agent-support"></a>

## Agent providers and clients

A bounded editor integration workflow with Codex CLI has been verified on Linux. Support for other clients is in development; current capabilities and plans are listed in the [support matrix](docs/components/project-agent.md#provider-and-client-support).

Ordinary development and game builds do not require an agent.

<a id="quick-start"></a>

## <img src="docs/design/assets/sprite/readme-quick-start.svg" width="24" height="28" align="absmiddle" alt=""> Quick start

<a id="installation"></a>

Use Windows x64, PowerShell and the x64 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Choose a short, empty working directory you can write to, such as `C:\e2d`. This leaves room for long paths in the Git checkout and build. Create a console project, then choose one of the two ways to add Electron2D. Both need access to NuGet.org.

```powershell
dotnet new console --framework net10.0 --output FirstGame --no-restore
```

### Use NuGet packages

From the same working directory, enter `FirstGame` and add the published [Electron2D](https://www.nuget.org/packages/Electron2D/0.2.0-alpha) and [Electron2D.Windows](https://www.nuget.org/packages/Electron2D.Windows/0.2.0-alpha) packages at version `0.2.0-alpha`.

```powershell
cd FirstGame
dotnet add package Electron2D --version 0.2.0-alpha --no-restore
dotnet add package Electron2D.Windows --version 0.2.0-alpha --no-restore
dotnet restore -r win-x64 --source https://api.nuget.org/v3/index.json -warnaserror:NU1603
```

### Build from Git

Install Git, Python 3.12 with pip, CMake 4.x, Ninja, a native Windows Perl such as Strawberry Perl, and Visual Studio Build Tools with the **Desktop development with C++** workload and Windows SDK. The build also downloads pinned sources from GitHub. Open an x64 Developer PowerShell with these tools on `PATH`. From the directory that contains `FirstGame`, clone `main` next to it and enter the clone.

```powershell
git clone -c core.longpaths=true --branch main --single-branch https://github.com/edwardgushchin/Electron2D.git
cd Electron2D
```

From the root of the clone, install the pinned Python dependency, restore the clone’s SDL package and build the Windows x64 native libraries. Pack the managed engine and the Windows x64 native libraries into the same local feed. Both packages use the local version `0.0.0-quickstart`.

```powershell
python -m pip install --require-hashes -r tools/native/requirements-windows.txt
dotnet restore Electron2D.csproj -r win-x64 -p:Electron2DBuildNativeFromSource=true
$sdl = dotnet msbuild Electron2D.csproj -getProperty:PkgSDL3-CS_Windows -p:RuntimeIdentifier=win-x64 -p:Electron2DBuildNativeFromSource=true
python -B tools/native/build_windows.py win-x64 (Join-Path $sdl 'runtimes/win-x64/native/SDL3.dll') bin/native-artifacts
dotnet pack Electron2D.csproj -c Release -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
dotnet pack tools/native/Native.csproj -c Release -p:NativePackagePlatform=Windows -p:NativePackageRIDs=win-x64 -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
```

From the root of the clone, switch back to `FirstGame`. Add the two local package versions and restore from the local feed and NuGet.org. Restore uses a project-local package directory so this build stays separate from the global cache.

```powershell
cd ../FirstGame
dotnet add package Electron2D --version 0.0.0-quickstart --no-restore
dotnet add package Electron2D.Windows --version 0.0.0-quickstart --no-restore
dotnet restore -r win-x64 --source ../Electron2D/bin/quickstart-feed --source https://api.nuget.org/v3/index.json --packages ./.packages -warnaserror:NU1603
```

<a id="examples"></a>

### Write the game

Replace `FirstGame/Program.cs` with this code for either setup. The robot is drawn from rectangles, so the project needs no asset files.

```csharp
using Electron2D;

using var window = new Window
{
    Title = "Electron2D Quick Start",
    Size = new(640, 360),
    Unresizable = true
};
window.Ready += _ => RenderingServer.SetDefaultClearColor(Color.FromHTML("#192337"));
window.AddChild(new Robot { Position = new(320, 180) });
Engine.MaxFPS = 60;
return Engine.Run(window);

sealed class Robot : Entity
{
    protected override void OnReady()
    {
        ProcessEnabled = true;
        Draw += DrawRobot;
    }

    protected override void OnProcess(double delta)
    {
        var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        var next = Position + direction.Normalized() * (160f * (float)delta);
        Position = next.Clamp(new Vector2(30, 42), new Vector2(610, 318));
    }

    private static void DrawRobot(CanvasItem canvas)
    {
        var shell = Color.FromHTML("#72E2CA");
        var face = Color.FromHTML("#192337");
        canvas.DrawRect(new(-2, -36, 4, 14), shell);
        canvas.DrawRect(new(-5, -40, 10, 7), Color.FromHTML("#FFD166"));
        canvas.DrawRect(new(-26, -24, 52, 50), shell);
        canvas.DrawRect(new(-15, -12, 8, 9), face);
        canvas.DrawRect(new(7, -12, 8, 9), face);
        canvas.DrawRect(new(-9, 8, 18, 4), face);
        canvas.DrawRect(new(-20, 26, 10, 10), shell);
        canvas.DrawRect(new(10, 26, 10, 10), shell);
    }
}
```

<a id="use-electron2d-in-your-game"></a>

### Run the game

From `FirstGame`, run the project for Windows x64. An Electron2D window opens at 640 × 360. Focus the window and use the arrow keys to move the robot.

```powershell
dotnet run -r win-x64 --no-restore
```

<a id="platforms"></a>

## <img src="docs/design/assets/sprite/readme-platforms.svg" width="24" height="28" align="absmiddle" alt=""> Platforms

| Platform | Current verification status |
| --- | --- |
| Windows | Automated checks; visual acceptance is not yet complete |
| Linux | Window, input and rendering verified on x64; automated checks on ARM64 |
| macOS | Automated checks; visual acceptance is not yet complete |
| Android | Startup, scene and touch controls verified on an ARM64 phone |
| Android TV | Startup and remote controls verified on one 32-bit TV |
| iOS | Native-library checks in simulators; rendering and physical devices are not yet verified |
| tvOS | Native-library checks in simulators; rendering and physical devices are not yet verified |
| Web | Example and input verified in local Chrome |

Exact configurations and limits are listed in the [platform report](docs/platform-verification.md).

<a id="development"></a>

## <img src="docs/design/assets/sprite/readme-development.svg" width="24" height="28" align="absmiddle" alt=""> Project status

**Alpha:** the public API is evolving and may change between releases.

Games can be created in C#. The visual editor is in development; available workflows are described in the [editor documentation](docs/components/project-jobs.md).

<a id="documentation"></a>

## <img src="docs/design/assets/sprite/readme-documentation.svg" width="24" height="28" align="absmiddle" alt=""> Documentation

- [Subsystem guides](docs/README.md)
- [API reference](docs/inventory.md)
- [Shader preparation](tools/shaders/README.md)

<a id="feedback-and-contributing"></a>

## <img src="docs/design/assets/sprite/readme-contributing.svg" width="24" height="28" align="absmiddle" alt=""> Contributing

Report bugs and suggest features in [GitHub Issues](https://github.com/edwardgushchin/Electron2D/issues). Include a minimal example, engine version and system details in bug reports.

<a id="contributors"></a>

The contribution process is described in the [contributor guide](CONTRIBUTING.md).

<a id="license"></a>

## <img src="docs/design/assets/sprite/readme-license.svg" width="24" height="28" align="absmiddle" alt=""> License

[MIT](licence/Electron2D-LICENSE.txt). You can use the engine in open-source and commercial projects. Third-party licenses are in the [licence directory](licence).

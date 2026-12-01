<p align="right"><a href="README.md">English</a> · <a href="README.ru.md">Русский</a> · 简体中文 · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (BR)</a></p>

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
  <a href="#installation"><img alt="构建所需的 .NET 版本" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2FElectron2D.csproj&amp;query=substring-after%28%2FProject%2FPropertyGroup%2FTargetFramework%5Bnot%28%40Condition%29%5D%5B1%5D%2C+%27net%27%29&amp;label=.NET&amp;suffix=+SDK&amp;color=brightgreen" height="28"></a>
  <a href="#license"><img alt="引擎许可证" src="https://img.shields.io/badge/dynamic/regex?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2Flicence%2FElectron2D-LICENSE.txt&amp;search=%5E%5Cs%2A%28%5CS%2B%29%5Cs%2BLicense&amp;replace=%241&amp;label=%E8%AE%B8%E5%8F%AF%E8%AF%81&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/releases"><img alt="最新发布版本" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fgithub.com%2Fedwardgushchin%2FElectron2D%2Freleases.atom&amp;query=concat%28substring-after%28string%28%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%5B1%5D%2F%2A%5Blocal-name%28%29%3D%22link%22%5D%2F%40href%29%5B1%5D%29%2C+%22%2Ftag%2F%22%29%2C+substring%28%22%E6%9A%82%E6%97%A0%E7%89%88%E6%9C%AC%22%2C+1+div+not%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%29%29%29&amp;label=%E7%89%88%E6%9C%AC&amp;color=brightgreen" height="28"></a>
</p>

<p align="center">
  <a href="https://github.com/edwardgushchin/Electron2D/commits/main"><img alt="main 分支的最近提交" src="https://img.shields.io/github/last-commit/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%E6%9C%80%E5%90%8E%E6%8F%90%E4%BA%A4&amp;display_timestamp=committer&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="自动构建状态" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%E6%9E%84%E5%BB%BA&amp;nameFilter=Build" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="测试 (GitHub Actions)" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%E6%B5%8B%E8%AF%95&amp;nameFilter=Tests" height="28"></a>
</p>

<p align="center">
  <a href="#quick-start">开始使用</a> ·
  <a href="#philosophy">设计理念</a> ·
  <a href="#features">功能</a> ·
  <a href="#platforms">平台</a> ·
  <a href="#documentation">文档</a> ·
  <a href="#feedback-and-contributing">参与</a>
</p>

<p align="center">⭐ <a href="https://github.com/edwardgushchin/Electron2D">在 GitHub 上为我们点亮 Star</a> - 这会给我们很大的动力！</p>

<a id="about"></a>

## <img src="docs/design/assets/sprite/readme-about.svg" width="24" height="28" align="absmiddle" alt=""> 关于项目

Electron2D 是一款**开源、跨平台的 C# 2D 游戏引擎，供开发者与 AI 智能体共同开发游戏**。

使用熟悉的 .NET 工具创作游戏世界和玩法，可以独立开发，也可以与编程助手协作。

<a id="philosophy"></a>

## 设计理念

Electron2D 以**节点树 — node-tree** 为基础。节点可以表示角色、图像、声源、计时器或界面元素。组合节点即可定义游戏对象的组成；引擎负责活动层级的生命周期、帧处理和输入。

例如，一个角色可以由以下部分组成：

```text
Player (CharacterBody)
├── Sprite
├── CollisionShape
├── AudioStreamPlayer
└── Timer
```

角色的移动与碰撞、图像、声音和计时器分别由不同节点承担。你可以替换外观、添加武器或修改声音，同时保留其余结构。节点树让对象的组成清晰可见，也有助于划分各部分的职责。

树中的一个分支可以保存为**可复用的场景**，并在游戏的不同位置创建实例。场景可以是按钮、武器、敌人，也可以是完整关卡。小场景组合成更大的游戏系统。

这一方式还遵循三个原则：

- **常规的强类型 C#。** 游戏逻辑使用 .NET 的类、属性和事件。熟悉的 IDE 工具可以帮助发现类型错误、了解 API 和修改代码。
- **专注于 2D。** 场景、摄像机、图形、物理和工具围绕二维游戏的需求设计。
- **开发者与智能体共享一个项目。** 架构旨在让双方通过共同的编辑、构建、运行和结果验证操作，处理同一套场景、资源与代码。

<a id="features"></a>

## <img src="docs/design/assets/sprite/readme-features.svg" width="24" height="28" align="absmiddle" alt=""> 功能

场景和游戏逻辑使用 C# 创建。其他任务可以使用以下工具。

### 世界、画面与游戏机制

- **[场景与关卡](docs/domains/scene.md)。** 通过节点层级组合角色、物品和关卡；保存场景并再次创建实例。事件、分组、计时器和延迟调用可用于组织逻辑。
- **[C# 脚本](docs/components/scripting.md)。** 可将编译后的脚本附加到节点，并作为资源与场景一起保存。修改代码后需要重新构建。
- **[图形与摄像机](docs/domains/rendering.md)。** 精灵与图集、图形与文字、视差、裁剪和独立视口，可用于游戏世界、小地图和多摄像机画面。
- **[图像](docs/components/images.md)与[纹理](docs/components/compressed-textures.md)。** 可加载 PNG、WebP、SVG 和 HDR EXR 图像，支持 DDS、KTX2 和 Basis 纹理格式。
- **[着色器与特效](docs/components/shader-materials.md)。** HLSL/GLSL 材质、[可视化着色器图](docs/components/visual-shaders.md)、光照、阴影、HDR 和 CPU/GPU 粒子，可用于定制对象与环境的外观。
- **[地图](docs/components/tiles.md)与[几何体](docs/components/meshes.md)。** 方形、等距和六边形网格、动画图块、地形连接、碰撞层与导航层。网格可以通过程序生成，并以多个实例绘制。
- **[动画](docs/components/scene-animation.md)。** 逐帧与属性动画、贝塞尔曲线、补间、混合和状态机；[骨骼与 IK](docs/components/skeletal-animation.md)用于骨骼控制与角色变形。
- **[CPU 与 GPU 上的 2D 物理](docs/domains/physics.md)。** CPU 与独立 GPU 后端提供刚体、可控制角色、触发区域、力、关节和弹簧。射线与形状查询可用于检测周围环境和碰撞。
- **[寻路](docs/domains/navigation.md)。** 图与网格上的 A-star、导航区域与连接、从几何体烘焙导航、路径跟随和避障，可用于游戏角色移动。

### 界面与玩家交互

- **[界面与文本](docs/domains/scene.md)。** 使用按钮、列表、树、容器和文本框组合菜单、HUD、背包与对话界面。提供主题、滚动、文本和代码编辑器、富文本、Unicode、双向排版及后备字体。
- **[输入](docs/domains/input.md)与[窗口](docs/domains/display.md)。** 键盘、鼠标、触摸、手柄、动作映射和 IME 输入。支持窗口与全屏模式、缩放、多窗口，以及嵌入式或原生弹出窗口。 [触控笔输入](docs/components/input-runtime.md)支持压力、倾斜和橡皮擦状态。Windows 和桌面 Linux 支持 [MIDI 输入](docs/components/midi-input.md)。
- **系统集成。** [文件选择](docs/components/native-file-portal.md)可使用 Windows 系统对话框或 Linux 文件门户。Windows 支持[原生菜单](docs/components/native-menus.md)。
- **[音频](docs/domains/audio.md)与[视频](docs/components/video-playback.md)。** 位置音效、音频总线、混音、效果、麦克风和程序化音频流；播放带声音的 Ogg Theora 视频。[影片录制](docs/components/movie-writing.md)可不受实时速度限制，将画面与声音保存为 PNG/WAV、AVI 或 OGV。
- **[本地化](docs/domains/localization.md)与[无障碍](docs/components/accessibility.md)。** 翻译、上下文、复数形式、PO/MO 目录和本地化资源。Linux AT-SPI 提供界面语义，并支持操作、文本和滚动；其他平台适配器仍在开发中。

### 资源、网络与开发工具

- **[资源与场景保存](docs/domains/resources.md)。** 类型化加载、后台加载、将场景与资源一同保存，以及 [PCK/ZIP 资源包](docs/components/resource-packs.md)。图像、渐变、曲线和噪声纹理可作为程序化内容的基础。
- **[文件、设置与后台任务](docs/domains/core.md)。** JSON/XML、配置文件与文件输入输出，可用于设置和游戏存档数据。提供压缩、加密、ZIP 归档、数学、随机数、工作线程和运行时诊断。
- **[网络与多人游戏](docs/domains/networking.md)。** TCP/UDP、TLS/DTLS、HTTP/HTTPS、WebSocket、ENet 和 WebRTC。联网游戏对象可以使用 RPC、节点权限、对象生成和[属性复制](docs/components/scene-replication.md)。
- **[GPU 计算与底层图形](docs/components/local-compute.md)。** RenderingDevice 提供缓冲区、纹理、计算管线和图形管线，可用于自定义 GPU 算法与程序化数据处理。
- **[共享项目与结果验证](docs/components/project-jobs.md)。** 共享未保存的场景和 C# 代码、变更历史、不可变快照的构建与运行，以及真实帧捕获。当前配置要求 Linux；捕获需要原生窗口和渲染器。

着色器材质、GPU 粒子、带阴影的光照和 HDR 需要 GPU 渲染器。支持范围取决于平台和所选后端；确切能力与限制见以上链接及[平台报告](docs/platform-verification.md)。

<a id="agent-support"></a>

## 智能体提供商与客户端

已在 Linux 上验证编辑器与 Codex CLI 集成的有限工作流程。其他客户端的支持仍在开发；当前能力与计划列于[支持表](docs/components/project-agent.md#provider-and-client-support)。

常规开发和游戏构建无需智能体。

<a id="quick-start"></a>

## <img src="docs/design/assets/sprite/readme-quick-start.svg" width="24" height="28" align="absmiddle" alt=""> 快速开始

<a id="installation"></a>

请使用 Windows x64、PowerShell 和 x64 版 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。请选择路径较短的空目录作为工作目录，并确保有写入权限，例如 `C:\e2d`。这样可以给克隆和构建生成的长路径留出余量。在该目录中创建控制台项目，再任选一种方式接入 Electron2D。两种方式都需要访问 NuGet.org。

```powershell
dotnet new console --framework net10.0 --output FirstGame --no-restore
```

### 从 NuGet 安装

在同一工作目录下进入 `FirstGame`，添加已发布的 [Electron2D](https://www.nuget.org/packages/Electron2D/0.2.0-alpha) 和 [Electron2D.Windows](https://www.nuget.org/packages/Electron2D.Windows/0.2.0-alpha) 包，版本均为 `0.2.0-alpha`。

```powershell
cd FirstGame
dotnet add package Electron2D --version 0.2.0-alpha --no-restore
dotnet add package Electron2D.Windows --version 0.2.0-alpha --no-restore
dotnet restore -r win-x64 --source https://api.nuget.org/v3/index.json -warnaserror:NU1603
```

### 从 Git 源码构建

安装 Git、带 pip 的 Python 3.12、CMake 4.x、Ninja、Windows 原生 Perl（例如 Strawberry Perl），以及包含 **使用 C++ 的桌面开发** 工作负载和 Windows SDK 的 Visual Studio Build Tools。构建过程还会从 GitHub 下载锁定版本的源码。打开 x64 Developer PowerShell，确保这些工具都在 `PATH` 中。从包含 `FirstGame` 的目录把 `main` 分支克隆到项目旁边，再进入克隆目录。

```powershell
git clone -c core.longpaths=true --branch main --single-branch https://github.com/edwardgushchin/Electron2D.git
cd Electron2D
```

在克隆根目录中，安装锁定版本的 Python 依赖，还原该克隆所用的 SDL 包，并构建 Windows x64 原生库。将引擎和原生库打包到同一个本地包源，两个包都使用本地版本号 `0.0.0-quickstart`。

```powershell
python -m pip install --require-hashes -r tools/native/requirements-windows.txt
dotnet restore Electron2D.csproj -r win-x64 -p:Electron2DBuildNativeFromSource=true
$sdl = dotnet msbuild Electron2D.csproj -getProperty:PkgSDL3-CS_Windows -p:RuntimeIdentifier=win-x64 -p:Electron2DBuildNativeFromSource=true
python -B tools/native/build_windows.py win-x64 (Join-Path $sdl 'runtimes/win-x64/native/SDL3.dll') bin/native-artifacts
dotnet pack Electron2D.csproj -c Release -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
dotnet pack tools/native/Native.csproj -c Release -p:NativePackagePlatform=Windows -p:NativePackageRIDs=win-x64 -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
```

从克隆根目录回到 `FirstGame`。添加这两个本地版本的包，并从本地包源和 NuGet.org 还原依赖。还原时使用项目内的包目录，使此构建与全局缓存分开。

```powershell
cd ../FirstGame
dotnet add package Electron2D --version 0.0.0-quickstart --no-restore
dotnet add package Electron2D.Windows --version 0.0.0-quickstart --no-restore
dotnet restore -r win-x64 --source ../Electron2D/bin/quickstart-feed --source https://api.nuget.org/v3/index.json --packages ./.packages -warnaserror:NU1603
```

<a id="examples"></a>

### 编写游戏

无论选择哪种安装方式，都将 `FirstGame/Program.cs` 的内容替换为以下代码。机器人由矩形绘制，项目无需额外的资源文件。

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

### 运行游戏

在 `FirstGame` 中运行 Windows x64 版项目。Electron2D 会打开一个 640 × 360 的窗口。将焦点切换到该窗口，然后按方向键移动机器人。

```powershell
dotnet run -r win-x64 --no-restore
```

<a id="platforms"></a>

## <img src="docs/design/assets/sprite/readme-platforms.svg" width="24" height="28" align="absmiddle" alt=""> 平台

| 平台 | 当前验证情况 |
| --- | --- |
| Windows | 自动化检查；视觉验收尚未完成 |
| Linux | 已在 x64 验证窗口、输入与渲染；ARM64 已执行自动化检查 |
| macOS | 自动化检查；视觉验收尚未完成 |
| Android | 已在一部 ARM64 手机上验证启动、场景和触摸控制 |
| Android TV | 已在一台 32 位电视上验证启动和遥控器控制 |
| iOS | 已在模拟器中检查原生库；渲染与真实设备尚未验证 |
| tvOS | 已在模拟器中检查原生库；渲染与真实设备尚未验证 |
| Web | 已在本地 Chrome 中验证示例与输入 |

确切配置与限制列于[平台报告](docs/platform-verification.md)。

<a id="development"></a>

## <img src="docs/design/assets/sprite/readme-development.svg" width="24" height="28" align="absmiddle" alt=""> 项目状态

**Alpha：**公共 API 仍在演进，可能在版本之间发生变化。

可以使用 C# 创建游戏。可视化编辑器仍在开发中；已有工作流程见[编辑器文档](docs/components/project-jobs.md)。

<a id="documentation"></a>

## <img src="docs/design/assets/sprite/readme-documentation.svg" width="24" height="28" align="absmiddle" alt=""> 文档

- [子系统指南](docs/README.md)
- [API 参考](docs/inventory.md)
- [着色器准备](tools/shaders/README.md)

<a id="feedback-and-contributing"></a>

## <img src="docs/design/assets/sprite/readme-contributing.svg" width="24" height="28" align="absmiddle" alt=""> 参与项目

通过 [GitHub Issues](https://github.com/edwardgushchin/Electron2D/issues) 报告问题和提出功能建议。报告问题时请附上最小示例、引擎版本与系统信息。

<a id="contributors"></a>

参与流程见[贡献指南](CONTRIBUTING.md)。

<a id="license"></a>

## <img src="docs/design/assets/sprite/readme-license.svg" width="24" height="28" align="absmiddle" alt=""> 许可证

[MIT](licence/Electron2D-LICENSE.txt)。可用于开源和商业项目。第三方许可证位于 [licence 目录](licence)。

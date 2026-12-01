<p align="right"><a href="README.md">English</a> · <a href="README.ru.md">Русский</a> · <a href="README.zh-CN.md">简体中文</a> · Español · <a href="README.pt-BR.md">Português (BR)</a></p>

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
  <a href="#installation"><img alt="Versión de .NET necesaria para compilar" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2FElectron2D.csproj&amp;query=substring-after%28%2FProject%2FPropertyGroup%2FTargetFramework%5Bnot%28%40Condition%29%5D%5B1%5D%2C+%27net%27%29&amp;label=.NET&amp;suffix=+SDK&amp;color=brightgreen" height="28"></a>
  <a href="#license"><img alt="Licencia del motor" src="https://img.shields.io/badge/dynamic/regex?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2Flicence%2FElectron2D-LICENSE.txt&amp;search=%5E%5Cs%2A%28%5CS%2B%29%5Cs%2BLicense&amp;replace=%241&amp;label=Licencia&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/releases"><img alt="Última versión publicada" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fgithub.com%2Fedwardgushchin%2FElectron2D%2Freleases.atom&amp;query=concat%28substring-after%28string%28%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%5B1%5D%2F%2A%5Blocal-name%28%29%3D%22link%22%5D%2F%40href%29%5B1%5D%29%2C+%22%2Ftag%2F%22%29%2C+substring%28%22sin+versiones%22%2C+1+div+not%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%29%29%29&amp;label=Versi%C3%B3n&amp;color=brightgreen" height="28"></a>
</p>

<p align="center">
  <a href="https://github.com/edwardgushchin/Electron2D/commits/main"><img alt="Último commit en main" src="https://img.shields.io/github/last-commit/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%C3%9Altimo+commit&amp;display_timestamp=committer&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Estado de la compilación automática" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Compilaci%C3%B3n&amp;nameFilter=Build" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Pruebas (GitHub Actions)" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Pruebas&amp;nameFilter=Tests" height="28"></a>
</p>

<p align="center">
  <a href="#quick-start">Empezar</a> ·
  <a href="#philosophy">Filosofía</a> ·
  <a href="#features">Funciones</a> ·
  <a href="#platforms">Plataformas</a> ·
  <a href="#documentation">Documentación</a> ·
  <a href="#feedback-and-contributing">Participar</a>
</p>

<p align="center">⭐ <a href="https://github.com/edwardgushchin/Electron2D">Danos una estrella en GitHub</a> - ¡nos motiva mucho!</p>

<a id="about"></a>

## <img src="docs/design/assets/sprite/readme-about.svg" width="24" height="28" align="absmiddle" alt=""> Acerca del proyecto

Electron2D es un **motor 2D libre y multiplataforma, escrito en C#, para crear juegos en colaboración entre desarrolladores y agentes de IA**.

Crea mundos y mecánicas de juego con las herramientas habituales de .NET, por tu cuenta o con un asistente de programación.

<a id="philosophy"></a>

## Filosofía

Electron2D se basa en un **árbol de nodos — node-tree**. Un nodo puede representar un personaje, una imagen, una fuente de sonido, un temporizador o un elemento de interfaz. Al combinar nodos defines la composición de un objeto del juego; el motor proporciona el ciclo de vida de la jerarquía activa, el procesamiento de fotogramas y la entrada.

Por ejemplo, un personaje puede constar de estas partes:

```text
Player (CharacterBody)
├── Sprite
├── CollisionShape
├── AudioStreamPlayer
└── Timer
```

El movimiento y las colisiones del personaje, su imagen, sonido y temporizador se reparten entre nodos. Puedes sustituir la parte visual, añadir un arma o cambiar el sonido conservando el resto de la estructura. El árbol permite ver la composición del objeto y separar las responsabilidades de sus partes.

Una rama del árbol puede convertirse en una **escena reutilizable**, guardarse e instanciarse en distintas partes del juego. Una escena puede ser un botón, un arma, un enemigo o un nivel completo. Las escenas pequeñas se combinan para formar sistemas de juego más grandes.

Tres principios complementan este enfoque:

- **C# convencional con tipado estático.** La lógica del juego utiliza clases, propiedades y eventos de .NET. Las herramientas habituales del IDE ayudan a detectar errores de tipos, explorar la API y modificar el código.
- **Enfoque en 2D.** Las escenas, cámaras, gráficos, física y herramientas se diseñan para las necesidades de los juegos bidimensionales.
- **Un proyecto compartido entre personas y agentes.** La arquitectura está diseñada para trabajar con las mismas escenas, recursos y código mediante operaciones comunes de edición, compilación, ejecución y verificación de resultados.

<a id="features"></a>

## <img src="docs/design/assets/sprite/readme-features.svg" width="24" height="28" align="absmiddle" alt=""> Funciones

Las escenas y la lógica del juego se crean en C#. Para las demás tareas dispones de las siguientes herramientas.

### Mundos, imagen y mecánicas de juego

- **[Escenas y niveles](docs/domains/scene.md).** Construye personajes, objetos y niveles a partir de jerarquías de nodos; guarda las escenas y vuelve a instanciarlas. Hay eventos, grupos, temporizadores y llamadas diferidas para la lógica.
- **[Scripts en C#](docs/components/scripting.md).** Adjunta scripts compilados a los nodos y guárdalos como recursos junto a las escenas. Si cambias el código, vuelve a compilar el proyecto.
- **[Gráficos y cámaras](docs/domains/rendering.md).** Sprites y atlas, formas y texto, paralaje, recorte y viewports independientes para mundos de juego, minimapas y vistas de varias cámaras.
- **[Imágenes](docs/components/images.md) y [texturas](docs/components/compressed-textures.md).** Carga imágenes PNG, WebP, SVG y EXR en HDR. Se admiten los formatos de textura DDS, KTX2 y Basis.
- **[Shaders y efectos](docs/components/shader-materials.md).** Materiales HLSL/GLSL, [grafos visuales de shaders](docs/components/visual-shaders.md), iluminación, sombras, HDR y partículas CPU/GPU permiten definir el aspecto de los objetos y del entorno.
- **[Mapas](docs/components/tiles.md) y [geometría](docs/components/meshes.md).** Cuadrículas cuadradas, isométricas y hexagonales, teselas animadas, conexiones de terreno y capas de colisión y navegación. Las mallas pueden generarse de forma procedural y dibujarse en múltiples instancias.
- **[Animación](docs/components/scene-animation.md).** Animación por fotogramas y propiedades, curvas Bézier, tweens, mezcla y máquinas de estados; los [esqueletos e IK](docs/components/skeletal-animation.md) permiten trabajar con huesos y deformar personajes.
- **[Física 2D en CPU y GPU](docs/domains/physics.md).** Un backend de CPU y un backend GPU independiente: cuerpos rígidos, personajes controlables, áreas de activación, fuerzas, articulaciones y resortes. Las consultas de rayos y formas ayudan a comprobar el entorno y las colisiones.
- **[Búsqueda de rutas](docs/domains/navigation.md).** A-star sobre grafos o cuadrículas, regiones y enlaces de navegación, generación de navegación desde geometría, seguimiento de rutas y evasión de obstáculos para mover personajes.

### Interfaz e interacción con el jugador

- **[Interfaz y texto](docs/domains/scene.md).** Construye menús, HUD, inventarios y diálogos con botones, listas, árboles, contenedores y campos de texto. Hay temas, desplazamiento, editores de texto y código, texto enriquecido, Unicode, composición bidireccional y fuentes alternativas.
- **[Controles](docs/domains/input.md) y [ventanas](docs/domains/display.md).** Teclado, ratón, entrada táctil, mandos, asignación de acciones y entrada IME. Modos de ventana y pantalla completa, escalado, varias ventanas y ventanas emergentes integradas o nativas. La [entrada con lápiz](docs/components/input-runtime.md) incluye presión, inclinación y estado del borrador. La [entrada MIDI](docs/components/midi-input.md) está disponible en Windows y Linux de escritorio.
- **Integración con el sistema.** Usa el [selector de archivos del sistema en Windows o el portal de archivos en Linux](docs/components/native-file-portal.md). Windows también ofrece [menús nativos](docs/components/native-menus.md).
- **[Audio](docs/domains/audio.md) y [vídeo](docs/components/video-playback.md).** Audio posicional, buses, mezcla, efectos, micrófono y flujos procedurales; reproducción de Ogg Theora con audio. La [grabación de películas](docs/components/movie-writing.md) guarda fotogramas y audio en PNG/WAV, AVI u OGV sin depender del tiempo real.
- **[Localización](docs/domains/localization.md) y [accesibilidad](docs/components/accessibility.md).** Traducciones, contextos, formas plurales, catálogos PO/MO y recursos localizados. AT-SPI en Linux publica la semántica de la interfaz y admite acciones, texto y desplazamiento; los adaptadores de otras plataformas siguen en desarrollo.

### Recursos, red y herramientas de desarrollo

- **[Recursos y guardado de escenas](docs/domains/resources.md).** Carga tipada y en segundo plano, guardado de escenas con sus recursos y [paquetes PCK/ZIP](docs/components/resource-packs.md). Imágenes, gradientes, curvas y texturas de ruido sirven de base para contenido procedural.
- **[Archivos, ajustes y tareas en segundo plano](docs/domains/core.md).** JSON/XML, archivos de configuración y entrada/salida de archivos para ajustes y datos de partidas guardadas. Hay compresión, cifrado, archivos ZIP, matemáticas, números aleatorios, hilos de trabajo y diagnóstico de ejecución.
- **[Red y multijugador](docs/domains/networking.md).** TCP/UDP, TLS/DTLS, HTTP/HTTPS, WebSocket, ENet y WebRTC. Los objetos de juegos en red disponen de RPC, autoridad de nodos, creación de objetos y [replicación de propiedades](docs/components/scene-replication.md).
- **[Cómputo y gráficos de bajo nivel en GPU](docs/components/local-compute.md).** RenderingDevice proporciona búferes, texturas y pipelines de cómputo y gráficos para algoritmos propios en GPU y procesamiento procedural de datos.
- **[Proyecto compartido y verificación de resultados](docs/components/project-jobs.md).** Escena y código C# compartidos sin guardar, historial de cambios, compilación y ejecución de instantáneas inmutables y captura de fotogramas reales. El perfil actual requiere Linux; la captura necesita una ventana nativa y un renderizador.

Los materiales de shaders, las partículas GPU, la iluminación con sombras y HDR requieren el renderizador GPU. El soporte depende de la plataforma y del backend elegido; las capacidades y limitaciones exactas se describen en los enlaces y en el [informe de plataformas](docs/platform-verification.md).

<a id="agent-support"></a>

## Proveedores y clientes de agentes

Se ha verificado un flujo limitado de integración del editor con Codex CLI en Linux. El soporte de otros clientes está en desarrollo; las capacidades actuales y los planes figuran en la [tabla de soporte](docs/components/project-agent.md#provider-and-client-support).

El desarrollo habitual y la compilación del juego no requieren un agente.

<a id="quick-start"></a>

## <img src="docs/design/assets/sprite/readme-quick-start.svg" width="24" height="28" align="absmiddle" alt=""> Inicio rápido

<a id="installation"></a>

Usa Windows x64, PowerShell y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) para x64. Elige un directorio de trabajo vacío, con permiso de escritura y una ruta corta, como `C:\e2d`. Así hay margen para las rutas largas de los archivos del repositorio y de la compilación. Crea un proyecto de consola y elige una de las dos maneras de añadir Electron2D. Ambas requieren acceso a NuGet.org.

```powershell
dotnet new console --framework net10.0 --output FirstGame --no-restore
```

### Instalar desde NuGet

Desde el mismo directorio de trabajo, entra en `FirstGame` y añade los paquetes publicados [Electron2D](https://www.nuget.org/packages/Electron2D/0.2.0-alpha) y [Electron2D.Windows](https://www.nuget.org/packages/Electron2D.Windows/0.2.0-alpha) en la versión `0.2.0-alpha`.

```powershell
cd FirstGame
dotnet add package Electron2D --version 0.2.0-alpha --no-restore
dotnet add package Electron2D.Windows --version 0.2.0-alpha --no-restore
dotnet restore -r win-x64 --source https://api.nuget.org/v3/index.json -warnaserror:NU1603
```

### Compilar desde Git

Instala Git, Python 3.12 con pip, CMake 4.x, Ninja, un Perl nativo para Windows como Strawberry Perl y Visual Studio Build Tools con la carga **Desarrollo para el escritorio con C++** y el SDK de Windows. La compilación también descarga de GitHub el código fuente de las versiones fijadas. Abre Developer PowerShell para x64 con estas herramientas en `PATH`. Desde el directorio que contiene `FirstGame`, clona `main` junto al proyecto y entra en el clon.

```powershell
git clone -c core.longpaths=true --branch main --single-branch https://github.com/edwardgushchin/Electron2D.git
cd Electron2D
```

Desde la raíz del clon, instala la dependencia de Python con versión fija, restaura el paquete SDL del clon y compila las bibliotecas nativas para Windows x64. Empaqueta el motor y las bibliotecas nativas en el mismo origen local. Ambos paquetes usan la versión local `0.0.0-quickstart`.

```powershell
python -m pip install --require-hashes -r tools/native/requirements-windows.txt
dotnet restore Electron2D.csproj -r win-x64 -p:Electron2DBuildNativeFromSource=true
$sdl = dotnet msbuild Electron2D.csproj -getProperty:PkgSDL3-CS_Windows -p:RuntimeIdentifier=win-x64 -p:Electron2DBuildNativeFromSource=true
python -B tools/native/build_windows.py win-x64 (Join-Path $sdl 'runtimes/win-x64/native/SDL3.dll') bin/native-artifacts
dotnet pack Electron2D.csproj -c Release -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
dotnet pack tools/native/Native.csproj -c Release -p:NativePackagePlatform=Windows -p:NativePackageRIDs=win-x64 -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
```

Desde la raíz del clon, vuelve a `FirstGame`. Añade los dos paquetes locales y restaura desde el origen local y NuGet.org. La restauración usa un directorio de paquetes dentro del proyecto para separar esta compilación de la caché global.

```powershell
cd ../FirstGame
dotnet add package Electron2D --version 0.0.0-quickstart --no-restore
dotnet add package Electron2D.Windows --version 0.0.0-quickstart --no-restore
dotnet restore -r win-x64 --source ../Electron2D/bin/quickstart-feed --source https://api.nuget.org/v3/index.json --packages ./.packages -warnaserror:NU1603
```

<a id="examples"></a>

### Escribir el juego

Sustituye el contenido de `FirstGame/Program.cs` por este código para cualquiera de las dos opciones. El robot se dibuja con rectángulos, así que el proyecto no necesita archivos de recursos.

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

### Ejecutar el juego

Desde `FirstGame`, ejecuta el proyecto para Windows x64. Se abre una ventana de Electron2D de 640 × 360. Activa la ventana y usa las flechas para mover el robot.

```powershell
dotnet run -r win-x64 --no-restore
```

<a id="platforms"></a>

## <img src="docs/design/assets/sprite/readme-platforms.svg" width="24" height="28" align="absmiddle" alt=""> Plataformas

| Plataforma | Estado actual de las verificaciones |
| --- | --- |
| Windows | Pruebas automatizadas; la aceptación visual aún no está completa |
| Linux | Ventana, entrada y renderizado verificados en x64; pruebas automatizadas en ARM64 |
| macOS | Pruebas automatizadas; la aceptación visual aún no está completa |
| Android | Inicio, escena y controles táctiles verificados en un teléfono ARM64 |
| Android TV | Inicio y control con mando verificados en un televisor de 32 bits |
| iOS | Pruebas de bibliotecas nativas en simuladores; renderizado y dispositivos físicos aún sin verificar |
| tvOS | Pruebas de bibliotecas nativas en simuladores; renderizado y dispositivos físicos aún sin verificar |
| Web | Ejemplo y entrada verificados en Chrome local |

Las configuraciones y limitaciones exactas figuran en el [informe de plataformas](docs/platform-verification.md).

<a id="development"></a>

## <img src="docs/design/assets/sprite/readme-development.svg" width="24" height="28" align="absmiddle" alt=""> Estado del proyecto

**Alpha:** la API pública evoluciona y puede cambiar entre versiones.

Los juegos se pueden crear en C#. El editor visual está en desarrollo; los flujos disponibles se describen en la [documentación del editor](docs/components/project-jobs.md).

<a id="documentation"></a>

## <img src="docs/design/assets/sprite/readme-documentation.svg" width="24" height="28" align="absmiddle" alt=""> Documentación

- [Guías de subsistemas](docs/README.md)
- [Referencia de la API](docs/inventory.md)
- [Preparación de shaders](tools/shaders/README.md)

<a id="feedback-and-contributing"></a>

## <img src="docs/design/assets/sprite/readme-contributing.svg" width="24" height="28" align="absmiddle" alt=""> Participa en el proyecto

Comunica errores y propone funciones en [GitHub Issues](https://github.com/edwardgushchin/Electron2D/issues). Incluye un ejemplo mínimo, la versión del motor y los datos del sistema en los informes de errores.

<a id="contributors"></a>

El proceso de colaboración se describe en la [guía para colaboradores](CONTRIBUTING.md).

<a id="license"></a>

## <img src="docs/design/assets/sprite/readme-license.svg" width="24" height="28" align="absmiddle" alt=""> Licencia

[MIT](licence/Electron2D-LICENSE.txt). Puedes utilizar el motor en proyectos libres y comerciales. Las licencias de terceros están en el [directorio licence](licence).

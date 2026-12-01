<p align="right"><a href="README.md">English</a> · Русский · <a href="README.zh-CN.md">简体中文</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (BR)</a></p>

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
  <a href="#installation"><img alt="Версия .NET для сборки проекта" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2FElectron2D.csproj&amp;query=substring-after%28%2FProject%2FPropertyGroup%2FTargetFramework%5Bnot%28%40Condition%29%5D%5B1%5D%2C+%27net%27%29&amp;label=.NET&amp;suffix=+SDK&amp;color=brightgreen" height="28"></a>
  <a href="#license"><img alt="Лицензия движка" src="https://img.shields.io/badge/dynamic/regex?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2Flicence%2FElectron2D-LICENSE.txt&amp;search=%5E%5Cs%2A%28%5CS%2B%29%5Cs%2BLicense&amp;replace=%241&amp;label=%D0%9B%D0%B8%D1%86%D0%B5%D0%BD%D0%B7%D0%B8%D1%8F&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/releases"><img alt="Последний опубликованный релиз" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fgithub.com%2Fedwardgushchin%2FElectron2D%2Freleases.atom&amp;query=concat%28substring-after%28string%28%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%5B1%5D%2F%2A%5Blocal-name%28%29%3D%22link%22%5D%2F%40href%29%5B1%5D%29%2C+%22%2Ftag%2F%22%29%2C+substring%28%22%D0%BD%D0%B5%D1%82+%D1%80%D0%B5%D0%BB%D0%B8%D0%B7%D0%BE%D0%B2%22%2C+1+div+not%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%29%29%29&amp;label=%D0%A0%D0%B5%D0%BB%D0%B8%D0%B7&amp;color=brightgreen" height="28"></a>
</p>

<p align="center">
  <a href="https://github.com/edwardgushchin/Electron2D/commits/main"><img alt="Последний коммит в main" src="https://img.shields.io/github/last-commit/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%D0%9F%D0%BE%D1%81%D0%BB%D0%B5%D0%B4%D0%BD%D0%B8%D0%B9+%D0%BA%D0%BE%D0%BC%D0%BC%D0%B8%D1%82&amp;display_timestamp=committer&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Статус автоматической сборки" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%D0%A1%D0%B1%D0%BE%D1%80%D0%BA%D0%B0&amp;nameFilter=Build" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Тесты (GitHub Actions)" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%D0%A2%D0%B5%D1%81%D1%82%D1%8B&amp;nameFilter=Tests" height="28"></a>
</p>

<p align="center">
  <a href="#quick-start">Начать</a> ·
  <a href="#philosophy">Философия</a> ·
  <a href="#features">Возможности</a> ·
  <a href="#platforms">Платформы</a> ·
  <a href="#documentation">Документация</a> ·
  <a href="#feedback-and-contributing">Участие</a>
</p>

<p align="center">⭐ <a href="https://github.com/edwardgushchin/Electron2D">Поставьте нам звезду на GitHub</a> - это мотивирует!</p>

<a id="about"></a>

## <img src="docs/design/assets/sprite/readme-about.svg" width="24" height="28" align="absmiddle" alt=""> О проекте

Electron2D — **свободный кроссплатформенный 2D-движок на C# для совместной разработки игр человеком и ИИ-агентами**.

Создавайте игровые миры и механики с привычными инструментами .NET, самостоятельно или вместе с помощником по коду.

<a id="philosophy"></a>

## Философия

Electron2D строится вокруг **дерева узлов — node-tree**. Узел может представлять персонажа, изображение, источник звука, таймер или элемент интерфейса. Соединяя узлы, вы задаёте состав игрового объекта; движок обеспечивает жизненный цикл активной иерархии, обработку кадров и ввод.

Например, персонаж может состоять из таких частей:

```text
Player (CharacterBody)
├── Sprite
├── CollisionShape
├── AudioStreamPlayer
└── Timer
```

Здесь движение и столкновения персонажа, его изображение, звук и таймер разделены между узлами. Можно заменить визуальную часть, добавить оружие или изменить звук, сохраняя остальную структуру. Дерево помогает видеть устройство объекта и разделять обязанности его частей.

Ветку дерева можно оформить как **переиспользуемую сцену**, сохранить и создавать её экземпляры в разных местах игры. Сценой может быть кнопка, оружие, противник или целый уровень. Из небольших сцен складываются более крупные игровые системы.

Этот подход дополняют три принципа:

- **Обычный типизированный C#.** Игровая логика использует классы, свойства и события .NET. Привычные средства IDE помогают находить ошибки типов, изучать API и изменять код.
- **Фокус на 2D.** Сцены, камеры, графика, физика и инструменты проектируются вокруг задач двумерных игр.
- **Общий проект для человека и агента.** Архитектура рассчитана на работу с одними сценами, ресурсами и кодом через общие операции редактирования, сборки, запуска и проверки результата.

<a id="features"></a>

## <img src="docs/design/assets/sprite/readme-features.svg" width="24" height="28" align="absmiddle" alt=""> Возможности

Сцены и игровая логика создаются на C#. Для остальных задач доступны следующие инструменты.

### Мир, изображение и игровые механики

- **[Сцены и уровни](docs/domains/scene.md).** Собирайте персонажей, предметы и уровни из иерархий узлов; сохраняйте и повторно создавайте сцены. Для логики есть события, группы, таймеры и отложенные вызовы.
- **[Скрипты на C#](docs/components/scripting.md).** Подключайте скомпилированные скрипты к узлам и сохраняйте их как ресурсы вместе со сценами. После изменения кода нужна пересборка.
- **[Графика и камеры](docs/domains/rendering.md).** Спрайты и атласы, фигуры и текст, параллакс, отсечение и независимые области отрисовки — для игровых миров, мини-карт и вывода нескольких камер.
- **[Изображения](docs/components/images.md) и [текстуры](docs/components/compressed-textures.md).** Загружайте изображения PNG, WebP, SVG и HDR-изображения EXR. Поддерживаются форматы текстур DDS, KTX2 и Basis.
- **[Шейдеры и эффекты](docs/components/shader-materials.md).** Материалы HLSL/GLSL, [визуальные графы шейдеров](docs/components/visual-shaders.md), освещение, тени, HDR и CPU/GPU-частицы позволяют задавать собственный вид объектов и окружения.
- **[Карты](docs/components/tiles.md) и [геометрия](docs/components/meshes.md).** Квадратные, изометрические и шестиугольные сетки, анимированные тайлы, соединение ландшафта, слои столкновений и навигации. Меши можно создавать процедурно и рисовать множеством экземпляров.
- **[Анимация](docs/components/scene-animation.md).** Покадровая анимация и анимация свойств, кривые Безье, твины, смешивание и машины состояний; [скелеты и IK](docs/components/skeletal-animation.md) — для костей и деформации персонажей.
- **[2D-физика на CPU и GPU](docs/domains/physics.md).** CPU- и независимый GPU-бэкенд: твёрдые тела, управляемые персонажи, области-триггеры, силы, шарниры и пружины. Запросы лучами и формами помогают проверять окружение и столкновения.
- **[Поиск пути](docs/domains/navigation.md).** A-star по графу или сетке, навигационные регионы и переходы, построение навигации из геометрии, следование по пути и избегание препятствий — для перемещения игровых персонажей.

### Интерфейс и взаимодействие с игроком

- **[Интерфейс и текст](docs/domains/scene.md).** Меню, HUD, инвентари и диалоги собираются из кнопок, списков, деревьев, контейнеров и текстовых полей. Есть темы, прокрутка, редакторы текста и кода, форматированный текст, Unicode, двунаправленная вёрстка и резервные шрифты.
- **[Управление](docs/domains/input.md) и [окна](docs/domains/display.md).** Клавиатура, мышь, касания, контроллеры, привязка действий и IME-ввод. Оконный и полноэкранный режимы, масштабирование, несколько окон и встроенные или нативные всплывающие окна. [Ввод с пера](docs/components/input-runtime.md) учитывает давление, наклон и режим ластика. [MIDI-ввод](docs/components/midi-input.md) доступен на Windows и настольном Linux.
- **Системная интеграция.** Для [выбора файлов](docs/components/native-file-portal.md) доступны системный диалог Windows и файловый портал Linux. На Windows есть [нативные меню](docs/components/native-menus.md).
- **[Звук](docs/domains/audio.md) и [видео](docs/components/video-playback.md).** Позиционное аудио, шины, микширование, эффекты, микрофон и процедурные потоки; воспроизведение Ogg Theora со звуком. [Запись роликов](docs/components/movie-writing.md) сохраняет кадры и звук в PNG/WAV, AVI или OGV без привязки к реальному времени.
- **[Локализация](docs/domains/localization.md) и [доступность](docs/components/accessibility.md).** Переводы, контексты, множественные формы, PO/MO-каталоги и локализованные ресурсы. Linux AT-SPI передаёт семантику интерфейса и поддерживает действия, текст и прокрутку; адаптеры других платформ ещё разрабатываются.

### Ресурсы, сеть и инструменты разработчика

- **[Ресурсы и сохранение сцен](docs/domains/resources.md).** Типизированная и фоновая загрузка, сохранение сцен вместе с ресурсами, [пакеты PCK/ZIP](docs/components/resource-packs.md). Изображения, градиенты, кривые и шумовые текстуры служат основой для процедурного содержимого.
- **[Файлы, настройки и фоновые задачи](docs/domains/core.md).** JSON/XML, конфигурационные файлы и файловый ввод-вывод — для настроек и данных сохранений. Есть сжатие, шифрование, ZIP-архивы, математика, случайные числа, рабочие потоки и диагностика выполнения.
- **[Сеть и мультиплеер](docs/domains/networking.md).** TCP/UDP, TLS/DTLS, HTTP/HTTPS, WebSocket, ENet и WebRTC. Для сетевых игровых объектов — RPC, полномочия узлов, создание объектов и [репликация свойств](docs/components/scene-replication.md).
- **[Вычисления и низкоуровневая графика на GPU](docs/components/local-compute.md).** RenderingDevice предоставляет буферы, текстуры, вычислительные и графические конвейеры — для собственных GPU-алгоритмов и процедурной обработки данных.
- **[Общий проект и проверка результата](docs/components/project-jobs.md).** Общие несохранённые сцена и C#-код, история изменений, сборка и запуск неизменяемых снимков, захват реальных кадров. Текущий профиль требует Linux; для захвата нужны нативное окно и рендерер.

Шейдерные материалы, GPU-частицы, освещение с тенями и HDR требуют GPU-рендерера. Поддержка зависит от платформы и выбранного бэкенда; точные возможности и ограничения описаны по ссылкам и в [отчёте о платформах](docs/platform-verification.md).

<a id="agent-support"></a>

## Провайдеры и клиенты агентов

Проверен ограниченный сценарий интеграции редактора с Codex CLI на Linux. Поддержка других клиентов развивается; текущие возможности и планы перечислены в [таблице поддержки](docs/components/project-agent.md#provider-and-client-support).

Для обычной разработки и сборки игры агент не требуется.

<a id="quick-start"></a>

## <img src="docs/design/assets/sprite/readme-quick-start.svg" width="24" height="28" align="absmiddle" alt=""> Быстрый старт

<a id="installation"></a>

Понадобятся Windows x64, PowerShell и x64-версия [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Выберите пустой рабочий каталог с коротким путём и правом записи, например `C:\e2d`. Короткий путь нужен для инструментов, которые работают с глубоко вложенными файлами. Создайте в нём консольный проект, затем выберите один из двух способов подключения Electron2D. Для обоих нужен доступ к NuGet.org.

```powershell
dotnet new console --framework net10.0 --output FirstGame --no-restore
```

### Установка из NuGet

Из того же рабочего каталога перейдите в `FirstGame` и добавьте опубликованные пакеты [Electron2D](https://www.nuget.org/packages/Electron2D/0.2.0-alpha) и [Electron2D.Windows](https://www.nuget.org/packages/Electron2D.Windows/0.2.0-alpha) версии `0.2.0-alpha`.

```powershell
cd FirstGame
dotnet add package Electron2D --version 0.2.0-alpha --no-restore
dotnet add package Electron2D.Windows --version 0.2.0-alpha --no-restore
dotnet restore -r win-x64 --source https://api.nuget.org/v3/index.json -warnaserror:NU1603
```

### Сборка из Git

Установите Git, Python 3.12 с pip, CMake 4.x, Ninja, нативный Perl для Windows (например, Strawberry Perl) и Visual Studio Build Tools с рабочей нагрузкой **Разработка классических приложений на C++** и Windows SDK. Для сборки также нужен доступ к GitHub, откуда загружаются исходники зафиксированных версий. Откройте x64 Developer PowerShell с этими инструментами в `PATH`. Из каталога, в котором находится `FirstGame`, клонируйте `main` рядом с ним и перейдите в клон.

```powershell
git clone -c core.longpaths=true --branch main --single-branch https://github.com/edwardgushchin/Electron2D.git
cd Electron2D
```

В корне клона установите зафиксированную зависимость Python, восстановите пакет SDL и соберите нативные библиотеки для Windows x64. Упакуйте движок и нативные библиотеки в один локальный источник NuGet. Оба пакета получат локальную версию `0.0.0-quickstart`.

```powershell
python -m pip install --require-hashes -r tools/native/requirements-windows.txt
dotnet restore Electron2D.csproj -r win-x64 -p:Electron2DBuildNativeFromSource=true
$sdl = dotnet msbuild Electron2D.csproj -getProperty:PkgSDL3-CS_Windows -p:RuntimeIdentifier=win-x64 -p:Electron2DBuildNativeFromSource=true
python -B tools/native/build_windows.py win-x64 (Join-Path $sdl 'runtimes/win-x64/native/SDL3.dll') bin/native-artifacts
dotnet pack Electron2D.csproj -c Release -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
dotnet pack tools/native/Native.csproj -c Release -p:NativePackagePlatform=Windows -p:NativePackageRIDs=win-x64 -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
```

Из корня клона вернитесь в `FirstGame`. Добавьте пакеты локальной версии и восстановите зависимости из локального источника и с NuGet.org. Пакеты сохранятся в каталоге проекта отдельно от общего кэша.

```powershell
cd ../FirstGame
dotnet add package Electron2D --version 0.0.0-quickstart --no-restore
dotnet add package Electron2D.Windows --version 0.0.0-quickstart --no-restore
dotnet restore -r win-x64 --source ../Electron2D/bin/quickstart-feed --source https://api.nuget.org/v3/index.json --packages ./.packages -warnaserror:NU1603
```

<a id="examples"></a>

### Код игры

Замените содержимое `FirstGame/Program.cs` этим кодом. Он подходит для обоих способов. Робот нарисован прямоугольниками, поэтому файлы ресурсов не нужны.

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

### Запуск игры

Запустите проект из каталога `FirstGame` для Windows x64. Откроется окно Electron2D размером 640 × 360. Переведите фокус в окно и двигайте робота стрелками.

```powershell
dotnet run -r win-x64 --no-restore
```

<a id="platforms"></a>

## <img src="docs/design/assets/sprite/readme-platforms.svg" width="24" height="28" align="absmiddle" alt=""> Платформы

| Платформа | Текущее состояние проверок |
| --- | --- |
| Windows | Автоматические проверки; визуальная приёмка ещё не завершена |
| Linux | На x64 проверены окно, ввод и отрисовка; ARM64 — автоматические проверки |
| macOS | Автоматические проверки; визуальная приёмка ещё не завершена |
| Android | На телефоне ARM64 проверены запуск, сцена и управление касаниями |
| Android TV | На одном 32-битном телевизоре проверены запуск и управление пультом |
| iOS | Проверки нативных библиотек в симуляторах; отрисовка и реальные устройства ещё не проверены |
| tvOS | Проверки нативных библиотек в симуляторах; отрисовка и реальные устройства ещё не проверены |
| Web | Пример и ввод проверены в локальном Chrome |

Точные конфигурации и ограничения — в [отчёте о платформах](docs/platform-verification.md).

<a id="development"></a>

## <img src="docs/design/assets/sprite/readme-development.svg" width="24" height="28" align="absmiddle" alt=""> Состояние проекта

**Alpha:** публичный API развивается и может меняться между релизами.

Игры можно создавать на C#. Визуальный редактор находится в разработке; доступные сценарии описаны в [документации редактора](docs/components/project-jobs.md).

<a id="documentation"></a>

## <img src="docs/design/assets/sprite/readme-documentation.svg" width="24" height="28" align="absmiddle" alt=""> Документация

- [Руководства по подсистемам](docs/README.md)
- [Справочник API](docs/inventory.md)
- [Подготовка шейдеров](tools/shaders/README.md)

<a id="feedback-and-contributing"></a>

## <img src="docs/design/assets/sprite/readme-contributing.svg" width="24" height="28" align="absmiddle" alt=""> Участие в проекте

Ошибки и предложения принимаются в [GitHub Issues](https://github.com/edwardgushchin/Electron2D/issues). К сообщению об ошибке приложите минимальный пример, версию движка и сведения о системе.

<a id="contributors"></a>

Порядок внесения изменений — в [руководстве для участников](CONTRIBUTING.md).

<a id="license"></a>

## <img src="docs/design/assets/sprite/readme-license.svg" width="24" height="28" align="absmiddle" alt=""> Лицензия

[MIT](licence/Electron2D-LICENSE.txt). Можно использовать в свободных и коммерческих проектах. Лицензии сторонних компонентов находятся в [каталоге licence](licence).

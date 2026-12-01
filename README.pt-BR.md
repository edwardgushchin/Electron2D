<p align="right"><a href="README.md">English</a> · <a href="README.ru.md">Русский</a> · <a href="README.zh-CN.md">简体中文</a> · <a href="README.es.md">Español</a> · Português (BR)</p>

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
  <a href="#installation"><img alt="Versão do .NET necessária para compilar" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2FElectron2D.csproj&amp;query=substring-after%28%2FProject%2FPropertyGroup%2FTargetFramework%5Bnot%28%40Condition%29%5D%5B1%5D%2C+%27net%27%29&amp;label=.NET&amp;suffix=+SDK&amp;color=brightgreen" height="28"></a>
  <a href="#license"><img alt="Licença do motor" src="https://img.shields.io/badge/dynamic/regex?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fraw.githubusercontent.com%2Fedwardgushchin%2FElectron2D%2Fmain%2Flicence%2FElectron2D-LICENSE.txt&amp;search=%5E%5Cs%2A%28%5CS%2B%29%5Cs%2BLicense&amp;replace=%241&amp;label=Licen%C3%A7a&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/releases"><img alt="Última versão publicada" src="https://img.shields.io/badge/dynamic/xml?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;url=https%3A%2F%2Fgithub.com%2Fedwardgushchin%2FElectron2D%2Freleases.atom&amp;query=concat%28substring-after%28string%28%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%5B1%5D%2F%2A%5Blocal-name%28%29%3D%22link%22%5D%2F%40href%29%5B1%5D%29%2C+%22%2Ftag%2F%22%29%2C+substring%28%22sem+vers%C3%B5es%22%2C+1+div+not%28%2F%2F%2A%5Blocal-name%28%29%3D%22entry%22%5D%29%29%29&amp;label=Vers%C3%A3o&amp;color=brightgreen" height="28"></a>
</p>

<p align="center">
  <a href="https://github.com/edwardgushchin/Electron2D/commits/main"><img alt="Último commit na main" src="https://img.shields.io/github/last-commit/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=%C3%9Altimo+commit&amp;display_timestamp=committer&amp;color=brightgreen" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Status da compilação automática" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Compila%C3%A7%C3%A3o&amp;nameFilter=Build" height="28"></a>
  <a href="https://github.com/edwardgushchin/Electron2D/actions/workflows/ci.yml"><img alt="Testes (GitHub Actions)" src="https://img.shields.io/github/check-runs/edwardgushchin/Electron2D/main?style=flat&amp;labelColor=3D2749&amp;cacheSeconds=300&amp;label=Testes&amp;nameFilter=Tests" height="28"></a>
</p>

<p align="center">
  <a href="#quick-start">Começar</a> ·
  <a href="#philosophy">Filosofia</a> ·
  <a href="#features">Recursos</a> ·
  <a href="#platforms">Plataformas</a> ·
  <a href="#documentation">Documentação</a> ·
  <a href="#feedback-and-contributing">Contribuir</a>
</p>

<p align="center">⭐ <a href="https://github.com/edwardgushchin/Electron2D">Dê uma estrela no GitHub</a> - isso nos motiva muito!</p>

<a id="about"></a>

## <img src="docs/design/assets/sprite/readme-about.svg" width="24" height="28" align="absmiddle" alt=""> Sobre o projeto

Electron2D é um **motor 2D livre e multiplataforma em C# para desenvolver jogos em colaboração entre pessoas e agentes de IA**.

Crie mundos e mecânicas de jogo com as ferramentas habituais do .NET, por conta própria ou com um assistente de programação.

<a id="philosophy"></a>

## Filosofia

Electron2D se baseia em uma **árvore de nós — node-tree**. Um nó pode representar um personagem, uma imagem, uma fonte de som, um temporizador ou um elemento de interface. Ao combinar nós, você define a composição de um objeto do jogo; o motor fornece o ciclo de vida da hierarquia ativa, o processamento de quadros e a entrada.

Por exemplo, um personagem pode ser composto por estas partes:

```text
Player (CharacterBody)
├── Sprite
├── CollisionShape
├── AudioStreamPlayer
└── Timer
```

O movimento e as colisões do personagem, sua imagem, som e temporizador são divididos entre nós. Você pode substituir a parte visual, adicionar uma arma ou mudar o som, mantendo o restante da estrutura. A árvore torna a composição do objeto visível e ajuda a separar as responsabilidades de suas partes.

Um ramo da árvore pode se tornar uma **cena reutilizável**, ser salvo e instanciado em diferentes partes do jogo. Uma cena pode ser um botão, uma arma, um inimigo ou um nível inteiro. Cenas pequenas se combinam para formar sistemas de jogo maiores.

Três princípios complementam essa abordagem:

- **C# convencional com tipagem estática.** A lógica do jogo usa classes, propriedades e eventos do .NET. As ferramentas habituais do IDE ajudam a encontrar erros de tipo, explorar a API e alterar o código.
- **Foco em 2D.** Cenas, câmeras, gráficos, física e ferramentas são projetados para as necessidades dos jogos bidimensionais.
- **Um projeto compartilhado por pessoas e agentes.** A arquitetura foi pensada para trabalhar com as mesmas cenas, recursos e código por meio de operações comuns de edição, compilação, execução e verificação de resultados.

<a id="features"></a>

## <img src="docs/design/assets/sprite/readme-features.svg" width="24" height="28" align="absmiddle" alt=""> Recursos

As cenas e a lógica do jogo são criadas em C#. Para as demais tarefas, estão disponíveis as seguintes ferramentas.

### Mundos, imagem e mecânicas de jogo

- **[Cenas e níveis](docs/domains/scene.md).** Monte personagens, itens e níveis a partir de hierarquias de nós; salve as cenas e crie novas instâncias. Há eventos, grupos, temporizadores e chamadas adiadas para a lógica.
- **[Scripts em C#](docs/components/scripting.md).** Anexe scripts compilados aos nós e salve-os como recursos junto com as cenas. Se alterar o código, recompile o projeto.
- **[Gráficos e câmeras](docs/domains/rendering.md).** Sprites e atlas, formas e texto, paralaxe, recorte e viewports independentes para mundos de jogo, minimapas e visualizações de várias câmeras.
- **[Imagens](docs/components/images.md) e [texturas](docs/components/compressed-textures.md).** Carregue imagens PNG, WebP, SVG e EXR em HDR. Os formatos de textura incluem DDS, KTX2 e Basis.
- **[Shaders e efeitos](docs/components/shader-materials.md).** Materiais HLSL/GLSL, [grafos visuais de shaders](docs/components/visual-shaders.md), iluminação, sombras, HDR e partículas CPU/GPU permitem definir a aparência de objetos e ambientes.
- **[Mapas](docs/components/tiles.md) e [geometria](docs/components/meshes.md).** Grades quadradas, isométricas e hexagonais, tiles animados, conexões de terreno e camadas de colisão e navegação. As malhas podem ser geradas de forma procedural e desenhadas em várias instâncias.
- **[Animação](docs/components/scene-animation.md).** Animação de quadros e propriedades, curvas Bézier, tweens, mistura e máquinas de estados; [esqueletos e IK](docs/components/skeletal-animation.md) permitem trabalhar com ossos e deformar personagens.
- **[Física 2D em CPU e GPU](docs/domains/physics.md).** Um backend de CPU e um backend GPU independente: corpos rígidos, personagens controláveis, áreas de gatilho, forças, juntas e molas. Consultas de raios e formas ajudam a verificar o ambiente e as colisões.
- **[Busca de caminhos](docs/domains/navigation.md).** A-star em grafos ou grades, regiões e conexões de navegação, geração de navegação a partir da geometria, acompanhamento de caminhos e desvio de obstáculos para mover personagens.

### Interface e interação com o jogador

- **[Interface e texto](docs/domains/scene.md).** Monte menus, HUDs, inventários e diálogos com botões, listas, árvores, contêineres e campos de texto. Há temas, rolagem, editores de texto e código, texto formatado, Unicode, layout bidirecional e fontes alternativas.
- **[Controles](docs/domains/input.md) e [janelas](docs/domains/display.md).** Teclado, mouse, toque, controles, mapeamento de ações e entrada IME. Modos de janela e tela cheia, escala, várias janelas e popups incorporados ou nativos. A [entrada por caneta](docs/components/input-runtime.md) inclui pressão, inclinação e estado da borracha. A [entrada MIDI](docs/components/midi-input.md) está disponível no Windows e no Linux para desktop.
- **Integração com o sistema.** Use o [seletor de arquivos do sistema no Windows ou o portal de arquivos no Linux](docs/components/native-file-portal.md). O Windows também oferece [menus nativos](docs/components/native-menus.md).
- **[Áudio](docs/domains/audio.md) e [vídeo](docs/components/video-playback.md).** Áudio posicional, barramentos, mixagem, efeitos, microfone e fluxos procedurais; reprodução de Ogg Theora com áudio. A [gravação de filmes](docs/components/movie-writing.md) salva quadros e áudio em PNG/WAV, AVI ou OGV sem depender do tempo real.
- **[Localização](docs/domains/localization.md) e [acessibilidade](docs/components/accessibility.md).** Traduções, contextos, formas plurais, catálogos PO/MO e recursos localizados. AT-SPI no Linux expõe a semântica da interface e oferece ações, texto e rolagem; os adaptadores de outras plataformas continuam em desenvolvimento.

### Recursos, rede e ferramentas de desenvolvimento

- **[Recursos e salvamento de cenas](docs/domains/resources.md).** Carregamento tipado e em segundo plano, salvamento de cenas com seus recursos e [pacotes PCK/ZIP](docs/components/resource-packs.md). Imagens, gradientes, curvas e texturas de ruído servem de base para conteúdo procedural.
- **[Arquivos, configurações e tarefas em segundo plano](docs/domains/core.md).** JSON/XML, arquivos de configuração e entrada/saída de arquivos para configurações e dados de jogos salvos. Há compressão, criptografia, arquivos ZIP, matemática, números aleatórios, threads de trabalho e diagnóstico de execução.
- **[Rede e multijogador](docs/domains/networking.md).** TCP/UDP, TLS/DTLS, HTTP/HTTPS, WebSocket, ENet e WebRTC. Os objetos de jogos em rede contam com RPC, autoridade de nós, criação de objetos e [replicação de propriedades](docs/components/scene-replication.md).
- **[Computação e gráficos de baixo nível na GPU](docs/components/local-compute.md).** RenderingDevice fornece buffers, texturas e pipelines de computação e gráficos para algoritmos próprios na GPU e processamento procedural de dados.
- **[Projeto compartilhado e verificação de resultados](docs/components/project-jobs.md).** Cena e código C# compartilhados ainda não salvos, histórico de alterações, compilação e execução de snapshots imutáveis e captura de quadros reais. O perfil atual exige Linux; a captura precisa de uma janela nativa e um renderizador.

Materiais de shaders, partículas GPU, iluminação com sombras e HDR exigem o renderizador GPU. O suporte depende da plataforma e do backend escolhido; as capacidades e limitações exatas estão nos links e no [relatório de plataformas](docs/platform-verification.md).

<a id="agent-support"></a>

## Provedores e clientes de agentes

Um fluxo limitado de integração do editor com Codex CLI foi verificado no Linux. O suporte a outros clientes está em desenvolvimento; as capacidades atuais e os planos estão na [tabela de suporte](docs/components/project-agent.md#provider-and-client-support).

O desenvolvimento habitual e a compilação do jogo não exigem um agente.

<a id="quick-start"></a>

## <img src="docs/design/assets/sprite/readme-quick-start.svg" width="24" height="28" align="absmiddle" alt=""> Primeiros passos

<a id="installation"></a>

Use Windows x64, PowerShell e o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) para x64. Escolha uma pasta de trabalho vazia com permissão de gravação e um caminho curto, como `C:\e2d`. Isso deixa espaço para caminhos longos de arquivos no clone e na compilação. Crie um projeto de console e escolha uma das duas formas de adicionar Electron2D. Ambas exigem acesso ao NuGet.org.

```powershell
dotnet new console --framework net10.0 --output FirstGame --no-restore
```

### Instalar pelo NuGet

Na mesma pasta de trabalho, entre em `FirstGame` e adicione os pacotes publicados [Electron2D](https://www.nuget.org/packages/Electron2D/0.2.0-alpha) e [Electron2D.Windows](https://www.nuget.org/packages/Electron2D.Windows/0.2.0-alpha) na versão `0.2.0-alpha`.

```powershell
cd FirstGame
dotnet add package Electron2D --version 0.2.0-alpha --no-restore
dotnet add package Electron2D.Windows --version 0.2.0-alpha --no-restore
dotnet restore -r win-x64 --source https://api.nuget.org/v3/index.json -warnaserror:NU1603
```

### Compilar a partir do Git

Instale Git, Python 3.12 com pip, CMake 4.x, Ninja, um Perl nativo para Windows como Strawberry Perl e Visual Studio Build Tools com a carga de trabalho **Desenvolvimento para desktop com C++** e o SDK do Windows. A compilação também baixa do GitHub o código-fonte das versões fixadas. Abra o Developer PowerShell para x64 com essas ferramentas no `PATH`. Na pasta que contém `FirstGame`, clone `main` ao lado do projeto e entre no clone.

```powershell
git clone -c core.longpaths=true --branch main --single-branch https://github.com/edwardgushchin/Electron2D.git
cd Electron2D
```

Na raiz do clone, instale a dependência do Python com versão fixa, restaure o pacote SDL do clone e compile as bibliotecas nativas para Windows x64. Empacote o motor e as bibliotecas nativas na mesma fonte local. Os dois pacotes usam a versão local `0.0.0-quickstart`.

```powershell
python -m pip install --require-hashes -r tools/native/requirements-windows.txt
dotnet restore Electron2D.csproj -r win-x64 -p:Electron2DBuildNativeFromSource=true
$sdl = dotnet msbuild Electron2D.csproj -getProperty:PkgSDL3-CS_Windows -p:RuntimeIdentifier=win-x64 -p:Electron2DBuildNativeFromSource=true
python -B tools/native/build_windows.py win-x64 (Join-Path $sdl 'runtimes/win-x64/native/SDL3.dll') bin/native-artifacts
dotnet pack Electron2D.csproj -c Release -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
dotnet pack tools/native/Native.csproj -c Release -p:NativePackagePlatform=Windows -p:NativePackageRIDs=win-x64 -p:Electron2DVersion=0.0.0-quickstart -o bin/quickstart-feed
```

Na raiz do clone, volte para `FirstGame`. Adicione os dois pacotes locais e restaure pela fonte local e pelo NuGet.org. A restauração usa uma pasta de pacotes dentro do projeto para manter esta compilação separada do cache global.

```powershell
cd ../FirstGame
dotnet add package Electron2D --version 0.0.0-quickstart --no-restore
dotnet add package Electron2D.Windows --version 0.0.0-quickstart --no-restore
dotnet restore -r win-x64 --source ../Electron2D/bin/quickstart-feed --source https://api.nuget.org/v3/index.json --packages ./.packages -warnaserror:NU1603
```

<a id="examples"></a>

### Escrever o jogo

Substitua o conteúdo de `FirstGame/Program.cs` por este código em qualquer uma das opções. O robô é desenhado com retângulos, então o projeto dispensa arquivos de recursos.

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

### Executar o jogo

Em `FirstGame`, execute o projeto para Windows x64. Uma janela do Electron2D de 640 × 360 será aberta. Coloque o foco na janela e use as teclas de seta para mover o robô.

```powershell
dotnet run -r win-x64 --no-restore
```

<a id="platforms"></a>

## <img src="docs/design/assets/sprite/readme-platforms.svg" width="24" height="28" align="absmiddle" alt=""> Plataformas

| Plataforma | Estado atual das verificações |
| --- | --- |
| Windows | Verificações automatizadas; a aceitação visual ainda não foi concluída |
| Linux | Janela, entrada e renderização verificadas em x64; verificações automatizadas em ARM64 |
| macOS | Verificações automatizadas; a aceitação visual ainda não foi concluída |
| Android | Inicialização, cena e controles por toque verificados em um celular ARM64 |
| Android TV | Inicialização e controle remoto verificados em uma TV de 32 bits |
| iOS | Verificações de bibliotecas nativas em simuladores; renderização e dispositivos físicos ainda não verificados |
| tvOS | Verificações de bibliotecas nativas em simuladores; renderização e dispositivos físicos ainda não verificados |
| Web | Exemplo e entrada verificados no Chrome local |

As configurações e limitações exatas estão no [relatório de plataformas](docs/platform-verification.md).

<a id="development"></a>

## <img src="docs/design/assets/sprite/readme-development.svg" width="24" height="28" align="absmiddle" alt=""> Estado do projeto

**Alpha:** a API pública está evoluindo e pode mudar entre versões.

Os jogos podem ser criados em C#. O editor visual está em desenvolvimento; os fluxos disponíveis estão na [documentação do editor](docs/components/project-jobs.md).

<a id="documentation"></a>

## <img src="docs/design/assets/sprite/readme-documentation.svg" width="24" height="28" align="absmiddle" alt=""> Documentação

- [Guias dos subsistemas](docs/README.md)
- [Referência da API](docs/inventory.md)
- [Preparação de shaders](tools/shaders/README.md)

<a id="feedback-and-contributing"></a>

## <img src="docs/design/assets/sprite/readme-contributing.svg" width="24" height="28" align="absmiddle" alt=""> Contribua com o projeto

Relate erros e sugira recursos no [GitHub Issues](https://github.com/edwardgushchin/Electron2D/issues). Inclua um exemplo mínimo, a versão do motor e os dados do sistema nos relatos de erro.

<a id="contributors"></a>

O processo de contribuição está no [guia para colaboradores](CONTRIBUTING.md).

<a id="license"></a>

## <img src="docs/design/assets/sprite/readme-license.svg" width="24" height="28" align="absmiddle" alt=""> Licença

[MIT](licence/Electron2D-LICENSE.txt). Você pode usar o motor em projetos livres e comerciais. As licenças de terceiros estão no [diretório licence](licence).

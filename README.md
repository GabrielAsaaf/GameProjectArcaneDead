# Arcane Dead

Projeto acadêmico da disciplina de **Programação Orientada a Objetos**: um RPG de
sobrevivência arcana em turnos, com um núcleo de regras totalmente independente de
interface e duas interfaces de apresentação diferentes construídas sobre ele — um
cliente de **console** (com renderização RGB, ASCII art e som) e um cliente
**Windows Forms** (com telas gráficas, retratos e uma arena de combate em tempo
real).

## Alunos responsáveis

- Gabriel Asaaf
- Gabriel Souza
- Alex Meurer

## Sobre o jogo

Você escolhe um mago, escolhe um mapa e enfrenta uma campanha de combates em turnos
contra mortos-vivos até derrotar o chefe final de cada região. Existem três magos
com elementos distintos (Fogo, Gelo e Pestilência), cada um com habilidades,
atributos e um estilo de jogo próprios, e três mapas com afinidades elementares,
multiplicadores de perigo e chefes exclusivos.

## Por que o projeto existe em duas interfaces

O objetivo didático central deste projeto é a **separação entre domínio e
apresentação**. As regras do jogo (`ArcaneDead`, o projeto de núcleo) não sabem se
estão sendo exibidas em texto ou em janelas gráficas — elas conversam apenas com
interfaces (`IApresentacaoCombate`, `IApresentacaoExploracao`,
`IApresentacaoCampanha`). Isso permite que a mesmíssima lógica de combate, dano,
progressão e IA de inimigos seja reaproveitada por dois clientes completamente
diferentes:

- **`ArcaneDead.Console`** — roda a campanha de verdade, turno a turno, usando o
  motor de regras do núcleo.
- **`ArcaneDead.Grafico`** — um protótipo visual em Windows Forms que reaproveita as
  mesmas entidades de domínio (magos, mapas, atributos) para montar lobby, fichas e
  uma arena de ação em tempo real construída para explorar `Graphics`/`GDI+`.

## Estrutura do repositório

```
ArcaneDead/
├── ArcaneDead.sln                 solução do Visual Studio (abre os 3 projetos)
├── Directory.Build.props          propriedades comuns a todos os projetos (TargetFramework, Nullable, etc.)
├── global.json                    fixa a versão do .NET SDK usada para compilar
├── jogar.bat                      atalho para rodar o jogo de console dentro do Windows Terminal
└── src/
    ├── ArcaneDead/                 núcleo do domínio — não depende de nenhuma interface
    │   ├── Entidades/              Personagem (base), Mago, Inimigo, Item, efeitos de estado
    │   ├── Enumeradores/           Elemento, TipoAcao, ResultadoBatalha, NivelDificuldade...
    │   ├── Excecoes/               exceções de domínio (ex.: RecursoInsuficienteException)
    │   ├── Game/                   configuração, balanceamento e resultado de partida
    │   ├── Inimigos/                mortos-vivos e o chefe de cada mapa
    │   ├── Interfaces/              contratos que a apresentação deve implementar
    │   ├── Itens/                   poções e bombas (IUsavel)
    │   ├── Magos/                   Ignis (Fogo), Nivor (Gelo), Mortis (Pestilência)
    │   ├── Mapas/                   catálogo de mapas e suas propriedades
    │   ├── Regras/                  motor de turnos, combate, exploração e campanha
    │   ├── Servicos/                salvamento/carregamento de progresso em JSON
    │   └── assets/gui/              imagens compartilhadas pela interface gráfica
    │       ├── telas/               telas de carregamento, lobby e conclusão
    │       ├── retratos/            retrato de cada mago
    │       └── mapas/               arte de fundo de cada mapa
    │
    ├── ArcaneDead.Console/          interface de texto (TrueColor + fallback + ASCII art)
    │   ├── Apresentacao/            tudo relacionado a desenhar na tela do terminal
    │   └── assets/ascii/            arte de abertura em ASCII
    │
    └── ArcaneDead.Grafico/          protótipo Windows Forms
```

## Conceitos de POO aplicados

- **Abstração e herança** — `Personagem` é uma classe abstrata da qual `Mago` e
  `Inimigo` herdam; `Mago` por sua vez é especializado em `Ignis`, `Nivor` e
  `Mortis`, cada um sobrescrevendo suas próprias habilidades e atributos. O mesmo
  vale para os inimigos (`MortoVivoFraco`, `CorredorMortoVivo`,
  `NecromanteCorrompido`, `ChefeDoMapa`).
- **Polimorfismo** — o motor de turnos (`MotorTurnos`) e o controlador de inimigo
  não perguntam "que tipo de personagem é este?"; eles chamam os mesmos métodos
  virtuais e cada subtipo decide como reagir. O mesmo princípio aparece em
  `IControladorTurno.PrioridadeDesempate`, documentado no próprio código como uma
  regra de desempate deliberadamente polimórfica.
- **Interfaces como contrato entre camadas** — `IApresentacaoCombate`,
  `IApresentacaoExploracao` e `IApresentacaoCampanha` são o único ponto de contato
  entre o núcleo de regras e qualquer interface visual. `IUsavel` padroniza como
  poções e bombas se aplicam a um alvo. `IRecompensavel` padroniza como um baú ou
  vitória concede recompensas.
- **Encapsulamento** — atributos como vida e mana em `Personagem` são privados e só
  mudam através de métodos que aplicam as regras do jogo (dano, cura, defesa),
  nunca diretamente.
- **Tratamento de exceções de domínio** — `RecursoInsuficienteException` é lançada
  pelas regras de combate quando uma ação custa mais mana do que o personagem tem,
  em vez de deixar o estado do jogo ficar inconsistente.
- **Composição sobre herança em efeitos de estado** — `EfeitoEstado` é a base de
  `Queimadura`, `Veneno`, `Regeneracao` e `Atordoamento`; um personagem carrega uma
  lista desses efeitos em vez de ter uma hierarquia rígida para cada combinação
  possível.

## Como rodar

### Pré-requisito

[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) — a versão exata é
fixada pelo `global.json`.

### Console (recomendado — é onde a campanha completa roda)

A forma mais simples é dar duplo-clique em **`jogar.bat`**: ele compila o projeto,
abre automaticamente dentro do Windows Terminal (necessário para as cores
TrueColor) e roda o jogo. Se o Windows Terminal não estiver instalado, ele avisa e
roda mesmo assim no console padrão, com uma paleta de cores mais simples.

Alternativamente, pela linha de comando, a partir da raiz do repositório:

```bat
dotnet run --project src\ArcaneDead.Console\ArcaneDead.Console.csproj -c Release
```

A janela precisa de pelo menos **100 colunas por 30 linhas** — o jogo avisa e
espera até a janela ser redimensionada, se necessário.

### Windows Forms (protótipo gráfico)

Requer Windows (o projeto usa Windows Forms, então só compila com o TFM
`net8.0-windows`):

```bat
dotnet run --project src\ArcaneDead.Grafico\ArcaneDead.Grafico.csproj -c Release
```

Ou abra `ArcaneDead.sln` no Visual Studio, defina `ArcaneDead.Grafico` como
projeto de inicialização e pressione F5.

**Controles da arena:** `WASD`/setas para mover, `Espaço` para atacar, `F11` para
tela cheia, `Esc` para voltar ao lobby.

## Progresso salvo

O console salva o progresso do jogador (partidas, vitórias, fragmentos arcanos) em
`dados/progresso.json`, ao lado do executável. Essa pasta é gerada em tempo de
execução e não é versionada (veja `.gitignore`).
"# GameProjectArcaneDead" 

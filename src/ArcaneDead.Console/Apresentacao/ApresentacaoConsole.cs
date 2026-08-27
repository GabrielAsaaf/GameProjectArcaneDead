using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Game;
using ArcaneDead.Interfaces;
using ArcaneDead.Magos;
using ArcaneDead.Mapas;
using ArcaneDead.Regras;
using ArcaneDead.Servicos;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Adaptador completo do jogo para terminal: implementa os contratos do domínio,
/// desenha cada tela no back-buffer e converte teclas em escolhas do jogador.
/// </summary>
public sealed class ApresentacaoConsole : IApresentacaoCombate, IApresentacaoCampanha, IApresentacaoExploracao
{
    private static readonly string[] Acoes = new string[5] { "⚔ ATAQUE", "✦ MAGIA", "◆ DEFESA", "▣ ITEM", "↯ FUGIR" };

    private const int DuracaoQuadroAtaqueMilissegundos = 70;

    private readonly LeitorConsole _leitor = new LeitorConsole();

    private readonly TerminalArcano _terminal = new TerminalArcano();

    private readonly ArteAscii _arteAbertura = ArteAscii.Carregar(Path.Combine(AppContext.BaseDirectory, "assets", "ascii", "abertura-original.txt"));

    /// <summary>
    /// Camada de partículas reutilizada pela tela de carregamento. Criada sob
    /// demanda e redimensionada quando o terminal muda de tamanho durante o loading.
    /// </summary>
    private CamadaParticulas? _camadaCarregamento;

    /// <summary>Contador de quadros da tela de carregamento — alimenta o pulso do logo.</summary>
    private int _quadroCarregamento;

    /// <summary>
    /// Camada de partículas do lobby — centelhas arcanas que pulsam por toda a tela.
    /// Diferente da camada de carregamento (que é Fogo), o lobby usa uma tonalidade
    /// neutra: arcano púrpura, para combinar com o "nexo" central.
    /// </summary>
    private CamadaParticulas? _camadaLobby;

    /// <summary>
    /// Tick de início do lobby (Environment.TickCount). Como o LeitorConsole bloqueia
    /// esperando tecla, não podemos contar quadros para animação contínua — em vez
    /// disso calculamos o estado atual a partir do tempo real. Assim, mesmo entre
    /// teclas, quando o jogador pressiona algo o portal já está num novo frame.
    /// </summary>
    private int _inicioTickLobby;

    /// <summary>Tick inicial do combate atual (reservado para futuras animações de combate).</summary>
    private int _inicioTickCombate;

    /// <summary>Tempo decorrido no combate em milissegundos.</summary>
    private int TempoCombateMs => Environment.TickCount - _inicioTickCombate;

    /// <summary>
    /// Número de dano flutuante atual. Quando não-null, é desenhado subindo na
    /// posição do alvo por ~600ms antes de desaparecer. Tipicamente populado
    /// pelo <see cref="Narrar"/> quando a mensagem contém um número.
    /// </summary>
    private DanoFlutuante? _danoFlutuante;

    /// <summary>Offset de tremor de tela — não-null quando um impacto está acontecendo.</summary>
    private int _tremorRestante;

    /// <summary>Flash de cor para destacar crítico ou dano — não-null quando ativo.</summary>
    private FlashTela? _flashTela;

    private struct DanoFlutuante
    {
        public int Quantidade;
        public int X;
        public int Y;
        public int InicioTick;
        public CorRgb Cor;
        public bool Critico;
    }

    private struct FlashTela
    {
        public CorRgb Cor;
        public int InicioTick;
        public int DuracaoMs;
    }

    private ContextoTurno? _contextoAtual;

    private MapaJogo? _mapaAtual;

    private string _mensagemAtual = "A arena aguarda sua decisão.";

    private int _etapaAtual;

    private int _totalEtapas;

    private int _quadroCaminhada;

    private ComandoExploracao _ultimaDirecao = ComandoExploracao.Baixo;

    private Action? _redesenharExploracao;

    private string _telaAtiva = string.Empty;

    public void PrepararTerminal()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.Title = Environment.GetEnvironmentVariable("ARCANE_DEAD_TITLE") ?? "Arcane Dead - Arena dos Mortos";
        if (!Console.IsOutputRedirected)
        {
            Console.CursorVisible = false;
            // O buffer alternativo impede que cada quadro desenhado pelo jogo entre
            // no histórico de rolagem do Windows Terminal.
            Console.Write("\u001b[?1049h\u001b[2J\u001b[H\u001b[?25l");
            AppDomain.CurrentDomain.ProcessExit += AoEncerrarProcesso;
        }
    }

    public void ExibirCarregamento()
    {
        PrepararNovaTela("Carregamento");
        // A camada de partículas persiste durante toda a tela de carregamento para
        // que as centelhas continuem se movendo entre os quadros em vez de piscar.
        // Em terminais pequenos usamos menos partículas para não saturar a tela.
        (int largura, int altura) = MedirJanelaParaCarregamento();
        _camadaCarregamento = new CamadaParticulas(
            elemento: Elemento.Fogo,
            tipo: TipoParticula.Centelhas,
            larguraMundo: largura,
            alturaMundo: altura,
            maximo: Math.Clamp(largura * altura / 80, 18, 60));

        string[] mensagens =
        [
            "Acordando o Códice...",
            "Convocando os três magos...",
            "Selando as fendas arcanas...",
            "Entrando no Reino de Véspera..."
        ];

        // 26 quadros (0,4,8,...,100). Cada passo toca um tick curto para dar a
        // sensação de "atividade" — bem como um NES faria ao carregar um nível.
        for (int progresso = 0; progresso <= 100; progresso += 4)
        {
            int indice = Math.Min(mensagens.Length - 1, progresso / 25);
            RenderizarCarregamento(progresso, mensagens[indice]);
            SistemaSom.CarregandoTick();
            TerminalArcano.Pausar(32);
            _quadroCarregamento++;
        }

        // Pequena pausa final antes de mudar de tela: o bar cheio brilha por um
        // instante para dar peso ao "ritual concluído".
        TerminalArcano.Pausar(280);
    }

    private (int Largura, int Altura) MedirJanelaParaCarregamento()
    {
        // Espelha TerminalArcano.MedirJanela, mas como ele é privado usamos uma
        // versão própria que respeita o redirecionamento. Manter uma cópia aqui é o
        // que evita expor o método interno no contrato público.
        if (Console.IsOutputRedirected)
        {
            return (118, 38);
        }
        return (Math.Max(20, Console.WindowWidth - 1), Math.Max(10, Console.WindowHeight));
    }

    public string SolicitarNome(string atual)
    {
        PrepararNovaTela("Identificacao");
        IniciarTickTela();
        // Cria a camada de partículas própria desta tela — centelhas arcanas
        // pulsantes, mesma vibe da tela de carregamento mas em tom arcano neutro.
        (int larguraMundo, int alturaMundo) = MedirJanelaParaCarregamento();
        _camadaIdentificacao = new CamadaParticulas(
            elemento: Elemento.Pestilencia,
            tipo: TipoParticula.Centelhas,
            larguraMundo: larguraMundo,
            alturaMundo: alturaMundo,
            maximo: Math.Clamp(larguraMundo * alturaMundo / 90, 16, 50));

        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        // 1) Fundo com gradiente vertical do FundoEscuro ao Fundo (púrpura arcano
        //    escuro). Mesma estratégia da tela de carregamento: gradiente dá
        //    "profundidade" sem precisar de texturas complexas.
        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);

        // 2) Borda externa em púrpura arcano.
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);

        // 3) Decorações de canto: runas ✦ em cada canto da tela, em arcano escuro,
        //    para preencher o vazio sem competir com o conteúdo central. São desenhadas
        //    nos 4 cantos, fora da área do portal/painel.
        DesenharRunasDeCanto(tela, fundo, t);

        // 4) Camada de partículas: centelhas pulsantes em toda a área interna.
        //    Dá a sensação de "santuário vivo" sem distrair do campo de texto.
        if (_camadaIdentificacao is { } camada)
        {
            camada.Redimensionar(tela.Largura, tela.Altura);
            camada.Desenhar(tela, 1, 1, tela.Largura - 2, tela.Altura - 2, fundo);
        }

        // 5) Cabeçalho retrô: "✦ PORTÃO DO SANTUÁRIO" pulsando em arcano claro,
        //    subtítulo "IDENTIFICAÇÃO DO ANDARILHO" em texto escuro, e divisor.
        double pulsoCabecalho = 0.5 + 0.5 * Math.Sin(t / 600.0);
        CorRgb corTitulo = CorRgb.Mistura(PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, pulsoCabecalho);
        tela.Texto(3, 1, "✦  PORTÃO DO SANTUÁRIO", corTitulo, fundo);
        tela.TextoCentralizado(2, "IDENTIFICAÇÃO DO ANDARILHO", PaletaRetro.TextoEscuro, fundo);
        tela.LinhaHorizontal(1, 3, tela.Largura - 2, '═', PaletaRetro.Arcano);

        // 6) Portal animado grande e centralizado no terço superior da tela.
        //    Ciclo de 3 frames (Portal → PortalPulso → PortalBrilho) com ~450ms cada.
        //    Igual à tela de carregamento e lobby — mantém consistência visual.
        int frameDoPortal = (t / 450) % 3;
        IReadOnlyList<string> artePortal = frameDoPortal switch
        {
            0 => GaleriaSprites.Portal,
            1 => GaleriaSprites.PortalPulso,
            _ => GaleriaSprites.PortalBrilho,
        };
        // Cor do portal pulsa entre arcano e arcano-claro.
        double pulsoCorPortal = 0.5 + 0.5 * Math.Sin(t / 450.0 * Math.PI);
        CorRgb corPortal = CorRgb.Mistura(PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, pulsoCorPortal);
        // Posiciona o portal centralizado no terço superior (deixa espaço para o painel
        // de selo de acesso abaixo e para o lema no rodapé).
        int larguraPortal = PaletaArcana.LarguraDaArte(artePortal);
        int portalX = Math.Max(0, (tela.Largura - larguraPortal) / 2);
        int portalY = 5;
        tela.Arte(portalX, portalY, artePortal, corPortal, fundo, larguraPortal);

        // 7) Painel "SELO DE ACESSO" — caixa maior e mais elaborada que a versão
        //    anterior. Inclui título, instrução, campo de nome e um divisor decorativo.
        // Largura escalável — em telas largas o painel cresce até 120 chars.
        int painelLargura = Math.Clamp(tela.Largura - 10, 60, 120);
        int painelX = (tela.Largura - painelLargura) / 2;
        int alturaPortal = artePortal.Count;
        // Posiciona o painel abaixo do portal + 1 linha de respiro.
        // Mas garante que painelY + painelAltura não invada o rodapé (3 linhas no fim).
        int painelAltura = 10;
        int painelYMaximo = tela.Altura - 3 - painelAltura; // limite superior do painel
        int painelY = Math.Max(portalY + alturaPortal + 2, tela.Altura / 2 - 2);
        // Se exceder o limite, move o painel pra cima (respeitando o portal).
        if (painelY > painelYMaximo)
        {
            painelY = Math.Max(portalY + alturaPortal + 1, painelYMaximo);
        }
        // Se ainda assim não couber (tela MUITO pequena), reduz altura do painel.
        if (painelY + painelAltura > tela.Altura - 3)
        {
            painelAltura = Math.Max(6, tela.Altura - 3 - painelY);
        }
        // Aura pulsante na borda do painel: mistura arcano e arcano-claro.
        double pulsoCaixa = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corCaixa = CorRgb.Mistura(PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, pulsoCaixa);
        tela.CaixaSimples(painelX, painelY, painelLargura, painelAltura, corCaixa, "SELO DE ACESSO", fundo);

        // 7a) Símbolo ✦ pulsante centralizado abaixo do título da caixa.
        CorRgb corSimbolo = CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, 0.5 + 0.5 * Math.Sin(t / 500.0));
        tela.TextoCentralizadoEm(painelX, painelY + 2, painelLargura, "✦  ✦  ✦", corSimbolo, fundo);

        // 7b) Instrução: "Diga o nome que será gravado no Códice." com hierarquia
        //     clara — texto em branco brilhante.
        tela.TextoCentralizadoEm(painelX + 2, painelY + 4, painelLargura - 4,
            "Diga o nome que será gravado no Códice.", PaletaRetro.Texto, fundo);

        // 7c) Divisor decorativo antes do campo de nome: linha de ◆ em arcano escuro.
        string divisor = new string('◆', Math.Max(3, (painelLargura - 8) / 4));
        // Centraliza o divisor com espaçamento entre cada ◆.
        int divisorX = painelX + (painelLargura - (divisor.Length * 2 - 1)) / 2;
        for (int i = 0; i < divisor.Length; i++)
        {
            tela.Caractere(divisorX + i * 2, painelY + 5, '◆', PaletaRetro.Arcano.Escurecer(0.4), fundo);
        }

        // 7d) Rótulo do campo + cursor. O rótulo fica em ciano (gelo claro) para
        //     destacar do resto do painel. O cursor ficará posicionado pelo
        //     SetCursorPosition abaixo. campoY é calculado em função de painelAltura
        //     para sempre estar dentro do painel (última linha interna).
        string rotulo = "NOME [" + atual + "]: ";
        int rotuloX = painelX + (painelLargura - rotulo.Length - 4) / 2; // centralizado com margem
        if (rotuloX < painelX + 3) rotuloX = painelX + 3;
        int campoY = painelY + painelAltura - 3; // penúltima linha interna do painel
        tela.Texto(rotuloX, campoY, rotulo, PaletaRetro.GeloClaro, fundo);

        // 7e) Cursor piscante visual (além do cursor do terminal) — um _ que pisca
        //     a cada 400ms. Como o cursor real do terminal já pisca por padrão, este
        //     é só reforço visual em caso de terminais que não suportam cursor.
        if ((t / 400) % 2 == 0)
        {
            tela.Caractere(rotuloX + rotulo.Length, campoY, '▌', PaletaRetro.ArcanoClaro, fundo);
        }

        // 8) Lema pulsante no rodapé — igual ao lobby e ao carregamento, reforçando
        //    a identidade visual do jogo.
        int lemaY = tela.Altura - 5;
        if (lemaY > painelY + painelAltura + 1)
        {
            CorRgb corLema = CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, 0.5 + 0.5 * Math.Sin(t / 600.0));
            tela.TextoCentralizado(lemaY, "\u201cToda magia deixa um eco. Toda morte cobra um nome.\u201d", corLema, fundo);
        }

        // 9) Rodapé com instruções de teclado.
        DesenharRodapeRgb(tela, "DIGITE O NOME  •  ENTER CONFIRMAR  •  ESC MANTER ATUAL", fundo);

        _terminal.Apresentar(tela);

        // 10) Posiciona o cursor real do terminal logo após o rótulo, para o jogador
        //     começar a digitar imediatamente.
        if (!Console.IsOutputRedirected)
        {
            Console.SetCursorPosition(rotuloX + rotulo.Length, campoY);
        }
        return _leitor.LerTexto(atual);
    }

    /// <summary>
    /// Desenha runas ✦ nos 4 cantos da tela, em arcano escuro. Dá a sensação de
    /// um "santuário" sem competir com o conteúdo central. As runas pulsam
    /// levemente para dar vida à borda.
    /// </summary>
    private static void DesenharRunasDeCanto(TelaConsole tela, CorRgb fundo, int t)
    {
        // Pulso sutil: as runas clareiam a cada 800ms.
        double pulso = 0.3 + 0.3 * Math.Sin(t / 800.0);
        CorRgb cor = CorRgb.Mistura(PaletaRetro.Arcano.Escurecer(0.5), PaletaRetro.Arcano, pulso);

        // Padrão de runa: 3 símbolos em L (cantos).
        // Canto superior esquerdo (após a borda).
        tela.Caractere(2, 2, '✦', cor, fundo);
        tela.Caractere(3, 2, '·', cor, fundo);
        tela.Caractere(2, 3, '·', cor, fundo);

        // Canto superior direito.
        tela.Caractere(tela.Largura - 3, 2, '✦', cor, fundo);
        tela.Caractere(tela.Largura - 4, 2, '·', cor, fundo);
        tela.Caractere(tela.Largura - 3, 3, '·', cor, fundo);

        // Canto inferior esquerdo (acima do rodapé).
        int yBase = tela.Altura - 4;
        tela.Caractere(2, yBase, '·', cor, fundo);
        tela.Caractere(2, yBase + 1, '✦', cor, fundo);
        tela.Caractere(3, yBase + 1, '·', cor, fundo);

        // Canto inferior direito.
        tela.Caractere(tela.Largura - 3, yBase, '·', cor, fundo);
        tela.Caractere(tela.Largura - 3, yBase + 1, '✦', cor, fundo);
        tela.Caractere(tela.Largura - 4, yBase + 1, '·', cor, fundo);
    }

    public void ExibirPrologo()
    {
        PrepararNovaTela("Prologo");
        IniciarTickTela();
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        // Fundo com gradiente sutil do FundoEscuro ao Fundo (púrpura arcano).
        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo, "✦  PRÓLOGO • O ECO DOS TRÊS SELOS", "REINO DE VÉSPERA", PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, t);

        // Runas de fundo.
        DesenharFundoRunicoRgb(tela, fundo);

        // Caixa central do Códice.
        int largura = Math.Min(112, tela.Largura - 10);
        int altura = Math.Min(27, tela.Altura - 10);
        int x = (tela.Largura - largura) / 2;
        int y = Math.Max(5, (tela.Altura - altura) / 2);
        tela.CaixaSimples(x, y, largura, altura, PaletaRetro.Arcano, "CÓDICE DE LYRA", fundo);

        // Portal animado.
        int frameDoPortal = (t / 450) % 3;
        IReadOnlyList<string> artePortal = frameDoPortal switch
        {
            0 => GaleriaSprites.Portal,
            1 => GaleriaSprites.PortalPulso,
            _ => GaleriaSprites.PortalBrilho,
        };
        double pulsoCor = 0.5 + 0.5 * Math.Sin(t / 450.0 * Math.PI);
        CorRgb corPortal = CorRgb.Mistura(PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, pulsoCor);
        tela.ArteCentralizadaEm(x, y + 2, largura, artePortal, corPortal);
        int alturaPortal = artePortal.Count;

        // Texto do prólogo — sempre ABAIXO do portal (y + 2 + alturaPortal + 1).
        // Se o portal for muito grande e não couber o texto, comprime para mostrar
        // apenas as primeiras linhas do prólogo.
        int textoYMin = y + 2 + alturaPortal + 1;
        int textoYMax = y + altura - 7; // reserva 3 linhas pro lema + 4 respiro
        int textoY = Math.Max(textoYMin, Math.Min(textoYMax, y + 15));
        // Quantas linhas do prólogo cabem entre textoY e o lema.
        int linhasPrologo = Math.Min(CodiceNarrativo.Prologo.Count, y + altura - 4 - textoY);
        for (int indice = 0; indice < linhasPrologo; indice++)
        {
            CorRgb cor = indice == 2 ? PaletaRetro.GeloClaro : PaletaRetro.Texto;
            tela.TextoCentralizadoEm(x + 3, textoY + indice, largura - 6, CodiceNarrativo.Prologo[indice], cor, fundo);
        }
        // Lema pulsante.
        CorRgb corLema = CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, 0.5 + 0.5 * Math.Sin(t / 600.0));
        tela.TextoCentralizadoEm(x + 3, y + altura - 3, largura - 6, "\u201cToda magia deixa um eco. Toda morte cobra um nome.\u201d", corLema, fundo);

        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  ENTRAR NO SANTUÁRIO", fundo);
        _terminal.Apresentar(tela);
        _leitor.Aguardar();
    }

    public int ExibirMenu(ProgressoJogador progresso, string aviso)
    {
        PrepararNovaTela("Lobby");
        IniciarAnimacaoLobby();
        if (Console.IsInputRedirected)
        {
            RenderizarLobby(progresso, aviso, 0);
            return _leitor.LerOpcao(0, 4);
        }
        int[] valores = new int[5] { 1, 2, 3, 4, 0 };
        int indiceAnterior = 0;
        // O callback de animação é vazio — toda a animação deriva do TempoLobbyMs
        // lido dentro do RenderizarLobby. O importante é chamar renderizar de novo
        // a cada 80ms para que o portal continue pulsando mesmo sem input.
        int indice = _leitor.LerSelecaoAnimado(
            valores.Length,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                }
                RenderizarLobby(progresso, aviso, selecionado);
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: false);
        SistemaSom.Confirmar();
        return valores[indice];
    }

    /// <summary>
    /// Inicializa a camada de partículas e o contador de tempo do lobby. Chamado
    /// uma vez por entrada no lobby — a camada sobrevive entre renders para manter
    /// a continuidade das partículas.
    /// </summary>
    private void IniciarAnimacaoLobby()
    {
        // Mesmo com saída redirecionada (testes), criamos a camada — ela só não
        // será atualizada a cada 80ms, mas o RenderizarLobby ainda a usa no frame
        // único que desenha.
        (int largura, int altura) = MedirJanelaParaCarregamento();
        _camadaLobby = new CamadaParticulas(
            elemento: Elemento.Pestilencia, // verde-arcano fica neutro no lobby
            tipo: TipoParticula.Centelhas,
            larguraMundo: largura,
            alturaMundo: altura,
            maximo: Math.Clamp(largura * altura / 110, 12, 40));
        _inicioTickLobby = Environment.TickCount;
    }

    /// <summary>
    /// Tempo decorrido no lobby em milissegundos. Usado para derivar todas as
    /// animações (portal pulsante, cursor piscante) sem precisar de um loop de
    /// renderização própria.
    /// </summary>
    private int TempoLobbyMs => Environment.TickCount - _inicioTickLobby;

    // ─── Animação compartilhada para seleções e combate ─────────────────────────
    // Como todas as telas derivam animações do relógio real (via Environment.TickCount),
    // só precisamos de um tick inicial por tela. A propriedade TempoTelaMs dá o
    // tempo decorrido desde a última chamada a IniciarTickTela — genérico o
    // suficiente para servir a quantas telas precisarem.

    /// <summary>Tick inicial da tela ativa — sobrescrito em cada PrepararNovaTela.</summary>
    private int _inicioTickTela;

    /// <summary>Camada de partículas ativa da tela de seleção de mago.</summary>
    private CamadaParticulas? _camadaSelecaoMago;

    /// <summary>Camada de partículas ativa da tela de seleção de mapa.</summary>
    private CamadaParticulas? _camadaSelecaoMapa;

    /// <summary>Camada de partículas ativa da tela de exploração.</summary>
    private CamadaParticulas? _camadaExploracao;

    /// <summary>Camada de partículas ativa da tela de identificação (solicitar nome).</summary>
    private CamadaParticulas? _camadaIdentificacao;

    /// <summary>Tempo decorrido na tela ativa (ms).</summary>
    private int TempoTelaMs => Environment.TickCount - _inicioTickTela;

    /// <summary>Inicia um novo ciclo de animação — chame ao entrar em qualquer tela animada.</summary>
    private void IniciarTickTela()
    {
        _inicioTickTela = Environment.TickCount;
    }

    public Mago SelecionarMago()
    {
        PrepararNovaTela("SelecaoMago");
        IniciarTickTela();
        IReadOnlyList<Mago> magos = CatalogoMagos.CriarTodos();
        // Inicializa a camada com o elemento do primeiro mago — antes do callback
        // de renderização para que já esteja disponível no primeiro frame.
        _camadaSelecaoMago = CriarCamadaElemental(magos[0].Elemento, TipoParticula.Esporos, 20);
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            magos.Count,
            renderizar: delegate(int selecionado)
            {
                // Toca navegação só em mudança real (não a cada 80ms).
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                    // Recria a camada de partículas com o tipo elemental do novo mago.
                    Mago m = magos[selecionado];
                    _camadaSelecaoMago = CriarCamadaElemental(m.Elemento, TipoParticula.Esporos, 20);
                }
                RenderizarSelecaoMago(magos, selecionado);
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: false);
        SistemaSom.ConvocarMago(magos[indice].Elemento);
        _terminal.Transicao(PaletaArcana.CorDoElemento(magos[indice].Elemento));
        return magos[indice];
    }

    /// <summary>
    /// Cria uma camada de partículas temática por elemento. O tipo padrão é
    /// Esporos (pulsantes) — o ideal para a "aura" do mago selecionado.
    /// </summary>
    private CamadaParticulas CriarCamadaElemental(Elemento elemento, TipoParticula tipo, int maximo)
    {
        (int largura, int altura) = MedirJanelaParaCarregamento();
        return new CamadaParticulas(elemento, tipo, largura, altura,
            maximo: Math.Clamp(largura * altura / 100, 12, maximo));
    }

    public MapaJogo SelecionarMapa()
    {
        PrepararNovaTela("SelecaoMapa");
        IniciarTickTela();
        IReadOnlyList<MapaJogo> mapas = CatalogoMapas.Todos;
        // Inicializa camada de partículas com afinidade do primeiro mapa.
        _camadaSelecaoMapa = CriarCamadaElemental(mapas[0].Afinidade, TipoParticula.Cinzas, 25);
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            mapas.Count,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                    MapaJogo m = mapas[selecionado];
                    // Partícula por bioma: cemitério = névoa (Esporos), vila = neve
                    // (Flocos), fortaleza = fagulhas (Fagulhas).
                    TipoParticula tipo = m.Id switch
                    {
                        "cemiterio" => TipoParticula.Esporos,
                        "vila" => TipoParticula.Flocos,
                        _ => TipoParticula.Fagulhas,
                    };
                    _camadaSelecaoMapa = CriarCamadaElemental(m.Afinidade, tipo, 25);
                }
                RenderizarSelecaoMapa(mapas, selecionado);
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: false);
        MapaJogo mapa = mapas[indice];
        _mapaAtual = mapa;
        SistemaSom.Transicao();
        _terminal.Transicao(PaletaArcana.CorDoElemento(mapa.Afinidade));
        return mapa;
    }

    public NivelDificuldade SelecionarDificuldade()
    {
        PrepararNovaTela("SelecaoDificuldade");
        IniciarTickTela();
        string[] nomes = new string[3] { "APRENDIZ", "MAGO", "ARQUIMAGO" };
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            nomes.Length,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                }
                RenderizarDificuldade(nomes, selecionado);
            },
            animar: null,
            indiceInicial: 1, // MAGO como padrão (equilibrado)
            permitirVoltar: false);
        SistemaSom.Confirmar();
        return (NivelDificuldade)(indice + 1);
    }

    public void ExibirExploracao(MapaExploracao mapa, Mago mago, Inimigo inimigo, int etapa, int totalEtapas, string mensagem)
    {
        PrepararNovaTela("Exploracao");
        IniciarTickTela();
        _mapaAtual = mapa.Mapa;
        _etapaAtual = etapa;
        _totalEtapas = totalEtapas;
        // Inicializa camada de partículas por bioma.
        TipoParticula tipo = _mapaAtual.Id switch
        {
            "cemiterio" => TipoParticula.Esporos,
            "vila" => TipoParticula.Flocos,
            _ => TipoParticula.Fagulhas,
        };
        _camadaExploracao = CriarCamadaElemental(_mapaAtual.Afinidade, tipo, 30);
        _redesenharExploracao = delegate
        {
            RenderizarExploracao(mapa, mago, inimigo, etapa, totalEtapas, mensagem);
        };
        RenderizarExploracao(mapa, mago, inimigo, etapa, totalEtapas, mensagem);
    }

    public ComandoExploracao SolicitarComandoExploracao()
    {
        ComandoExploracao comando = _leitor.LerComandoExploracao(_redesenharExploracao);
        if ((uint)(comando - 1) <= 3u)
        {
            _ultimaDirecao = comando;
            _quadroCaminhada++;
            // Som curto de passo — bem baixo para não cansar em sequências longas.
            SistemaSom.Navegar();
        }
        return comando;
    }

    public void ExibirStatusExploracao(Mago mago, MapaExploracao mapa)
    {
        PrepararNovaTela("StatusExploracao");
        IniciarTickTela();
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;
        IReadOnlyList<CorRgb> tons = PaletaRetro.TonsDoElemento(mago.Elemento);
        CorRgb corElem = tons[1];

        DesenharGradienteVertical(tela, fundo, corElem.Escurecer(0.85));
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, corElem, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo, "✦  CÓDICE DO MAGO", mapa.Mapa.Nome.ToUpperInvariant(), corElem, tons[2], t);

        int topo = 5;
        int altura = tela.Altura - 8;
        int larguraArte = Math.Clamp(tela.Largura / 3, 34, 58);
        int xFicha = larguraArte + 4;
        int larguraFicha = tela.Largura - xFicha - 2;
        // Caixa esquerda com sprite do mago.
        tela.CaixaSimples(2, topo, larguraArte, altura, corElem, mago.Nome.ToUpperInvariant(), fundo);
        // Sprite com gradiente vertical — calcula Y para caber SEM sobrepor o estilo.
        IReadOnlyList<string> sprite = GaleriaSprites.ObterMago(mago);
        int alturaSpriteTotal = sprite.Count;
        int larguraSprite = PaletaArcana.LarguraDaArte(sprite);
        int spriteX = 2 + Math.Max(0, (larguraArte - larguraSprite) / 2);
        // Disponível: do topo+4 até 2 linhas antes do estilo (que está em topo+altura-4).
        int alturaDisponivel = Math.Max(4, (topo + altura - 6) - (topo + 4));
        int linhasSprite = Math.Min(alturaSpriteTotal, alturaDisponivel);
        int pularSpriteTopo = Math.Max(0, alturaSpriteTotal - alturaDisponivel);
        int spriteY = topo + 4;
        for (int i = 0; i < linhasSprite; i++)
        {
            int linhaOriginal = i + pularSpriteTopo;
            double g = alturaSpriteTotal <= 1 ? 0 : (double)linhaOriginal / (alturaSpriteTotal - 1);
            CorRgb corLinha = CorRgb.Mistura(tons[0], tons[3], g);
            tela.Texto(spriteX, spriteY + i, sprite[linhaOriginal], corLinha, fundo, larguraSprite);
        }
        tela.TextoCentralizadoEm(2, topo + altura - 4, larguraArte, mago.Estilo.ToUpperInvariant(), corElem.Clarear(0.3), fundo);

        // Caixa direita: status.
        tela.CaixaSimples(xFicha, topo, larguraFicha, altura, PaletaRetro.Arcano, "STATUS DA EXPEDIÇÃO", fundo);
        tela.Barra(xFicha + 3, topo + 3, larguraFicha - 6, mago.Vida, mago.VidaMaxima,
            PaletaRetro.FogoEscuro, PaletaRetro.Fogo, "VIDA", fundo);
        tela.Barra(xFicha + 3, topo + 5, larguraFicha - 6, mago.Mana, mago.ManaMaxima,
            PaletaRetro.GeloEscuro, PaletaRetro.GeloClaro, "MANA", fundo);
        // Atributos.
        tela.Texto(xFicha + 3, topo + 8, "⚔ ", tons[3], fundo);
        tela.Texto(xFicha + 5, topo + 8, "FORÇA       ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(xFicha + 17, topo + 8, mago.Forca.ToString(), PaletaRetro.Texto, fundo);
        tela.Texto(xFicha + 3, topo + 9, "◆ ", tons[3], fundo);
        tela.Texto(xFicha + 5, topo + 9, "DEFESA      ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(xFicha + 17, topo + 9, mago.Defesa.ToString(), PaletaRetro.Texto, fundo);
        tela.Texto(xFicha + 3, topo + 10, "↯ ", tons[3], fundo);
        tela.Texto(xFicha + 5, topo + 10, "VELOCIDADE  ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(xFicha + 17, topo + 10, mago.Velocidade.ToString(), PaletaRetro.Texto, fundo);
        tela.Texto(xFicha + 3, topo + 11, "✦ ", tons[3], fundo);
        tela.Texto(xFicha + 5, topo + 11, "CRÍTICO     ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(xFicha + 17, topo + 11, mago.ChanceCritica.ToString("P0"), PaletaRetro.Texto, fundo);

        tela.Texto(xFicha + 3, topo + 13, $"NÍVEL {mago.Nivel}  •  XP {mago.Experiencia}/{mago.ExperienciaProximoNivel}", PaletaRetro.Ouro, fundo, larguraFicha - 6);
        tela.LinhaHorizontal(xFicha + 2, topo + 15, larguraFicha - 4, '─', PaletaRetro.Arcano);
        tela.Texto(xFicha + 3, topo + 17, "ENCONTROS PURIFICADOS  ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(xFicha + 25, topo + 17, $"{mapa.EncontrosConcluidos}/{mapa.Encontros.Count}", PaletaRetro.GeloClaro, fundo, larguraFicha - 28);
        tela.Texto(xFicha + 3, topo + 19, "INVENTÁRIO", PaletaRetro.Ouro, fundo);
        for (int indice = 0; indice < Math.Min(mago.Inventario.Count, Math.Max(0, altura - 22)); indice++)
        {
            tela.Texto(xFicha + 5, topo + 21 + indice, "▣ ", PaletaRetro.ArcanoClaro, fundo);
            tela.Texto(xFicha + 7, topo + 21 + indice, mago.Inventario[indice].Nome, PaletaRetro.Texto, fundo, larguraFicha - 10);
        }
        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  FECHAR CÓDICE E CONTINUAR", fundo);
        _terminal.Apresentar(tela);
        _leitor.Aguardar();
    }

    public void ExibirEstado(ContextoTurno contexto)
    {
        PrepararNovaTela("Combate");
        IniciarTickTela();
        _inicioTickCombate = Environment.TickCount;
        _contextoAtual = contexto;
        // Limpa estados de animação de combate anteriores.
        _danoFlutuante = null;
        _tremorRestante = 0;
        _flashTela = null;
        RenderizarCombate(contexto, 0, _mensagemAtual);
    }

    public TipoAcao SolicitarAcao()
    {
        if (_contextoAtual is not ContextoTurno contexto)
        {
            return TipoAcao.AtaqueBasico;
        }
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            Acoes.Length,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                }
                RenderizarCombate(contexto, selecionado, "Escolha uma ação para este turno.");
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: false);
        // Toca som específico da ação selecionada.
        switch ((TipoAcao)(indice + 1))
        {
            case TipoAcao.AtaqueBasico: SistemaSom.Ataque(); break;
            case TipoAcao.Habilidade: SistemaSom.Magia(); break;
            case TipoAcao.Defender: SistemaSom.Defesa(); break;
            case TipoAcao.Item: SistemaSom.Item(); break;
            case TipoAcao.Fugir: SistemaSom.Fuga(); break;
        }
        return (TipoAcao)(indice + 1);
    }

    public int SolicitarHabilidade(IReadOnlyList<Habilidade> habilidades)
    {
        if (_contextoAtual == null)
        {
            return -1;
        }
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            habilidades.Count,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                }
                RenderizarSobreposicaoHabilidades(habilidades, selecionado);
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: true);
        if (indice >= 0) SistemaSom.Magia();
        else SistemaSom.Voltar();
        return indice;
    }

    public int SolicitarItem(IReadOnlyList<Item> itens)
    {
        if (_contextoAtual == null)
        {
            return -1;
        }
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            itens.Count,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                }
                RenderizarSobreposicaoItens(itens, selecionado);
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: true);
        if (indice >= 0) SistemaSom.Item();
        else SistemaSom.Voltar();
        return indice;
    }

    public void Narrar(string mensagem)
    {
        _mensagemAtual = mensagem;
        if (_contextoAtual is not ContextoTurno contexto)
        {
            return;
        }
        bool magoAtaca = mensagem.StartsWith(contexto.Mago.Nome, StringComparison.OrdinalIgnoreCase);
        bool inimigoAtaca = mensagem.StartsWith(contexto.Inimigo.Nome, StringComparison.OrdinalIgnoreCase);

        // Detecta se a mensagem contém um número (dano) e extrai para o flutuante.
        // Padrões comuns: "Ignis causou 42 de dano", "Zumbi causou 18 de dano CRÍTICO".
        bool critico = mensagem.Contains("CRÍTICO", StringComparison.OrdinalIgnoreCase);
        (int dano, int numeroIdx) = ExtrairDanoDaMensagem(mensagem);

        // Toca som de impacto quando há ataque (mago ou inimigo).
        if (magoAtaca || inimigoAtaca)
        {
            if (critico) SistemaSom.Critico();
            else SistemaSom.Impacto();
            // Tremor de tela proporcional ao dano (clamp a 4 quadros máx).
            _tremorRestante = Math.Clamp(2 + dano / 20, 2, 5);
            // Flash de cor na cor do elemento do atacante.
            Elemento elemAtacante = magoAtaca ? contexto.Mago.Elemento : contexto.Inimigo.Elemento;
            CorRgb corFlash = critico ? PaletaRetro.Ouro : PaletaRetro.BrilhoDoElemento(elemAtacante);
            _flashTela = new FlashTela
            {
                Cor = corFlash,
                InicioTick = Environment.TickCount,
                DuracaoMs = critico ? 350 : 200,
            };
            // Dano flutuante só se conseguirmos posicionar.
            if (dano > 0)
            {
                // Posição aproximada do alvo: depende de quem ataca.
                int xAlvo = magoAtaca ? 70 : 25; // % da largura
                int yAlvo = tela_AlturaCombate() / 2;
                _danoFlutuante = new DanoFlutuante
                {
                    Quantidade = dano,
                    X = xAlvo,
                    Y = yAlvo,
                    InicioTick = Environment.TickCount,
                    Cor = magoAtaca ? PaletaRetro.FogoClaro : PaletaRetro.Fogo,
                    Critico = critico,
                };
            }
        }

        if (!magoAtaca && !inimigoAtaca)
        {
            RenderizarCombate(contexto, -1, mensagem);
            TerminalArcano.Pausar(90);
            return;
        }
        // Sequência de 6 quadros para a animação de projétil.
        for (int quadro = 0; quadro < 6; quadro++)
        {
            RenderizarCombate(contexto, -1, mensagem, quadro, magoAtaca);
            TerminalArcano.Pausar(DuracaoQuadroAtaqueMilissegundos);
        }
        // Dano flutuante persiste por mais 400ms após o projétil terminar.
        if (_danoFlutuante.HasValue)
        {
            for (int i = 0; i < 5; i++)
            {
                RenderizarCombate(contexto, -1, mensagem);
                TerminalArcano.Pausar(80);
            }
            _danoFlutuante = null;
        }
        _tremorRestante = 0;
        _flashTela = null;
    }

    /// <summary>Altura aproximada da área de combate — usada para posicionar dano flutuante.</summary>
    private int tela_AlturaCombate()
    {
        if (Console.IsOutputRedirected) return 38;
        return Math.Max(20, Console.WindowHeight);
    }

    /// <summary>
    /// Extrai o primeiro número inteiro de uma mensagem narrativa. Retorna
    /// (0, -1) se não houver número. Retorna (valor, índice) se houver.
    /// </summary>
    private static (int Valor, int Indice) ExtrairDanoDaMensagem(string mensagem)
    {
        int inicio = -1;
        for (int i = 0; i < mensagem.Length; i++)
        {
            if (char.IsDigit(mensagem[i]))
            {
                inicio = i;
                break;
            }
        }
        if (inicio < 0) return (0, -1);
        int fim = inicio;
        while (fim < mensagem.Length && char.IsDigit(mensagem[fim])) fim++;
        if (int.TryParse(mensagem.AsSpan(inicio, fim - inicio), out int valor))
        {
            return (valor, inicio);
        }
        return (0, -1);
    }

    public void ExibirInicioEtapa(MapaJogo mapa, Mago mago, Inimigo inimigo, int etapa, int totalEtapas)
    {
        PrepararNovaTela("InicioEtapa");
        IniciarTickTela();
        _mapaAtual = mapa;
        _etapaAtual = etapa;
        _totalEtapas = totalEtapas;
        _mensagemAtual = inimigo.Nome + " atravessou a fenda.";
        SistemaSom.Transicao();
        _terminal.Transicao(PaletaArcana.CorDoElemento(mapa.Afinidade));
        RenderizarInicioEtapa(mapa, mago, inimigo, etapa, totalEtapas);
        _leitor.Aguardar();
    }

    public void ExibirFimEtapa(ResultadoBatalha resultado, IReadOnlyList<string> mensagens)
    {
        PrepararNovaTela("FimEtapa");
        IniciarTickTela();
        // Toca som de vitória ou derrota conforme resultado.
        if (resultado == ResultadoBatalha.Vitoria) SistemaSom.Vitoria();
        else SistemaSom.Derrota();
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;
        // Cor base do resultado.
        CorRgb cor = resultado == ResultadoBatalha.Vitoria ? PaletaRetro.GeloClaro : PaletaRetro.Fogo;

        DesenharGradienteVertical(tela, fundo, cor.Escurecer(0.85));
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, cor, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo,
            "✦  " + (resultado == ResultadoBatalha.Vitoria ? "SELO PURIFICADO" : "A FENDA RESISTE"),
            $"ETAPA {_etapaAtual}/{_totalEtapas}",
            cor, cor.Clarear(0.3), t);

        int largura = Math.Min(90, tela.Largura - 8);
        int altura = Math.Min(20, tela.Altura - 10);
        int x = (tela.Largura - largura) / 2;
        int y = Math.Max(5, (tela.Altura - altura) / 2);
        // Caixa com aura pulsante na cor do resultado.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corCaixa = CorRgb.Mistura(cor, cor.Clarear(0.4), pulso);
        tela.CaixaSimples(x, y, largura, altura, corCaixa, resultado.ToString().ToUpperInvariant(), fundo);

        // Símbolo grande pulsante no topo.
        string simbolo = PaletaArcana.SimboloResultado(resultado);
        CorRgb corSimbolo = CorRgb.Mistura(cor, cor.Clarear(0.5), 0.5 + 0.5 * Math.Sin(t / 250.0));
        tela.TextoCentralizadoEm(x, y + 2, largura, simbolo, corSimbolo, fundo);
        tela.TextoCentralizadoEm(x, y + 4, largura,
            resultado == ResultadoBatalha.Vitoria
                ? "A presença hostil foi banida desta parte da arena."
                : "O ritual foi interrompido antes da purificação.",
            PaletaRetro.Texto, fundo);
        // Lista de eventos em amarelo/dourado.
        for (int indice = 0; indice < Math.Min(mensagens.Count, altura - 8); indice++)
        {
            tela.Texto(x + 4, y + 7 + indice, "◆ ", PaletaRetro.Ouro, fundo);
            tela.Texto(x + 6, y + 7 + indice, mensagens[indice], PaletaRetro.Texto, fundo, largura - 10);
        }
        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  CONTINUAR", fundo);
        _terminal.Apresentar(tela);
        _leitor.Aguardar();
    }

    public void ExibirUltimoResultado(ResultadoPartida? resultado)
    {
        PrepararNovaTela("UltimoResultado");
        IniciarTickTela();
        RenderizarResultado(resultado, "ÚLTIMA JORNADA");
        _leitor.Aguardar();
    }

    public void ExibirResultadoFinal(ResultadoPartida resultado, HistoricoPartida historico)
    {
        PrepararNovaTela("ResultadoFinal");
        IniciarTickTela();
        // Toca vitória ou derrota ao concluir a jornada.
        if (resultado.Vitoria) SistemaSom.Vitoria();
        else SistemaSom.Derrota();
        string[] opcoes = new string[2] { "RETORNAR AO LOBBY", "ABRIR CÓDICE COMPLETO" };
        int indiceAnterior = -1;
        int indice = _leitor.LerSelecaoAnimado(
            opcoes.Length,
            renderizar: delegate(int selecionado)
            {
                if (selecionado != indiceAnterior)
                {
                    SistemaSom.Navegar();
                    indiceAnterior = selecionado;
                }
                RenderizarConclusao(resultado, opcoes, selecionado);
            },
            animar: null,
            indiceInicial: 0,
            permitirVoltar: false);
        SistemaSom.Confirmar();
        if (indice == 1)
        {
            ExibirHistorico(historico.Eventos);
        }
    }

    public void ExibirCreditos()
    {
        PrepararNovaTela("Creditos");
        IniciarTickTela();
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo, "✦  CRÉDITOS E CÓDICE", "ARCANE DEAD • DEV TEAM", PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, t);
        DesenharFundoRunicoRgb(tela, fundo);

        int largura = Math.Min(92, tela.Largura - 4);
        int x = (tela.Largura - largura) / 2;
        int y = 5;
        int altura = tela.Altura - 8;
        // Caixa com aura pulsante.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corCaixa = CorRgb.Mistura(PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, pulso);
        tela.CaixaSimples(x, y, largura, altura, corCaixa, "ORDEM DOS DESENVOLVEDORES", fundo);

        // Linhas de crédito com cores RGB temáticas.
        (string Texto, CorRgb Cor)[] linhas =
        [
            ("Projeto acadêmico de Programação Orientada a Objetos", PaletaRetro.Texto),
            ("AUTORES  •  Gabriel, Alex e Gabriel", PaletaRetro.ArcanoClaro),
            ("TRÍADE ELEMENTAL", PaletaRetro.Ouro),
            ("GELO  ►  FOGO  ►  PESTILÊNCIA  ►  GELO", PaletaRetro.GeloClaro),
            ("ANTAGONISTA  •  Aster Vhal, o Necromante do Véu", PaletaRetro.FogoClaro),
            ("COMANDOS DA ARENA", PaletaRetro.Ouro),
            ("SETAS / WASD  mover e selecionar", PaletaRetro.Texto),
            ("ENTER / ESPAÇO  confirmar   •   B  abrir Códice", PaletaRetro.Texto),
            ("\u201cToda magia deixa um eco. Toda morte cobra um nome.\u201d", PaletaRetro.Ouro.Clarear(0.2)),
        ];

        int espacoInterno = Math.Max(1, altura - 4);
        for (int indice = 0; indice < linhas.Length; indice++)
        {
            int linhaY = y + 2 + indice * espacoInterno / linhas.Length;
            // Lema final pulsante.
            CorRgb cor = indice == linhas.Length - 1
                ? CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, 0.5 + 0.5 * Math.Sin(t / 600.0))
                : linhas[indice].Cor;
            tela.TextoCentralizadoEm(x, linhaY, largura, linhas[indice].Texto, cor, fundo);
        }
        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  RETORNAR AO LOBBY", fundo);
        _terminal.Apresentar(tela);
        _leitor.Aguardar();
    }

    public void MostrarAviso(string aviso)
    {
        if (aviso.Length > 0)
        {
            _mensagemAtual = aviso;
        }
    }

    private void RenderizarCarregamento(int progresso, string mensagem)
    {
        // A tela de carregamento é a primeira coisa que o jogador vê: por isso ela
        // NÃO usa CriarBase — desenha-se do zero, com fundo, partículas e o logo em
        // cor de fogo, exatamente como uma tela-título de NES faria.
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;

        // 1) Fundo: preenche tudo com a cor de fundo escura da paleta retrô.
        tela.Limpar(fundo);

        // 2) Borda externa: fina, em PaletaRetro.Borda (púrpura arcano).
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Borda, fundo: fundo);

        // 3) Atualiza e desenha a camada de partículas em toda a área interna.
        //    Centelhas pulsam em pontos fixos — dão a sensação de estrelas em um
        //    vazio arcano, sem distrair do logo.
        if (_camadaCarregamento is { } camada)
        {
            camada.Redimensionar(tela.Largura, tela.Altura);
            camada.Desenhar(tela, 1, 1, tela.Largura - 2, tela.Altura - 2, fundo);
        }

        // 4) Logo "ARCANE DEAD" com gradiente vertical do vermelho-brasa ao
        //    amarelo-fogo. A barra de progresso aquece as cores do logo à medida
        //    que sobe: em 0% tudo é FogoEscuro; em 100%, tudo é FogoBrasa.
        //    É o "ritual ascendendo".
        IReadOnlyList<string> arte = GaleriaSprites.Logo;
        int alturaArte = arte.Count;
        int larguraArte = PaletaArcana.LarguraDaArte(arte);
        int inicioArteX = Math.Max(2, (tela.Largura - larguraArte) / 2);
        int inicioArteY = Math.Max(3, (tela.Altura - alturaArte) / 2 - 3);

        // Pulso sutil: a cada 8 quadros, o logo ganha um leve clareamento de 8%,
        // como uma brasa respirando.
        double pulso = _quadroCarregamento % 16 < 8 ? 0.08 : 0;
        double aquecimento = progresso / 100.0; // 0 a 1

        for (int i = 0; i < arte.Count; i++)
        {
            string linha = arte[i];
            // Cor base: gradiente vertical do escuro (topo) ao brasa (base).
            double t = alturaArte <= 1 ? 0 : (double)i / (alturaArte - 1);
            // Mistura o gradiente vertical com o aquecimento: quando o progresso
            // sobe, todas as linhas puxam para o brasa.
            t = Math.Clamp(t * 0.6 + aquecimento * 0.4, 0, 1);
            CorRgb corLinha = CorRgb.Mistura(PaletaRetro.FogoEscuro, PaletaRetro.FogoBrasa, t);
            if (pulso > 0)
            {
                corLinha = corLinha.Clarear(pulso);
            }
            tela.Texto(inicioArteX, inicioArteY + i, linha, corLinha, fundo, larguraArte);
        }

        // 5) Lema abaixo do logo: discreto, em ouro apagado.
        int lemaY = inicioArteY + alturaArte + 2;
        if (lemaY < tela.Altura - 8)
        {
            tela.TextoCentralizado(lemaY, "\u201cToda magia deixa um eco. Toda morte cobra um nome.\u201d", PaletaRetro.Ouro.Escurecer(0.45), fundo);
        }

        // 6) Barra de carregamento com gradiente (vermelho -> amarelo).
        // Barra escalável: cresce com a tela até 140 chars (evita "barra minúscula
        // no meio de tela vazia" em 1080p fullscreen).
        int barraLargura = Math.Clamp(tela.Largura - 16, 60, 140);
        int barraX = (tela.Largura - barraLargura) / 2;
        int barraY = tela.Altura - 6;
        // Moldura da barra: um cartão discreto, sem título, com brilho próprio.
        tela.CaixaSimples(barraX - 2, barraY - 1, barraLargura + 4, 4, PaletaRetro.Borda, fundo: fundo);
        tela.Barra(barraX, barraY + 1, barraLargura, progresso, 100, PaletaRetro.Fogo, PaletaRetro.FogoBrasa, "RITUAL", fundo);

        // 7) Mensagem de carregamento centralizada acima da barra.
        //    Cor muda entre tons arcanos conforme a fase, dando variedade sem
        //    sair da paleta.
        CorRgb corMensagem = progresso < 33
            ? PaletaRetro.Texto
            : progresso < 66
                ? PaletaRetro.ArcanoClaro
                : PaletaRetro.Ouro;
        tela.TextoCentralizado(barraY, mensagem, corMensagem, fundo);

        // 8) Rodapé discreto: identidade do jogo.
        tela.TextoCentralizado(tela.Altura - 2, "\u25c6  ARCANE DEAD  \u2022  RPG DE SOBREVIVÊNCIA ARCANA  \u25c6", PaletaRetro.TextoEscuro, fundo);

        _terminal.Apresentar(tela);
    }

    private void RenderizarLobby(ProgressoJogador progresso, string aviso, int selecionado)
    {
        // O lobby é a tela onde o jogador passa mais tempo entre jornadas, então
        // merece a estética mais rica: gradiente de fundo, partículas, portal animado,
        // cursor piscante e ícones coloridos por elemento. Tudo em RGB, com fallback
        // automático para 16 cores em cmd.exe legado.
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoLobbyMs;

        // 1) Fundo com gradiente vertical sutil: do FundoEscuro (topo) ao Fundo (pé),
        //    desenhado linha a linha para preservar a divisão mesmo em telas grandes.
        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);

        // 2) Borda externa fina púrpura arcano.
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Borda, fundo: fundo);

        // 3) Cabeçalho retrô: faixa púrpura fina com "ARCANE DEAD" à esquerda e
        //    nome do jogador pulsando em arcano claro à direita.
        DesenharCabecalhoLobby(tela, fundo, progresso.NomeJogador, t);

        // 4) Partículas centelhantes em toda a área interna (exceto onde ficarão os
        //    painéis). As partículas dão "respiração" ao fundo sem distrair.
        if (_camadaLobby is { } camada)
        {
            camada.Redimensionar(tela.Largura, tela.Altura);
            camada.Desenhar(tela, 1, 4, tela.Largura - 2, tela.Altura - 8, fundo);
        }

        // 5) Layout em 3 colunas, igual ao lobby original mas com caixas simples RGB.
        int margem = 2;
        int topo = 5;
        int rodape = 3;
        int altura = tela.Altura - topo - rodape;
        // Coluna esquerda: menu — limita entre 26 e 32 chars pra deixar espaço pro portal.
        int larguraEsquerda = Math.Clamp(tela.Largura / 5, 26, 32);
        // Coluna direita: codice do jogador — limita entre 30 e 50 chars.
        int larguraDireita = Math.Clamp(tela.Largura / 3, 30, 50);
        // Coluna central: portal (37 chars de largura) — mínimo 40 pra portal + margem.
        // Se a tela for muito pequena, comprimimos as laterais pra garantir centro.
        int larguraCentro = Math.Max(40, tela.Largura - margem * 4 - larguraEsquerda - larguraDireita);
        // Se larguraCentro foi forçado pra 40 mas ainda não cabe, recalcular laterais.
        int larguraNecessaria = margem * 4 + larguraEsquerda + larguraDireita + 40;
        if (larguraNecessaria > tela.Largura)
        {
            // Tela pequena: divide o que sobra entre esquerda e direita.
            int sobra = Math.Max(20, tela.Largura - margem * 4 - 40);
            larguraEsquerda = Math.Max(20, sobra * 2 / 5);
            larguraDireita = Math.Max(20, sobra - larguraEsquerda);
        }
        larguraCentro = Math.Max(40, tela.Largura - margem * 4 - larguraEsquerda - larguraDireita);
        int xCentro = margem * 2 + larguraEsquerda;
        int xDireita = xCentro + larguraCentro + margem;

        // ── Coluna esquerda: LOBBY (menu) ────────────────────────────────────────
        tela.CaixaSimples(margem, topo, larguraEsquerda, altura, PaletaRetro.Arcano, "LOBBY", fundo);
        string[] opcoes = new string[5] { "NOVA JORNADA", "ÚLTIMO RESULTADO", "CRÉDITOS E REGRAS", "TROCAR NOME", "SAIR DO JOGO" };
        string[] icones = new string[5] { "✦", "▤", "◇", "◆", "×" };
        // Cores dos ícones: brincamos com a paleta para cada item ter um "tom" próprio
        // sem sair do esquema retro.
        CorRgb[] coresIcones =
        [
            PaletaRetro.Ouro,        // NOVA JORNADA — ouro (chamativo)
            PaletaRetro.ArcanoClaro,// ÚLTIMO RESULTADO — arcano claro
            PaletaRetro.Texto,      // CRÉDITOS E REGRAS — neutro
            PaletaRetro.GeloClaro,  // TROCAR NOME — ciano frio
            PaletaRetro.Fogo,       // SAIR — vermelho
        ];
        bool cursorVisivel = (t / 350) % 2 == 0; // Pisca a cada 700ms (350ms on, 350ms off)
        for (int indice = 0; indice < opcoes.Length; indice++)
        {
            int y = topo + 3 + indice * 3;
            bool ativo = indice == selecionado;
            DesenharOpcaoLobby(tela, margem + 2, y, larguraEsquerda - 4,
                icones[indice] + "  " + opcoes[indice],
                ativo, cursorVisivel, coresIcones[indice], fundo);
        }

        // ── Coluna central: NEXO ARCANO (portal + história + lema) ────────────────
        tela.CaixaSimples(xCentro, topo, larguraCentro, altura, PaletaRetro.Arcano, "NEXO ARCANO", fundo);

        // Portal animado em ciclo de 3 frames: Portal → PortalPulso → PortalBrilho.
        // Cada frame fica ~450ms visível, num ciclo total de ~1.35s. A cor do portal
        // também pulsa entre arcano e arcano-claro para reforçar a sensação.
        int frameDoPortal = (t / 450) % 3;
        IReadOnlyList<string> artePortal = frameDoPortal switch
        {
            0 => GaleriaSprites.Portal,
            1 => GaleriaSprites.PortalPulso,
            _ => GaleriaSprites.PortalBrilho,
        };
        // Pulso de cor: seno amortecido para evitar saturação total.
        double pulsoCor = 0.5 + 0.5 * Math.Sin(t / 450.0 * Math.PI);
        CorRgb corPortal = CorRgb.Mistura(PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, pulsoCor);
        int portalY = topo + 3;
        tela.ArteCentralizadaEm(xCentro, portalY, larguraCentro, artePortal, corPortal);
        int alturaPortal = artePortal.Count;

        // Texto narrativo abaixo do portal, com hierarquia visual clara.
        // historiaY sempre ABAIXO do portal (portalY + alturaPortal + 1).
        // Se não couber (tela muito curta), comprime tudo pra dentro do espaço.
        int historiaYMin = portalY + alturaPortal + 1;
        int historiaYMax = topo + altura - 9; // 9 linhas: 4 de texto + 4 respiro + 1 lema
        int historiaY = Math.Max(historiaYMin, Math.Min(historiaYMax, topo + 17));
        // Se o história ficou comprimido, oculta o lema pra dar espaço.
        bool temLema = historiaY + 8 < topo + altura - 3;
        tela.TextoCentralizadoEm(xCentro + 2, historiaY, larguraCentro - 4,
            "Reino de Véspera".ToUpperInvariant(), PaletaRetro.Texto, fundo);
        tela.TextoCentralizadoEm(xCentro + 2, historiaY + 2, larguraCentro - 4,
            "A Chama, a Geada e a Pestilência foram libertadas.",
            PaletaRetro.TextoEscuro, fundo);
        tela.TextoCentralizadoEm(xCentro + 2, historiaY + 4, larguraCentro - 4,
            "ALVO  •  Aster Vhal, o Necromante do Véu", PaletaRetro.Fogo, fundo);
        tela.TextoCentralizadoEm(xCentro + 2, historiaY + 6, larguraCentro - 4,
            "GUIA  •  Lyra, a Cartógrafa Cega", PaletaRetro.GeloClaro, fundo);
        // Lema pulsa levemente em ouro, como uma "inscrição mágica" — só se couber.
        if (temLema)
        {
            CorRgb corLema = CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, 0.5 + 0.5 * Math.Sin(t / 600.0));
            tela.TextoCentralizadoEm(xCentro + 2, topo + altura - 3, larguraCentro - 4,
                "\u201cToda magia deixa um eco. Toda morte cobra um nome.\u201d", corLema, fundo);
        }

        // ── Coluna direita: CÓDICE DO JOGADOR ──────────────────────────────────────
        tela.CaixaSimples(xDireita, topo, larguraDireita, altura, PaletaRetro.Borda, "CÓDICE DO JOGADOR", fundo);
        int colunaX = xDireita + 3;
        int infoY = topo + 3;
        tela.Texto(colunaX, infoY, "◆ JOGADOR       ", PaletaRetro.ArcanoClaro, fundo, larguraDireita - 6);
        tela.Texto(colunaX + 16, infoY, progresso.NomeJogador, PaletaRetro.Texto, fundo, larguraDireita - 6 - 16);

        // Estatísticas: cada uma com ícone em sua cor, valor em branco para destacar.
        tela.Texto(colunaX, infoY + 2, "⚔ PARTIDAS      ", PaletaRetro.FogoClaro, fundo);
        tela.Texto(colunaX + 16, infoY + 2, progresso.Partidas.ToString(), PaletaRetro.Texto, fundo);
        tela.Texto(colunaX, infoY + 3, "✦ VITÓRIAS      ", PaletaRetro.GeloClaro, fundo);
        tela.Texto(colunaX + 16, infoY + 3, progresso.Vitorias.ToString(), PaletaRetro.Texto, fundo);
        tela.Texto(colunaX, infoY + 4, "◇ FRAGMENTOS    ", PaletaRetro.Ouro, fundo);
        tela.Texto(colunaX + 16, infoY + 4, progresso.FragmentosArcanos.ToString(), PaletaRetro.Texto, fundo);

        // Taxa de vitórias como mini-barra — dica visual rápida do histórico.
        double taxa = progresso.Partidas > 0 ? (double)progresso.Vitorias / progresso.Partidas : 0;
        tela.Texto(colunaX, infoY + 6, "TAXA DE VITÓRIAS", PaletaRetro.TextoEscuro, fundo);
        int barraTaxaLargura = larguraDireita - 10;
        int taxaInt = (int)Math.Round(taxa * 100);
        // Barra mini: 8 chars fixos, mais legível que a barra completa.
        int barraMiniLargura = Math.Min(20, barraTaxaLargura - 16);
        if (barraMiniLargura >= 4)
        {
            int preenchido = (int)Math.Round(taxa * barraMiniLargura);
            string barraTexto = "[" + new string('█', preenchido) + new string('░', barraMiniLargura - preenchido) + "]";
            tela.Texto(colunaX, infoY + 7, barraTexto, PaletaRetro.GeloClaro, fundo);
            tela.Texto(colunaX + barraMiniLargura + 2, infoY + 7, $"{taxaInt,3}%", PaletaRetro.Texto, fundo);
        }

        tela.LinhaHorizontal(xDireita + 2, topo + 9, larguraDireita - 4, '─', PaletaRetro.Borda);
        tela.Texto(colunaX, topo + 11, "ÚLTIMA EXPEDIÇÃO", PaletaRetro.Ouro, fundo);
        DesenharResumoCompactoRgb(tela, colunaX, topo + 13, larguraDireita - 6, progresso.UltimoResultado, fundo);

        // Aviso (salvo com sucesso, etc.) — discreto, em amarelo no rodapé do painel.
        if (aviso.Length > 0)
        {
            tela.TextoQuebrado(colunaX, topo + altura - 5, larguraDireita - 6, aviso,
                PaletaRetro.Ouro, fundo, 2);
        }
        // 6) Rodapé: ajuda de teclas em cinza arcano, centralizado.
        DesenharRodapeRgb(tela, "↑↓ / WASD  NAVEGAR   •   ENTER  CONFIRMAR", fundo);

        _terminal.Apresentar(tela);
    }

    /// <summary>
    /// Gradiente vertical: preenche toda a tela com uma cor que varia de
    /// <paramref name="corTopo"/> (linha 0) a <paramref name="corBase"/> (última
    /// linha). Implementado como uma chamada Limpar(cor) por linha — mais simples
    /// que um loop de Caractere() e mesmo custo (uma única alocação de Celula por
    /// célula).
    /// </summary>
    private static void DesenharGradienteVertical(TelaConsole tela, CorRgb corTopo, CorRgb corBase)
    {
        for (int y = 0; y < tela.Altura; y++)
        {
            double t = tela.Altura <= 1 ? 0 : (double)y / (tela.Altura - 1);
            CorRgb cor = CorRgb.Mistura(corTopo, corBase, t);
            // Preenchimento horizontal: uma linha inteira da cor do gradiente.
            for (int x = 0; x < tela.Largura; x++)
            {
                tela.Caractere(x, y, ' ', cor, cor);
            }
        }
    }

    /// <summary>
    /// Cabeçalho do lobby: faixa horizontal com "ARCANE DEAD" em arcano claro à
    /// esquerda e o nome do jogador pulsando em ouro à direita. Substitui o
    /// CriarBase/Moldura para o lobby, mantendo a mesma estrutura visual mas com
    /// cores RGB.
    /// </summary>
    private static void DesenharCabecalhoLobby(TelaConsole tela, CorRgb fundo, string nomeJogador, int t)
    {
        // Linha 1: título + nome do jogador.
        tela.Texto(3, 1, "✦  ARCANE DEAD", PaletaRetro.ArcanoClaro, fundo);
        // Nome do jogador pulsando levemente em ouro — combina com o lema.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 500.0);
        CorRgb corNome = CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.3), PaletaRetro.Ouro, pulso);
        string rotuloNome = "ANFITRIÃO  " + nomeJogador.ToUpperInvariant();
        int xNome = Math.Max(3, tela.Largura - rotuloNome.Length - 3);
        tela.Texto(xNome, 1, rotuloNome, corNome, fundo);

        // Linha 2: subtítulo do lobby.
        tela.TextoCentralizado(2, "SANTUÁRIO DA FENDA", PaletaRetro.TextoEscuro, fundo);

        // Linha 3: divisor horizontal em arcano.
        tela.LinhaHorizontal(1, 3, tela.Largura - 2, '─', PaletaRetro.Arcano);
    }

    /// <summary>
    /// Versão RGB do DesenharOpcao, específica para o lobby. Diferencia do
    /// DesenharOpcao original (que usa ConsoleColor) para preservar a paleta retro.
    /// </summary>
    private static void DesenharOpcaoLobby(TelaConsole tela, int x, int y, int largura,
        string texto, bool selecionado, bool cursorVisivel, CorRgb corIcone, CorRgb fundo)
    {
        if (selecionado)
        {
            // Item ativo: preenche toda a largura com fundo arcano escuro, texto em
            // branco brilhante, e cursor "► " à esquerda (piscando).
            CorRgb fundoAtivo = PaletaRetro.Arcano.Escurecer(0.45);
            tela.Preencher(x, y, largura, 1, ' ', PaletaRetro.Texto, fundoAtivo);
            string marcador = cursorVisivel ? "► " : "  ";
            // O ícone fica em sua cor original (preserva identidade), o resto em branco.
            if (texto.Length >= 2 && texto[1] == ' ')
            {
                // Formato "X  TEXTO" — separa ícone do texto para colorir diferente.
                string icone = texto[..1];
                string resto = texto[1..];
                tela.Texto(x, y, marcador, PaletaRetro.Ouro, fundoAtivo, 2);
                tela.Texto(x + 2, y, icone, corIcone.Clarear(0.2), fundoAtivo, 1);
                tela.Texto(x + 3, y, resto, PaletaRetro.Texto, fundoAtivo, largura - 3);
            }
            else
            {
                tela.Texto(x, y, marcador + texto, PaletaRetro.Texto, fundoAtivo, largura);
            }
        }
        else
        {
            // Item inativo: ícone colorido, texto em cinza neutro.
            tela.Preencher(x, y, largura, 1, ' ', PaletaRetro.TextoEscuro, fundo);
            if (texto.Length >= 2 && texto[1] == ' ')
            {
                string icone = texto[..1];
                string resto = texto[1..];
                tela.Texto(x, y, "  ", PaletaRetro.TextoEscuro, fundo, 2);
                tela.Texto(x + 2, y, icone, corIcone, fundo, 1);
                tela.Texto(x + 3, y, resto, PaletaRetro.TextoEscuro, fundo, largura - 3);
            }
            else
            {
                tela.Texto(x, y, "  " + texto, PaletaRetro.TextoEscuro, fundo, largura);
            }
        }
    }

    /// <summary>Resumo compacto em RGB — versão retro do DesenharResumoCompacto.</summary>
    private static void DesenharResumoCompactoRgb(TelaConsole tela, int x, int y, int largura, ResultadoPartida? resultado, CorRgb fundo)
    {
        if (resultado is null)
        {
            tela.Texto(x, y, "Nenhuma jornada registrada.", PaletaRetro.TextoEscuro, fundo, largura);
            return;
        }
        CorRgb corResultado = resultado.Vitoria ? PaletaRetro.GeloClaro : PaletaRetro.Fogo;
        string simbolo = resultado.Vitoria ? "✦" : "☠";
        tela.Texto(x, y, simbolo + " " + resultado.Resultado.ToString().ToUpperInvariant(), corResultado, fundo, largura);
        tela.Texto(x, y + 2, "MAGO   ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 7, y + 2, resultado.NomeMago, PaletaRetro.Texto, fundo, largura - 7);
        tela.Texto(x, y + 3, "MAPA   ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 7, y + 3, resultado.NomeMapa, PaletaRetro.Texto, fundo, largura - 7);
        tela.Texto(x, y + 4, "PONTOS ", PaletaRetro.Ouro, fundo);
        tela.Texto(x + 7, y + 4, resultado.Pontuacao.ToString(), PaletaRetro.Texto, fundo, largura - 7);
        tela.Texto(x, y + 5, "TEMPO  ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 7, y + 5, resultado.TempoTotal.ToString(@"mm\:ss"), PaletaRetro.Texto, fundo, largura - 7);
    }

    /// <summary>Rodapé em RGB com fundo preservado e cor arcano claro.</summary>
    private static void DesenharRodapeRgb(TelaConsole tela, string texto, CorRgb fundo)
    {
        int y = tela.Altura - 3;
        tela.LinhaHorizontal(1, y, tela.Largura - 2, '─', PaletaRetro.Arcano);
        tela.TextoCentralizado(y + 1, texto, PaletaRetro.TextoEscuro, fundo);
    }

    private void RenderizarSelecaoMago(IReadOnlyList<Mago> magos, int selecionado)
    {
        Mago mago = magos[selecionado];
        FichaNarrativaMago ficha = CodiceNarrativo.ObterFicha(mago.Nome);
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        // Tons elementais do mago atual — toda a tela muda de paleta quando o
        // jogador navega, reforçando a identidade do mago focado.
        IReadOnlyList<CorRgb> tons = PaletaRetro.TonsDoElemento(mago.Elemento);
        CorRgb corElem = tons[1];
        CorRgb corElemClaro = tons[2];
        CorRgb corElemBrilho = tons[3];

        // 1) Fundo com gradiente vertical do FundoEscuro ao escuro do elemento.
        DesenharGradienteVertical(tela, fundo, corElem.Escurecer(0.85));

        // 2) Borda externa na cor do elemento.
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, corElem, fundo: fundo);

        // 3) Cabeçalho com "CÍRCULO DOS MAGOS" e subtítulo "ESCOLHA SEU SOBREVIVENTE".
        DesenharCabecalhoTela(tela, fundo, "✦  CÍRCULO DOS MAGOS", "ESCOLHA SEU SOBREVIVENTE", corElem, corElemClaro, t);

        // 4) Partículas elementais em toda a área interna.
        if (_camadaSelecaoMago is { } camada)
        {
            camada.Redimensionar(tela.Largura, tela.Altura);
            camada.Desenhar(tela, 1, 4, tela.Largura - 2, tela.Altura - 8, fundo);
        }

        // 5) Layout em 3 colunas (pesos 3:4:5).
        int margem = 2;
        int topo = 5;
        int rodape = 3;
        int altura = tela.Altura - topo - rodape;
        int[] colunas = DividirColunas(tela.Largura - margem * 4, 2, 3, 4, 5);
        int listaLargura = colunas[0];
        int arteLargura = colunas[1];
        int fichaLargura = colunas[2];
        int listaX = margem;
        int arteX = listaX + listaLargura + margem;
        int fichaX = arteX + arteLargura + margem;

        // ── Coluna esquerda: CONVOCADOS (lista de magos) ─────────────────────────
        tela.CaixaSimples(listaX, topo, listaLargura, altura, corElem, "CONVOCADOS", fundo);
        int alturaPorMago = Math.Max(3, altura / 2 / Math.Max(1, magos.Count));
        bool cursorVisivel = (t / 350) % 2 == 0;
        for (int indice = 0; indice < magos.Count; indice++)
        {
            Mago candidato = magos[indice];
            int y = topo + 2 + indice * alturaPorMago;
            IReadOnlyList<CorRgb> tonsCand = PaletaRetro.TonsDoElemento(candidato.Elemento);
            DesenharOpcaoElemental(tela, listaX + 2, y, listaLargura - 4,
                $"{PaletaArcana.SimboloElemento(candidato.Elemento)}  {candidato.Nome.ToUpperInvariant()}",
                indice == selecionado, cursorVisivel, tonsCand[1], tonsCand[2], fundo);
            tela.Texto(listaX + 4, y + 1, candidato.Estilo, PaletaRetro.TextoEscuro, fundo, listaLargura - 8);
            tela.Texto(listaX + 4, y + 2, CodiceNarrativo.ObterFicha(candidato.Nome).Titulo,
                indice == selecionado ? tonsCand[2] : tonsCand[1].Escurecer(0.4),
                fundo, listaLargura - 8);
        }

        // Ciclo elemental na base da lista — diagrama visual triangular.
        // Posiciona o ciclo logo após a lista de magos (em vez de forçar pra base).
        // Em telas grandes, isso evita um gap enorme entre a lista e o ciclo.
        int cicloDaListaY = Math.Min(topo + altura - 8, topo + 2 + magos.Count * alturaPorMago + 3);
        tela.LinhaHorizontal(listaX + 2, cicloDaListaY - 1, listaLargura - 4, '─', corElem);
        tela.Texto(listaX + 4, cicloDaListaY, "CICLO ELEMENTAL", PaletaRetro.Ouro, fundo, listaLargura - 8);
        // Diagrama de ciclo com setas e cores por elemento.
        int cicloX = listaX + 4;
        int cicloY = cicloDaListaY + 2;
        tela.Texto(cicloX, cicloY, "Gelo", PaletaRetro.GeloClaro, fundo);
        tela.Texto(cicloX + 5, cicloY, " ► ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(cicloX + 9, cicloY, "Fogo", PaletaRetro.FogoClaro, fundo);
        tela.Texto(cicloX + 13, cicloY, " ► ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(cicloX + 17, cicloY, "Pest.", PaletaRetro.VenenoClaro, fundo);
        tela.Texto(cicloX + 4, cicloY + 1, "     ◄     ◄", PaletaRetro.TextoEscuro, fundo);

        // ── Coluna central: Retrato do mago com aura pulsante ─────────────────────
        // Aura pulsante: o brilho da caixa oscila com o tempo.
        double pulsoAura = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corAura = CorRgb.Mistura(corElem, corElemBrilho, pulsoAura);
        tela.CaixaSimples(arteX, topo, arteLargura, altura, corAura, PaletaArcana.NomeElemento(mago.Elemento).ToUpperInvariant(), fundo);

        // Sprite do mago com gradiente vertical: tom escuro no topo, brilho embaixo.
        IReadOnlyList<string> spriteMago = GaleriaSprites.ObterMago(mago);
        int alturaSpriteTotal = spriteMago.Count;
        int larguraSprite = PaletaArcana.LarguraDaArte(spriteMago);
        // Reserva 5 linhas no topo (título da caixa + divisor + respiro) e 9 no pé
        // (juramento 4 + selo 3 + 2 respiros). O que sobra é o espaço pro sprite.
        int alturaDisponivelSprite = Math.Max(6, altura - 14);
        int linhasSprite = Math.Min(alturaSpriteTotal, alturaDisponivelSprite);
        int pularSpriteTopo = Math.Max(0, alturaSpriteTotal - alturaDisponivelSprite);
        int spriteY = topo + 4;
        int spriteX = arteX + Math.Max(0, (arteLargura - larguraSprite) / 2);

        for (int i = 0; i < linhasSprite; i++)
        {
            int linhaOriginal = i + pularSpriteTopo;
            string linha = spriteMago[linhaOriginal];
            double g = alturaSpriteTotal <= 1 ? 0 : (double)linhaOriginal / (alturaSpriteTotal - 1);
            CorRgb corLinha = CorRgb.Mistura(tons[0], tons[3], g);
            // Pulso: clareia sutilmente a cada 600ms.
            if ((t / 600) % 2 == 0) corLinha = corLinha.Clarear(0.1);
            tela.Texto(spriteX, spriteY + i, linha, corLinha, fundo, larguraSprite);
        }

        // Aura ao redor do sprite: anéis concêntricos de "·" pulsantes.
        DesenharAuraMago(tela, spriteX, spriteY, larguraSprite, linhasSprite, corElemClaro, t, fundo);

        // Título + Juramento abaixo do sprite — sempre ABAIXO dele, nunca sobre.
        int juramentoY = Math.Min(topo + altura - 8, spriteY + linhasSprite + 2);
        // Se o juramento não couber (sprite grande + tela pequena), comprime o texto.
        if (juramentoY + 3 > topo + altura - 4)
        {
            juramentoY = topo + altura - 7;
        }
        tela.TextoCentralizadoEm(arteX + 2, juramentoY, arteLargura - 4,
            ficha.Titulo.ToUpperInvariant(), PaletaRetro.Texto, fundo);
        tela.TextoQuebrado(arteX + 5, juramentoY + 2, arteLargura - 10,
            ficha.Juramento, PaletaRetro.TextoEscuro, fundo, 2);
        // Selo do mago em brilho elemental na base.
        tela.TextoCentralizadoEm(arteX + 2, topo + altura - 3, arteLargura - 4,
            "✦  " + ficha.Selo + "  ✦", corElemBrilho, fundo);

        // ── Coluna direita: FICHA ARCANA (stats + grimório) ──────────────────────
        tela.CaixaSimples(fichaX, topo, fichaLargura, altura, corElem, "FICHA ARCANA", fundo);
        tela.Texto(fichaX + 3, topo + 3,
            mago.Nome.ToUpperInvariant() + " • " + PaletaArcana.NomeElemento(mago.Elemento),
            PaletaRetro.Texto, fundo, fichaLargura - 6);
        tela.TextoQuebrado(fichaX + 3, topo + 5, fichaLargura - 6,
            mago.Historia, PaletaRetro.TextoEscuro, fundo, 3);

        int statsY = topo + 9;
        // Barras com gradiente elemental.
        tela.Barra(fichaX + 3, statsY, fichaLargura - 6, mago.Vida, mago.VidaMaxima,
            PaletaRetro.FogoEscuro, PaletaRetro.Fogo, "VIDA", fundo);
        tela.Barra(fichaX + 3, statsY + 2, fichaLargura - 6, mago.Mana, mago.ManaMaxima,
            PaletaRetro.GeloEscuro, PaletaRetro.GeloClaro, "MANA", fundo);

        // Atributos: ícone em brilho elemental, valor em branco.
        tela.Texto(fichaX + 3, statsY + 4, "⚔ ", corElemBrilho, fundo);
        tela.Texto(fichaX + 5, statsY + 4, $"FORÇA    {mago.Forca,2}", PaletaRetro.Texto, fundo, fichaLargura - 8);
        tela.Texto(fichaX + 3 + (fichaLargura - 6) / 2, statsY + 4, "◆ ", corElemBrilho, fundo);
        tela.Texto(fichaX + 5 + (fichaLargura - 6) / 2, statsY + 4, $"DEFESA   {mago.Defesa,2}", PaletaRetro.Texto, fundo, fichaLargura - 8 - (fichaLargura - 6) / 2);
        tela.Texto(fichaX + 3, statsY + 5, "↯ ", corElemBrilho, fundo);
        tela.Texto(fichaX + 5, statsY + 5, $"VELOC.   {mago.Velocidade,2}", PaletaRetro.Texto, fundo, fichaLargura - 8);
        tela.Texto(fichaX + 3 + (fichaLargura - 6) / 2, statsY + 5, "✦ ", corElemBrilho, fundo);
        tela.Texto(fichaX + 5 + (fichaLargura - 6) / 2, statsY + 5, $"CRÍTICO  {mago.ChanceCritica:P0}", PaletaRetro.Texto, fundo, fichaLargura - 8 - (fichaLargura - 6) / 2);

        tela.LinhaHorizontal(fichaX + 2, statsY + 7, fichaLargura - 4, '─', corElem);
        tela.Texto(fichaX + 3, statsY + 9, "GRIMÓRIO • PROGRESSÃO", PaletaRetro.Ouro, fundo);
        // ── Grimório: mostra apenas as magias que cabem na área disponível ─────────
        // Calcular quantas magias cabem entre statsY+11 e a base da caixa.
        // Cada magia ocupa 2 linhas (nome + descrição). Reservamos 2 linhas no final
        // para o respiro inferior + o bloco Vantagem/Resistência (se altura>=34).
        // Threshold baixado de 38 para 34 porque em telas 1920×1080 (45 linhas) a
        // altura interna é 37 — o bloco era silenciosamente suprimido.
        bool temVantagem = altura >= 34;
        int yBaseGrimorio = temVantagem ? topo + altura - 7 : topo + altura - 2;
        int magiasVisiveis = Math.Max(1, (yBaseGrimorio - (statsY + 11)) / 2);
        magiasVisiveis = Math.Min(magiasVisiveis, ficha.Magias.Count);
        for (int i = 0; i < magiasVisiveis; i++)
        {
            MagiaDoCodice magia = ficha.Magias[i];
            bool pronta = magia.NivelDesbloqueio == 1;
            string estado = pronta ? "PRONTA" : $"NÍVEL {magia.NivelDesbloqueio}";
            CorRgb corMagia = pronta ? corElemClaro : PaletaRetro.TextoEscuro;
            tela.Texto(fichaX + 3, statsY + 11 + i * 2, $"✦ {magia.Nome}  [{estado}]",
                corMagia, fundo, fichaLargura - 6);
            tela.Texto(fichaX + 5, statsY + 12 + i * 2, magia.Funcao,
                PaletaRetro.TextoEscuro, fundo, fichaLargura - 8);
        }
        // Se nem todas as magias couberam, mostra um indicador "..." na próxima linha.
        if (magiasVisiveis < ficha.Magias.Count)
        {
            tela.Texto(fichaX + 3, statsY + 11 + magiasVisiveis * 2, $"+ {ficha.Magias.Count - magiasVisiveis} magias em níveis superiores",
                PaletaRetro.TextoEscuro, fundo, fichaLargura - 6);
        }

        // Vantagem / Resistência na base, só se sobrar espaço.
        if (temVantagem)
        {
            int cicloYBase = topo + altura - 5;
            tela.LinhaHorizontal(fichaX + 2, cicloYBase - 1, fichaLargura - 4, '─', corElem);
            tela.Texto(fichaX + 3, cicloYBase, "▲ " + ficha.Vantagem, PaletaRetro.GeloClaro, fundo, fichaLargura - 6);
            tela.Texto(fichaX + 3, cicloYBase + 2, "▼ " + ficha.Resistencia, PaletaRetro.FogoClaro, fundo, fichaLargura - 6);
        }

        // Rodapé com ajuda de teclas.
        DesenharRodapeRgb(tela, "← → / A D  TROCAR MAGO   •   ENTER  CONVOCAR", fundo);
        _terminal.Apresentar(tela);
    }

    /// <summary>
    /// Desenha uma aura pulsante ao redor do sprite do mago: dois anéis de "·" que
    /// se expandem e contraem suavemente. Não toca nos pixels do sprite em si,
    /// só desenha nos espaços vazios ao redor.
    /// </summary>
    private static void DesenharAuraMago(TelaConsole tela, int x, int y, int largura, int altura, CorRgb cor, int t, CorRgb fundo)
    {
        // Dois anéis pulsando em fases opostas. O raio varia de 1 a 3 caracteres.
        double pulso1 = 0.5 + 0.5 * Math.Sin(t / 350.0);
        double pulso2 = 0.5 + 0.5 * Math.Sin(t / 350.0 + Math.PI);
        int raio1 = 1 + (int)Math.Round(pulso1 * 2);
        int raio2 = 1 + (int)Math.Round(pulso2 * 2);
        CorRgb cor1 = CorRgb.Mistura(cor, fundo, 0.5);
        CorRgb cor2 = CorRgb.Mistura(cor, fundo, 0.8);

        // Anel 1: borda superior
        for (int dx = -raio1; dx <= largura + raio1 - 1; dx++)
        {
            int px = x + dx;
            int py = y - raio1;
            if (dx == -raio1 || dx == largura + raio1 - 1 || dx % 3 == 0)
            {
                tela.Caractere(px, py, '·', cor1, fundo);
            }
        }
        // Anel 2: borda inferior
        for (int dx = -raio2; dx <= largura + raio2 - 1; dx++)
        {
            int px = x + dx;
            int py = y + altura + raio2 - 1;
            if (dx == -raio2 || dx == largura + raio2 - 1 || dx % 3 == 0)
            {
                tela.Caractere(px, py, '·', cor2, fundo);
            }
        }
    }

    /// <summary>
    /// Versão RGB do DesenharOpcao para a seleção de mago. Mostra o ícone na cor
    /// elemental do mago, com fundo arcano escuro quando ativo.
    /// </summary>
    private static void DesenharOpcaoElemental(TelaConsole tela, int x, int y, int largura,
        string texto, bool selecionado, bool cursorVisivel, CorRgb corElem, CorRgb corElemClaro, CorRgb fundo)
    {
        if (selecionado)
        {
            // Item ativo: fundo no tom do elemento escurecido, cursor piscante.
            CorRgb fundoAtivo = corElem.Escurecer(0.55);
            tela.Preencher(x, y, largura, 1, ' ', PaletaRetro.Texto, fundoAtivo);
            string marcador = cursorVisivel ? "► " : "  ";
            if (texto.Length >= 2 && texto[1] == ' ')
            {
                string icone = texto[..1];
                string resto = texto[1..];
                tela.Texto(x, y, marcador, PaletaRetro.Ouro, fundoAtivo, 2);
                tela.Texto(x + 2, y, icone, corElemClaro, fundoAtivo, 1);
                tela.Texto(x + 3, y, resto, PaletaRetro.Texto, fundoAtivo, largura - 3);
            }
            else
            {
                tela.Texto(x, y, marcador + texto, PaletaRetro.Texto, fundoAtivo, largura);
            }
        }
        else
        {
            tela.Preencher(x, y, largura, 1, ' ', PaletaRetro.TextoEscuro, fundo);
            if (texto.Length >= 2 && texto[1] == ' ')
            {
                string icone = texto[..1];
                string resto = texto[1..];
                tela.Texto(x, y, "  ", PaletaRetro.TextoEscuro, fundo, 2);
                tela.Texto(x + 2, y, icone, corElem.Escurecer(0.4), fundo, 1);
                tela.Texto(x + 3, y, resto, PaletaRetro.TextoEscuro, fundo, largura - 3);
            }
            else
            {
                tela.Texto(x, y, "  " + texto, PaletaRetro.TextoEscuro, fundo, largura);
            }
        }
    }

    /// <summary>
    /// Cabeçalho reutilizável para telas de seleção: "✦ TÍTULO" à esquerda em
    /// cor elemental claro, subtítulo centralizado, e divisor horizontal.
    /// </summary>
    private static void DesenharCabecalhoTela(TelaConsole tela, CorRgb fundo,
        string titulo, string subtitulo, CorRgb corElem, CorRgb corElemClaro, int t)
    {
        // Título com leve pulso de cor.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 600.0);
        CorRgb corTitulo = CorRgb.Mistura(corElem, corElemClaro, pulso);
        tela.Texto(3, 1, titulo, corTitulo, fundo);
        tela.TextoCentralizado(2, subtitulo, PaletaRetro.TextoEscuro, fundo);
        tela.LinhaHorizontal(1, 3, tela.Largura - 2, '─', corElem);
    }

    /// <summary>
    /// Divide uma largura em N colunas proporcionais aos pesos. Não usa o
    /// Moldura.DividirEmColunas para evitar criar uma Moldura só para isso.
    /// </summary>
    private static int[] DividirColunas(int larguraDisponivel, int espacamento, params int[] pesos)
    {
        int n = pesos.Length;
        int disponivel = Math.Max(n * 8, larguraDisponivel - espacamento * (n - 1));
        int somaPesos = 0;
        foreach (int p in pesos) somaPesos += Math.Max(1, p);
        int[] larguras = new int[n];
        int usado = 0;
        for (int i = 0; i < n - 1; i++)
        {
            larguras[i] = Math.Max(8, disponivel * Math.Max(1, pesos[i]) / somaPesos);
            usado += larguras[i];
        }
        larguras[n - 1] = Math.Max(8, disponivel - usado);
        return larguras;
    }

    private void RenderizarSelecaoMapa(IReadOnlyList<MapaJogo> mapas, int selecionado)
    {
        MapaJogo mapa = mapas[selecionado];
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        // Tons elementais do mapa atual.
        IReadOnlyList<CorRgb> tons = PaletaRetro.TonsDoElemento(mapa.Afinidade);
        CorRgb corElem = tons[1];
        CorRgb corElemClaro = tons[2];
        CorRgb corElemBrilho = tons[3];

        // 1) Fundo com gradiente vertical do FundoEscuro ao escuro do elemento.
        DesenharGradienteVertical(tela, fundo, corElem.Escurecer(0.85));

        // 2) Borda externa.
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, corElem, fundo: fundo);

        // 3) Cabeçalho.
        DesenharCabecalhoTela(tela, fundo, "✦  ATLAS DAS FENDAS", "SELECIONE O CAMPO DE BATALHA", corElem, corElemClaro, t);

        // 4) Partículas atmosféricas por bioma (já criadas no SelecionarMapa).
        if (_camadaSelecaoMapa is { } camada)
        {
            camada.Redimensionar(tela.Largura, tela.Altura);
            camada.Desenhar(tela, 1, 4, tela.Largura - 2, tela.Altura - 8, fundo);
        }

        // 5) Layout 2 colunas: lista à esquerda, detalhe do mapa à direita.
        // Em telas largas, expandimos a lista pra reduzir o box do mapa (senão o
        // cenário de 47 chars fica "perdido" num box de 140 chars).
        int topo = 5;
        int altura = tela.Altura - 8;
        int listaLargura = Math.Clamp(tela.Largura / 4, 28, 60);
        int mapaX = listaLargura + 4;
        int mapaLargura = tela.Largura - listaLargura - 6;

        // ── Lista de destinos ───────────────────────────────────────────────────
        tela.CaixaSimples(2, topo, listaLargura, altura, PaletaRetro.Arcano, "DESTINOS", fundo);
        bool cursorVisivel = (t / 350) % 2 == 0;
        for (int indice = 0; indice < mapas.Count; indice++)
        {
            MapaJogo candidato = mapas[indice];
            int y = topo + 4 + indice * 6;
            IReadOnlyList<CorRgb> tonsCand = PaletaRetro.TonsDoElemento(candidato.Afinidade);
            DesenharOpcaoElemental(tela, 4, y, listaLargura - 4,
                $"{indice + 1}. {candidato.Nome.ToUpperInvariant()}",
                indice == selecionado, cursorVisivel, tonsCand[1], tonsCand[2], fundo);
            // Medidor de perigo em RGB: ◆ cheios em vermelho, ◇ vazios em cinza.
            string perigo = PaletaArcana.MedidorDePerigo(candidato.MultiplicadorPerigo);
            tela.Texto(6, y + 1, "PERIGO  ", PaletaRetro.TextoEscuro, fundo);
            // Desenha o medidor caractere a caractere para colorir ◆ vs ◇.
            for (int c = 0; c < perigo.Length; c++)
            {
                char ch = perigo[c];
                CorRgb corCh = ch == '◆' ? PaletaRetro.FogoClaro : PaletaRetro.TextoEscuro;
                tela.Caractere(14 + c, y + 1, ch, corCh, fundo);
            }
        }

        // ── Painel de detalhe do mapa ───────────────────────────────────────────
        // Caixa com aura pulsante na cor do bioma.
        double pulsoAura = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corAura = CorRgb.Mistura(corElem, corElemBrilho, pulsoAura);
        tela.CaixaSimples(mapaX, topo, mapaLargura, altura, corAura, mapa.Nome.ToUpperInvariant(), fundo);

        // Cenário em ASCII com gradiente vertical do escuro ao brilho elemental.
        IReadOnlyList<string> cenario = GaleriaSprites.ObterCenario(mapa);
        int alturaCenario = cenario.Count;
        int larguraCenario = PaletaArcana.LarguraDaArte(cenario);
        int cenarioY = topo + 4;
        int cenarioX = mapaX + Math.Max(0, (mapaLargura - larguraCenario) / 2);
        for (int i = 0; i < cenario.Count; i++)
        {
            string linha = cenario[i];
            double g = alturaCenario <= 1 ? 0 : (double)i / (alturaCenario - 1);
            CorRgb corLinha = CorRgb.Mistura(tons[0], corElemBrilho, g);
            tela.Texto(cenarioX, cenarioY + i, linha, corLinha, fundo, larguraCenario);
        }

        // Informações do mapa — sempre ABAIXO do cenário (cenarioY + alturaCenario + 1).
        // Se o cenário for muito alto, comprime o infoY pra caber antes da base.
        int infoYMin = cenarioY + alturaCenario + 1;
        int infoYMax = topo + altura - 11; // reserva 11 linhas pro bloco de info (até chefe+bioma)
        int infoY = Math.Max(infoYMin, Math.Min(infoYMax, topo + 17));
        tela.LinhaHorizontal(mapaX + 2, infoY, mapaLargura - 4, '─', corElem);
        tela.Texto(mapaX + 4, infoY + 2, $"{PaletaArcana.SimboloElemento(mapa.Afinidade)} ", corElemBrilho, fundo);
        tela.Texto(mapaX + 6, infoY + 2, "AFINIDADE: ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(mapaX + 17, infoY + 2, PaletaArcana.NomeElemento(mapa.Afinidade), corElemClaro, fundo);
        tela.TextoQuebrado(mapaX + 4, infoY + 4, mapaLargura - 8, mapa.Descricao, PaletaRetro.Texto, fundo, 2);
        tela.Texto(mapaX + 4, infoY + 7, "☠ ", PaletaRetro.Fogo, fundo);
        tela.Texto(mapaX + 6, infoY + 7, "CHEFE FINAL: ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(mapaX + 19, infoY + 7, mapa.NomeChefe, PaletaRetro.FogoClaro, fundo, mapaLargura - 23);

        // Bloco "ESTRATÉGIA" — preenche o espaço vazio entre CHEFE e o bioma tag.
        // Mostra dicas de combate baseadas no elemento do bioma.
        string estrategia = mapa.Afinidade switch
        {
            Elemento.Fogo => "Dica: Gelo causa +50% de dano. Leve Nivor.",
            Elemento.Gelo => "Dica: Pestilência causa +50% de dano. Leve Mortis.",
            _ => "Dica: Fogo causa +50% de dano. Leve Ignis.",
        };
        tela.Texto(mapaX + 4, infoY + 10, "✦ ", PaletaRetro.Ouro, fundo);
        tela.Texto(mapaX + 6, infoY + 10, "ESTRATÉGIA: ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(mapaX + 18, infoY + 10, estrategia, PaletaRetro.Ouro, fundo, mapaLargura - 22);
        // Linha decorativa de "intensidade" — barra visual do perigo do bioma.
        tela.Texto(mapaX + 4, infoY + 12, "PERIGO: ", PaletaRetro.TextoEscuro, fundo);
        string perigoBarra = new string('◆', Math.Max(1, (int)Math.Round(mapa.MultiplicadorPerigo * 5)))
                           + new string('◇', Math.Max(0, 5 - (int)Math.Round(mapa.MultiplicadorPerigo * 5)));
        for (int i = 0; i < perigoBarra.Length; i++)
        {
            char c = perigoBarra[i];
            CorRgb corC = c == '◆' ? PaletaRetro.FogoClaro : PaletaRetro.TextoEscuro;
            tela.Caractere(mapaX + 12 + i * 2, infoY + 12, c, corC, fundo);
        }

        // Tag de bioma no rodapé do painel.
        string bioma = mapa.Id switch
        {
            "cemiterio" => "NÉVOA • TÚMULOS • PORTAIS PROFANOS",
            "vila" => "CRISTAIS • RUÍNAS • ECO ARCANO",
            _ => "LAVA • TORRES • ALTARES DEMONÍACOS",
        };
        tela.TextoCentralizadoEm(mapaX + 2, topo + altura - 2, mapaLargura - 4, bioma, corElem.Escurecer(0.3), fundo);

        DesenharRodapeRgb(tela, "← → / A D  EXPLORAR MAPAS   •   ENTER  ABRIR PORTAL", fundo);
        _terminal.Apresentar(tela);
    }

    private void RenderizarDificuldade(IReadOnlyList<string> nomes, int selecionado)
    {
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        // 1) Fundo com gradiente vertical do FundoEscuro ao Fundo (púrpura arcano).
        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);

        // 2) Borda externa arcano.
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);

        // 3) Cabeçalho.
        DesenharCabecalhoTela(tela, fundo, "✦  PACTO DE DIFICULDADE", "A FENDA RESPONDE À SUA CORAGEM", PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, t);

        // 4) Partículas centelhantes arcanas (próprias desta tela, não usamos
        //    campo pois a seleção de dificuldade não muda o tema — é sempre neutra).
        // Reaproveita a camada do lobby se disponível; senão, decora com runas.
        DesenharFundoRunicoRgb(tela, fundo);

        // 5) Três cartões de dificuldade.
        string[] descricoes =
        {
            "Inimigos enfraquecidos. Ideal para aprender as regras da arena.",
            "A experiência equilibrada concebida para os guardiões da Ordem.",
            "Mortos mais resistentes e agressivos. Uma escolha sem misericórdia."
        };
        // Paleta retro por dificuldade: Aprendiz = gelo (fácil), Mago = ouro (neutro),
        // Arquimago = fogo (difícil). Cada dificuldade tem 4 tons próprios.
        CorRgb[][] tonsPorDif =
        {
            [PaletaRetro.GeloEscuro, PaletaRetro.Gelo, PaletaRetro.GeloClaro, PaletaRetro.GeloBrilho],
            [PaletaRetro.Fundo, PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, PaletaRetro.Ouro.Clarear(0.3)],
            [PaletaRetro.FogoEscuro, PaletaRetro.Fogo, PaletaRetro.FogoClaro, PaletaRetro.FogoBrasa],
        };
        string[] glifos = { "◇", "✦", "☠" };
        string[] escalas = { "VIDA 65%  •  DANO 55%", "VIDA 100% •  DANO 100%", "VIDA 128% •  DANO 122%" };

        int margem = 3;
        int espaco = 2;
        int larguraCartao = (tela.Largura - margem * 2 - espaco * 2) / 3;
        int alturaCartao = Math.Min(23, tela.Altura - 11);
        int yCartao = Math.Max(7, (tela.Altura - alturaCartao) / 2);

        for (int indice = 0; indice < nomes.Count; indice++)
        {
            int x = margem + indice * (larguraCartao + espaco);
            CorRgb[] tons = tonsPorDif[indice];
            CorRgb corCartao = tons[1];
            CorRgb corClaro = tons[2];
            CorRgb corBrilho = tons[3];
            bool ativo = indice == selecionado;

            // Cartão ativo: aura pulsante na borda. Inativo: borda cinza neutra.
            CorRgb corBorda;
            if (ativo)
            {
                double pulso = 0.5 + 0.5 * Math.Sin(t / 350.0);
                corBorda = CorRgb.Mistura(corCartao, corBrilho, pulso);
            }
            else
            {
                corBorda = PaletaRetro.TextoEscuro;
            }
            // Fundo do cartão: preenchido com a cor escura do elemento se ativo,
            // transparente (só o fundo da tela) se inativo.
            CorRgb? fundoCartao = ativo ? tons[0].Escurecer(0.3) : null;

            // Pintar o interior do cartão com fundo escuro do elemento se ativo.
            if (ativo)
            {
                CorRgb f = tons[0].Escurecer(0.5);
                for (int dy = 1; dy < alturaCartao - 1; dy++)
                {
                    for (int dx = 1; dx < larguraCartao - 1; dx++)
                    {
                        tela.Caractere(x + dx, yCartao + dy, ' ', f, f);
                    }
                }
            }
            tela.CaixaSimples(x, yCartao, larguraCartao, alturaCartao, corBorda, nomes[indice], fundoCartao ?? fundo);

            // Glifo grande no topo do cartão, pulsante se ativo.
            double pulsoGlifo = ativo ? (0.5 + 0.5 * Math.Sin(t / 250.0)) : 0;
            CorRgb corGlifo = ativo
                ? CorRgb.Mistura(corClaro, corBrilho, pulsoGlifo)
                : PaletaRetro.TextoEscuro;
            // Glifo escalado: 3 caracteres do mesmo símbolo para dar peso.
            string glifoGrande = $"{glifos[indice]}  {glifos[indice]}  {glifos[indice]}";
            tela.TextoCentralizadoEm(x, yCartao + 3, larguraCartao, glifoGrande, corGlifo, fundoCartao ?? fundo);

            // Descrição.
            tela.TextoQuebrado(x + 3, yCartao + 6, larguraCartao - 6, descricoes[indice],
                ativo ? PaletaRetro.Texto : PaletaRetro.TextoEscuro, fundoCartao ?? fundo, 4);

            // Escala de números.
            tela.TextoCentralizadoEm(x, yCartao + alturaCartao - 4, larguraCartao, escalas[indice],
                ativo ? corClaro : PaletaRetro.TextoEscuro, fundoCartao ?? fundo);

            // Marcador "SELECIONADO".
            if (ativo)
            {
                // Pisca a cada 600ms.
                bool marcadorVisivel = (t / 300) % 2 == 0;
                if (marcadorVisivel)
                {
                    tela.TextoCentralizadoEm(x, yCartao + alturaCartao - 2, larguraCartao,
                        "▲ SELECIONADO ▲", PaletaRetro.Ouro, fundoCartao ?? fundo);
                }
            }
        }

        DesenharRodapeRgb(tela, "← → / A D  ALTERAR PACTO   •   ENTER  SELAR", fundo);
        _terminal.Apresentar(tela);
    }

    /// <summary>Versão RGB do fundo rúnico — desenha "·" esparsos em arcano escuro.</summary>
    private static void DesenharFundoRunicoRgb(TelaConsole tela, CorRgb fundo)
    {
        // Mesma distribuição do DesenharFundoRunico original, mas em RGB e preservando
        // o fundo da tela (não usa ConsoleColor DarkGray que quebraria o gradiente).
        CorRgb cor = PaletaRetro.Arcano.Escurecer(0.6);
        for (int y = 6; y < tela.Altura - 4; y += 6)
        {
            for (int x = 3 + y * 3 % 17; x < tela.Largura - 3; x += 31)
            {
                tela.Caractere(x, y, '·', cor, fundo);
            }
        }
    }

    private void RenderizarExploracao(MapaExploracao mapa, Mago mago, Inimigo inimigo, int etapa, int totalEtapas, string mensagem)
    {
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        // Tons elementais do bioma atual.
        IReadOnlyList<CorRgb> tonsMapa = PaletaRetro.TonsDoElemento(mapa.Mapa.Afinidade);
        CorRgb corMapa = tonsMapa[1];
        CorRgb corMapaClaro = tonsMapa[2];

        // 1) Fundo com gradiente vertical do escuro ao elemento do bioma.
        DesenharGradienteVertical(tela, fundo, corMapa.Escurecer(0.85));

        // 2) Borda externa.
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, corMapa, fundo: fundo);

        // 3) Cabeçalho.
        DesenharCabecalhoTela(tela, fundo,
            "✦  EXPLORAÇÃO  •  " + mapa.Mapa.Nome.ToUpperInvariant(),
            $"CAÇADA {etapa}/{totalEtapas}",
            corMapa, corMapaClaro, t);

        int topo = 5;
        int altura = tela.Altura - 8;
        int larguraPainel = Math.Clamp(tela.Largura / 4, 32, 48);
        int larguraMapa = tela.Largura - larguraPainel - 3;
        int xPainel = larguraMapa + 2;

        // 4) Caixa do mapa.
        tela.CaixaSimples(1, topo, larguraMapa, altura, corMapa, "MAPA EM MOVIMENTO", fundo);
        // Caixa do painel direito.
        tela.CaixaSimples(xPainel, topo, larguraPainel, altura, PaletaRetro.Arcano, "CÓDICE DA CAÇADA", fundo);

        // 5) Desenha o terreno em RGB (PaletaArcana.CorRgbDoTerreno), com o mesmo
        //    fundo do resto do quadro — antes ficava em ConsoleColor puro e sem
        //    fundo, quebrando o gradiente do jogo bem na tela do mapa.
        DesenharTerrenoExploracao(tela, mapa, mago, 2, topo + 1, larguraMapa - 2, altura - 2, fundo);

        // 6) Partículas atmosféricas por bioma, dentro do mapa.
        if (_camadaExploracao is { } camada)
        {
            camada.Redimensionar(larguraMapa - 2, altura - 2);
            camada.Desenhar(tela, 2, topo + 1, larguraMapa - 2, altura - 2, fundo);
        }

        // 7) Painel lateral em RGB.
        DesenharPainelExploracaoRgb(tela, mapa, mago, inimigo, etapa, totalEtapas, mensagem, xPainel, topo, larguraPainel, altura, fundo);

        // 8) Rodapé.
        DesenharRodapeRgb(tela, "SETAS / WASD  CAMINHAR   •   B  CÓDICE   •   ALCANCE ☠ PARA COMBATER", fundo);
        _terminal.Apresentar(tela);
    }

    /// <summary>Versão RGB do painel de exploração.</summary>
    private static void DesenharPainelExploracaoRgb(TelaConsole tela, MapaExploracao mapa, Mago mago, Inimigo inimigo, int etapa, int totalEtapas, string mensagem, int x, int y, int largura, int altura, CorRgb fundo)
    {
        int interno = largura - 6;
        // Faixas verticais do painel — calculadas para não se sobreporem.
        // faixaAlvo: começa depois das 3 barras + atributos + 1 linha de separação.
        // faixaRegistro: começa depois do bloco alvo (8 linhas) — mas em telas grandes
        // empurra pra 80% da altura pra evitar espaço vazio no fundo do painel.
        int faixaAlvo = y + Math.Max(11, altura * 30 / 100);
        int faixaRegistro = Math.Max(faixaAlvo + 9, y + altura * 75 / 100);
        // Garante que faixaRegistro esteja no mínimo 3 linhas acima do fim do painel.
        if (faixaRegistro > y + altura - 4)
        {
            faixaRegistro = y + altura - 4;
        }

        IReadOnlyList<CorRgb> tonsMago = PaletaRetro.TonsDoElemento(mago.Elemento);

        // Mago: nome + barras + atributos.
        tela.Texto(x + 3, y + 2, $"{PaletaArcana.SimboloElemento(mago.Elemento)} ", tonsMago[3], fundo);
        tela.Texto(x + 5, y + 2, mago.Nome.ToUpperInvariant(), PaletaRetro.Texto, fundo, interno);
        tela.Barra(x + 3, y + 4, interno, mago.Vida, mago.VidaMaxima,
            PaletaRetro.FogoEscuro, PaletaRetro.Fogo, "VIDA", fundo);
        tela.Barra(x + 3, y + 5, interno, mago.Mana, mago.ManaMaxima,
            PaletaRetro.GeloEscuro, PaletaRetro.GeloClaro, "MANA", fundo);
        tela.Barra(x + 3, y + 6, interno, mago.Experiencia, Math.Max(1, mago.ExperienciaProximoNivel),
            PaletaRetro.Arcano.Escurecer(0.4), PaletaRetro.ArcanoClaro, "XP", fundo);
        // Atributos compactos (preenchia espaço vazio entre barras e alvo).
        tela.Texto(x + 3, y + 8, "⚔ ", tonsMago[3], fundo);
        tela.Texto(x + 5, y + 8, $"FOR {mago.Forca}", PaletaRetro.Texto, fundo, interno / 3);
        tela.Texto(x + 3 + interno / 3, y + 8, "◆ ", tonsMago[3], fundo);
        tela.Texto(x + 5 + interno / 3, y + 8, $"DEF {mago.Defesa}", PaletaRetro.Texto, fundo, interno / 3);
        tela.Texto(x + 3 + interno * 2 / 3, y + 8, "↯ ", tonsMago[3], fundo);
        tela.Texto(x + 5 + interno * 2 / 3, y + 8, $"VEL {mago.Velocidade}", PaletaRetro.Texto, fundo, interno / 3);
        // Efeitos ativos (se houver) — preenche mais uma linha útil.
        string efeitos = PaletaArcana.DescreverEfeitos(mago);
        if (!string.IsNullOrEmpty(efeitos) && efeitos != "SEM EFEITOS")
        {
            tela.Texto(x + 3, y + 9, "✦ ", PaletaRetro.ArcanoClaro, fundo);
            tela.Texto(x + 5, y + 9, efeitos, PaletaRetro.ArcanoClaro, fundo, interno - 2);
        }

        // Bloco do alvo.
        tela.LinhaHorizontal(x + 2, faixaAlvo - 1, largura - 4, '─', PaletaRetro.Arcano);
        tela.Texto(x + 3, faixaAlvo, "PRESENÇA HOSTIL", PaletaRetro.Fogo, fundo, interno);
        tela.TextoQuebrado(x + 3, faixaAlvo + 1, interno, "☠ " + inimigo.Nome, PaletaRetro.Texto, fundo, 2);
        tela.Texto(x + 3, faixaAlvo + 3, "DISTÂNCIA  ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 14, faixaAlvo + 3, $"{mapa.DistanciaAteEncontro,3} passos", PaletaRetro.Ouro, fundo, interno - 14);
        tela.Texto(x + 3, faixaAlvo + 4, "DIREÇÃO    ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 14, faixaAlvo + 4, ObterDirecaoDoAlvo(mapa), PaletaRetro.GeloClaro, fundo, interno - 14);
        tela.Texto(x + 3, faixaAlvo + 5, "ETAPA      ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 14, faixaAlvo + 5, $"{etapa}/{totalEtapas}", PaletaRetro.Texto, fundo, interno - 14);
        tela.Texto(x + 3, faixaAlvo + 6, "PROGRESSO  ", PaletaRetro.TextoEscuro, fundo);
        // Progresso em RGB: ◆ verdes, ☠ vermelho, ○ cinza.
        string progresso = CriarProgressoEncontros(mapa);
        for (int i = 0; i < progresso.Length; i++)
        {
            char c = progresso[i];
            CorRgb corC = c == '◆' ? PaletaRetro.GeloClaro : c == '☠' ? PaletaRetro.Fogo : PaletaRetro.TextoEscuro;
            tela.Caractere(x + 14 + i, faixaAlvo + 6, c, corC, fundo);
        }

        // Legenda se sobrar espaço.
        if (faixaRegistro - faixaAlvo >= 10)
        {
            tela.Texto(x + 3, faixaAlvo + 8, "LEGENDA", PaletaRetro.ArcanoClaro, fundo, interno);
            tela.Texto(x + 3, faixaAlvo + 9, "☠ alvo   ○ futuro   ◇ purificado", PaletaRetro.TextoEscuro, fundo, interno);
        }

        // Bloco de registro.
        tela.LinhaHorizontal(x + 2, faixaRegistro - 1, largura - 4, '─', PaletaRetro.Arcano);
        tela.Texto(x + 3, faixaRegistro, "REGISTRO", PaletaRetro.Ouro, fundo, interno);
        tela.TextoQuebrado(x + 3, faixaRegistro + 1, interno, mensagem, PaletaRetro.Texto, fundo, Math.Max(1, y + altura - faixaRegistro - 2));
    }

    private void DesenharTerrenoExploracao(TelaConsole tela, MapaExploracao mapa, Mago mago, int x, int y, int largura, int altura, CorRgb fundo)
    {
        int cameraX = Math.Clamp(mapa.PosicaoJogador.X - largura / 2, 0, Math.Max(0, mapa.Largura - largura));
        int cameraY = Math.Clamp(mapa.PosicaoJogador.Y - altura / 2, 0, Math.Max(0, mapa.Altura - altura));
        int margemX = Math.Max(0, (largura - mapa.Largura) / 2);
        int margemY = Math.Max(0, (altura - mapa.Altura) / 2);
        for (int linha = 0; linha < altura; linha++)
        {
            for (int coluna = 0; coluna < largura; coluna++)
            {
                int mundoX = cameraX + coluna - margemX;
                int mundoY = cameraY + linha - margemY;
                char simbolo = mapa.ObterTerreno(mundoX, mundoY);
                CorRgb cor = PaletaArcana.CorRgbDoTerreno(mapa.Mapa, simbolo, fundo);
                if (mapa.EhEncontroAtivo(mundoX, mundoY))
                {
                    simbolo = ((_quadroCaminhada % 2 == 0) ? '☠' : '¤');
                    cor = PaletaRetro.Fogo;
                }
                else if (mapa.EhEncontroConcluido(mundoX, mundoY))
                {
                    simbolo = '◇';
                    cor = PaletaRetro.VenenoClaro;
                }
                else if (mapa.EhEncontroFuturo(mundoX, mundoY))
                {
                    simbolo = '○';
                    cor = PaletaRetro.TextoEscuro;
                }
                tela.Caractere(x + coluna, y + linha, simbolo, cor, fundo);
            }
        }
        string coordenadas = $" POS {mapa.PosicaoJogador.X:000}:{mapa.PosicaoJogador.Y:00}  •  ALVO {mapa.EncontroAtivo.X:000}:{mapa.EncontroAtivo.Y:00} ";
        tela.Texto(x + 2, y + 1, coordenadas, PaletaRetro.Texto, fundo, Math.Max(0, largura - 4));
        DesenharBussola(tela, x + largura - 11, y + 1, mapa, fundo);
        int jogadorX = x + margemX + mapa.PosicaoJogador.X - cameraX;
        int jogadorY = y + margemY + mapa.PosicaoJogador.Y - cameraY;
        DesenharMagoNoMapa(tela, jogadorX, jogadorY, mago, fundo);
    }

    private static void DesenharBussola(TelaConsole tela, int x, int y, MapaExploracao mapa, CorRgb fundo)
    {
        int dx = mapa.EncontroAtivo.X - mapa.PosicaoJogador.X;
        int dy = mapa.EncontroAtivo.Y - mapa.PosicaoJogador.Y;
        char horizontal = ((dx == 0) ? '•' : ((dx > 0) ? '►' : '◄'));
        char vertical = ((dy == 0) ? '•' : ((dy > 0) ? '▼' : '▲'));
        tela.Texto(x, y, $"N {vertical} {horizontal}", PaletaRetro.GeloClaro, fundo, 9);
    }

    private void DesenharMagoNoMapa(TelaConsole tela, int x, int y, Mago mago, CorRgb fundo)
    {
        IReadOnlyList<string> sprite = ObterSpriteCaminhada(_ultimaDirecao, _quadroCaminhada);
        int largura = PaletaArcana.LarguraDaArte(sprite);
        tela.Arte(x - largura / 2, y - sprite.Count + 1, sprite, PaletaRetro.CorDoElemento(mago.Elemento), fundo);
        tela.Caractere(x, y + 1, (_quadroCaminhada % 2 == 0) ? '·' : '\u02d9', PaletaRetro.TextoEscuro, fundo);
    }

    private static IReadOnlyList<string> ObterSpriteCaminhada(ComandoExploracao direcao, int quadro)
    {
        bool passoAlternado = quadro % 2 != 0;
        return direcao switch
        {
            ComandoExploracao.Cima => new string[5]
            {
                "   /\\   ",
                "  /__\\  ",
                "  (··)  ",
                " ╭/◆\\╮ ",
                passoAlternado ? "  /  \\  " : "  \\  /  "
            },
            ComandoExploracao.Esquerda => new string[5]
            {
                "   /\\   ",
                "  /__\\  ",
                "  (◉ )◄ ",
                "═╾/◆\\   ",
                passoAlternado ? "  / \\   " : "  \\ /   "
            },
            ComandoExploracao.Direita => new string[5]
            {
                "   /\\   ",
                "  /__\\  ",
                " ►( ◉)  ",
                "   /◆\\╼═",
                passoAlternado ? "   / \\  " : "   \\ /  "
            },
            _ => new string[5]
            {
                "   /\\   ",
                "  /__\\  ",
                "  (◉◉)  ",
                " ╭/◆\\╮ ",
                passoAlternado ? "  / \\   " : "  \\ /   "
            },
        };
    }

    private static string ObterDirecaoDoAlvo(MapaExploracao mapa)
    {
        int deslocamentoX = mapa.EncontroAtivo.X - mapa.PosicaoJogador.X;
        int deslocamentoY = mapa.EncontroAtivo.Y - mapa.PosicaoJogador.Y;
        string text = ((deslocamentoX > 0) ? "LESTE ►" : ((deslocamentoX >= 0) ? string.Empty : "◄ OESTE"));
        string horizontal = text;
        text = ((deslocamentoY > 0) ? "SUL ▼" : ((deslocamentoY >= 0) ? string.Empty : "NORTE ▲"));
        string vertical = text;
        return string.Join("  ", new string[2] { horizontal, vertical }.Where((string valor) => valor.Length > 0));
    }

    private static string CriarProgressoEncontros(MapaExploracao mapa)
    {
        List<string> marcadores = new List<string>();
        for (int indice = 0; indice < mapa.Encontros.Count; indice++)
        {
            if (indice < mapa.EncontrosConcluidos)
            {
                marcadores.Add("◆");
            }
            else if (indice == mapa.EncontrosConcluidos)
            {
                marcadores.Add("☠");
            }
            else
            {
                marcadores.Add("○");
            }
        }
        return string.Join("─", marcadores);
    }

    private void RenderizarInicioEtapa(MapaJogo mapa, Mago mago, Inimigo inimigo, int etapa, int totalEtapas)
    {
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;
        IReadOnlyList<CorRgb> tonsMapa = PaletaRetro.TonsDoElemento(mapa.Afinidade);
        CorRgb corMapa = tonsMapa[1];

        DesenharGradienteVertical(tela, fundo, corMapa.Escurecer(0.85));
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, corMapa, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo,
            "✦  " + mapa.Nome.ToUpperInvariant(),
            $"ENCONTRO {etapa}/{totalEtapas}",
            corMapa, tonsMapa[2], t);

        int arenaY = 5;
        int arenaAltura = tela.Altura - 8;
        // Caixa com aura pulsante na cor do bioma.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corCaixa = CorRgb.Mistura(corMapa, tonsMapa[3], pulso);
        tela.CaixaSimples(1, arenaY, tela.Largura - 2, arenaAltura, corCaixa, "PORTAL DE COMBATE", fundo);

        // Cenário de fundo com gradiente.
        IReadOnlyList<string> cenario = GaleriaSprites.ObterCenario(mapa);
        int cenarioY = arenaY + 2;
        int cenarioX = 1 + Math.Max(0, (tela.Largura - 2 - PaletaArcana.LarguraDaArte(cenario)) / 2);
        for (int i = 0; i < cenario.Count; i++)
        {
            double g = cenario.Count <= 1 ? 0 : (double)i / (cenario.Count - 1);
            CorRgb corLinha = CorRgb.Mistura(tonsMapa[0].Escurecer(0.5), tonsMapa[2].Escurecer(0.5), g);
            tela.Texto(cenarioX, cenarioY + i, cenario[i], corLinha, fundo, cenario[i].Length);
        }

        // Sprites com gradiente — ancorados no "chão" (1 linha antes da borda
        // inferior da arena), como no combate. Em telas grandes isso evita sprites
        // "perdidos no meio" da arena com espaço vazio abaixo.
        int divisor = tela.Largura / 2;
        int magoLargura = divisor - 3;
        int inimigoLargura = tela.Largura - divisor - 3;
        int chao = arenaY + arenaAltura - 3;
        // Linha de chão decorativa.
        tela.LinhaHorizontal(1, chao, tela.Largura - 2, '═', PaletaRetro.TextoEscuro);
        tela.LinhaHorizontal(1, chao + 1, tela.Largura - 2, '▒', corMapa);
        IReadOnlyList<string> arteMago = GaleriaSprites.ObterMago(mago);
        IReadOnlyList<string> arteInimigo = GaleriaSprites.ObterInimigo(inimigo);
        // Sprite Y = chao - alturaSprite (ancorado no chão).
        int spriteY = chao - Math.Max(arteMago.Count, arteInimigo.Count);
        int spriteYInimigo = chao - arteInimigo.Count;
        // Garante que spriteY não fique antes do topo da arena.
        if (spriteY < arenaY + 4) spriteY = arenaY + 4;
        if (spriteYInimigo < arenaY + 4) spriteYInimigo = arenaY + 4;

        IReadOnlyList<CorRgb> tonsMago = PaletaRetro.TonsDoElemento(mago.Elemento);
        int larguraMagoSprite = PaletaArcana.LarguraDaArte(arteMago);
        int xMagoSprite = 2 + Math.Max(0, (magoLargura - larguraMagoSprite) / 2);
        for (int i = 0; i < arteMago.Count; i++)
        {
            int yLinha = spriteY + i;
            if (yLinha >= chao) break; // não desenha sobre o chão
            double g = arteMago.Count <= 1 ? 0 : (double)i / (arteMago.Count - 1);
            CorRgb corLinha = CorRgb.Mistura(tonsMago[0], tonsMago[3], g);
            tela.Texto(xMagoSprite, yLinha, arteMago[i], corLinha, fundo, larguraMagoSprite);
        }

        IReadOnlyList<CorRgb> tonsInimigo = PaletaRetro.TonsDoElemento(inimigo.Elemento);
        int larguraInimigoSprite = PaletaArcana.LarguraDaArte(arteInimigo);
        int xInimigoSprite = divisor + 1 + Math.Max(0, (inimigoLargura - larguraInimigoSprite) / 2);
        for (int i = 0; i < arteInimigo.Count; i++)
        {
            int yLinha = spriteYInimigo + i;
            if (yLinha >= chao) break; // não desenha sobre o chão
            double g = arteInimigo.Count <= 1 ? 0 : (double)i / (arteInimigo.Count - 1);
            CorRgb corLinha = CorRgb.Mistura(tonsInimigo[0], tonsInimigo[3], g);
            tela.Texto(xInimigoSprite, yLinha, arteInimigo[i], corLinha, fundo, larguraInimigoSprite);
        }

        // Nomes em branco brilhante.
        tela.TextoCentralizadoEm(2, arenaY + 3, magoLargura, mago.Nome.ToUpperInvariant(), PaletaRetro.Texto, fundo);
        tela.TextoCentralizadoEm(divisor + 1, arenaY + 3, inimigoLargura, inimigo.Nome.ToUpperInvariant(), PaletaRetro.Texto, fundo);
        // "VS" pulsante em ouro.
        CorRgb corVs = CorRgb.Mistura(PaletaRetro.Ouro.Escurecer(0.4), PaletaRetro.Ouro, 0.5 + 0.5 * Math.Sin(t / 500.0));
        tela.TextoCentralizado(arenaY + arenaAltura / 2, "◄━━━━━━  VS  ━━━━━━►", corVs, fundo);

        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  ENTRAR NA ARENA", fundo);
        _terminal.Apresentar(tela);
    }

    private void RenderizarCombate(ContextoTurno contexto, int acaoSelecionada, string mensagem, int quadroAcao = -1, bool ataqueDoMago = true)
    {
        // O combate é a tela mais importante do jogo — merece a estética mais rica:
        // gradiente elemental de fundo, sprites com gradiente vertical, HUD pulsante
        // quando vida baixa, projétil colorido, dano flutuante, tremor e flash.
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        // TempoTelaMs dá o t global; TempoCombateMs pode ser usado futuramente para
        // animações específicas de combate (ex.: pulso da borda por rodada).
        int t = TempoTelaMs;
        _ = TempoCombateMs; // marca uso do campo (reservado para animações futuras)

        // Tons elementais do mapa atual.
        Elemento elemMapa = _mapaAtual?.Afinidade ?? Elemento.Pestilencia;
        IReadOnlyList<CorRgb> tonsMapa = PaletaRetro.TonsDoElemento(elemMapa);
        CorRgb corMapa = tonsMapa[1];

        // 1) Fundo: gradiente vertical do escuro ao elemento do mapa.
        DesenharGradienteVertical(tela, fundo, corMapa.Escurecer(0.85));

        // 2) Tremor de tela: aplica offset aleatório se ativo.
        int tremorX = 0, tremorY = 0;
        if (_tremorRestante > 0)
        {
            // Offset pseudo-aleatório determinístico por tick.
            int s = Environment.TickCount;
            tremorX = ((s >> 3) & 3) - 1;
            tremorY = ((s >> 5) & 3) - 1;
            _tremorRestante--;
        }

        // 3) Borda externa pulsante se houver flash ativo, senão fixa.
        CorRgb corBorda = PaletaRetro.Arcano;
        if (_flashTela is { } flash)
        {
            int idade = Environment.TickCount - flash.InicioTick;
            if (idade < flash.DuracaoMs)
            {
                double alpha = 1 - (double)idade / flash.DuracaoMs;
                corBorda = CorRgb.Mistura(PaletaRetro.Arcano, flash.Cor, alpha);
            }
            else
            {
                _flashTela = null;
            }
        }
        tela.CaixaSimples(tremorX, tremorY, tela.Largura, tela.Altura, corBorda, fundo: fundo);

        // 4) Cabeçalho.
        DesenharCabecalhoTela(tela, fundo,
            "✦  ARENA  •  " + (_mapaAtual?.Nome ?? "FENDA ARCANA"),
            $"ENCONTRO {_etapaAtual}/{Math.Max(1, _totalEtapas)}  •  RODADA {contexto.Rodada:00}",
            corMapa, tonsMapa[2], t);

        int alturaRodape = 6;
        int topoArena = 10;
        int yRodape = tela.Altura - alturaRodape;
        int alturaArena = Math.Max(8, yRodape - topoArena);

        // 5) HUD com barras pulsantes.
        DesenharHudRgb(tela, contexto, 4, fundo, t);

        // 6) Arena (caixa + cenário + sprites + projétil).
        tela.CaixaSimples(1 + tremorX, topoArena + tremorY, tela.Largura - 2, alturaArena,
            corMapa, "CÍRCULO DE CONTENÇÃO", fundo);
        DesenharArenaRgb(tela, contexto, topoArena + tremorY, alturaArena, quadroAcao, ataqueDoMago, fundo, t);

        // 7) Dano flutuante.
        if (_danoFlutuante is { } dano)
        {
            DesenharDanoFlutuante(tela, dano, fundo);
        }

        // 8) Menu de combate.
        DesenharMenuCombateRgb(tela, yRodape + tremorY, acaoSelecionada, mensagem, fundo, t);

        _terminal.Apresentar(tela);
    }

    /// <summary>
    /// Desenha o número de dano flutuante subindo e desaparecendo. O número sobe 1
    /// caractere a cada ~150ms, e some após 600ms.
    /// </summary>
    private static void DesenharDanoFlutuante(TelaConsole tela, DanoFlutuante dano, CorRgb fundo)
    {
        int idade = Environment.TickCount - dano.InicioTick;
        if (idade > 600) return;
        int offset = idade / 150; // 0 a 4
        double alpha = 1 - (double)idade / 600;
        CorRgb cor = CorRgb.Mistura(fundo, dano.Cor, alpha);
        string texto = dano.Critico ? $"✹ {dano.Quantidade} ✹" : $"-{dano.Quantidade}";
        // Sombra: desenha o texto em preto deslocado por 1 para dar "peso" visual.
        int x = dano.X - texto.Length / 2;
        int y = dano.Y - offset;
        tela.Texto(x + 1, y, texto, fundo, fundo, texto.Length);
        tela.Texto(x, y, texto, cor, fundo, texto.Length);
    }

    private static void DesenharHudRgb(TelaConsole tela, ContextoTurno contexto, int y, CorRgb fundo, int t)
    {
        int metade = tela.Largura / 2;
        int largura = metade - 4;
        Mago mago = contexto.Mago;
        Inimigo inimigo = contexto.Inimigo;

        // Caixa do mago com cor elemental.
        IReadOnlyList<CorRgb> tonsMago = PaletaRetro.TonsDoElemento(mago.Elemento);
        CorRgb corMago = tonsMago[1];
        tela.CaixaSimples(1, y, largura + 2, 6, corMago,
            $"{PaletaArcana.SimboloElemento(mago.Elemento)} {mago.Nome.ToUpperInvariant()}  NV {mago.Nivel}", fundo);

        // Barra de vida pulsante se < 30%.
        bool vidaBaixa = mago.VidaMaxima > 0 && (double)mago.Vida / mago.VidaMaxima < 0.3;
        CorRgb corVidaMago = vidaBaixa && (t / 200) % 2 == 0
            ? PaletaRetro.FogoBrasa
            : PaletaRetro.Fogo;
        tela.Barra(3, y + 2, largura - 2, mago.Vida, mago.VidaMaxima,
            PaletaRetro.FogoEscuro, corVidaMago, "VIDA", fundo);
        tela.Barra(3, y + 3, largura - 2, mago.Mana, mago.ManaMaxima,
            PaletaRetro.GeloEscuro, PaletaRetro.GeloClaro, "MANA", fundo);
        // Atributos distribuídos proporcionalmente pela largura disponível — em
        // telas largas isso evita "tudo concentrado na esquerda, resto vazio".
        // Cada atributo ocupa 1/4 da largura: FOR, DEF, VEL, CRÍTICO + efeitos.
        int strideMago = Math.Max(12, (largura - 4) / 4);
        tela.Texto(3, y + 4, "⚔ ", tonsMago[3], fundo);
        tela.Texto(5, y + 4, $"FOR {mago.Forca}", PaletaRetro.Texto, fundo, strideMago - 2);
        tela.Texto(3 + strideMago, y + 4, "◆ ", tonsMago[3], fundo);
        tela.Texto(5 + strideMago, y + 4, $"DEF {mago.Defesa}", PaletaRetro.Texto, fundo, strideMago - 2);
        tela.Texto(3 + strideMago * 2, y + 4, "↯ ", tonsMago[3], fundo);
        tela.Texto(5 + strideMago * 2, y + 4, $"VEL {mago.Velocidade}", PaletaRetro.Texto, fundo, strideMago - 2);
        tela.Texto(3 + strideMago * 3, y + 4, "✦ ", tonsMago[3], fundo);
        tela.Texto(5 + strideMago * 3, y + 4, $"CRÍT {mago.ChanceCritica:P0}", PaletaRetro.Texto, fundo, strideMago - 2);
        string efeitosMago = PaletaArcana.DescreverEfeitos(mago);
        if (!string.IsNullOrEmpty(efeitosMago) && efeitosMago != "SEM EFEITOS")
        {
            // Efeitos numa linha separada abaixo (y+5) — era y+4 antes, sobrepunha.
            // Mas como a caixa só tem 6 linhas (y..y+5), usamos a última linha disponível.
            // Reservamos a y+5 se houver espaço — mas o HUD usa 6 linhas fixas, então
            // colocamos os efeitos na frente dos atributos com transparência visual
            // (cor arcano claro, mesclando com o fundo).
            // Em telas largas isso funciona bem; em telas pequenas pode truncar — daí
            // o Texto com larguraMaxima resolve.
            int xEfeitos = 3 + strideMago * 4;
            if (xEfeitos < 3 + largura - 2)
            {
                tela.Texto(xEfeitos, y + 4, "  " + efeitosMago, PaletaRetro.ArcanoClaro, fundo, 3 + largura - 2 - xEfeitos);
            }
        }

        // Caixa do inimigo.
        IReadOnlyList<CorRgb> tonsInimigo = PaletaRetro.TonsDoElemento(inimigo.Elemento);
        CorRgb corInimigo = tonsInimigo[1];
        int xInimigo = metade + 1;
        int larguraInimigo = tela.Largura - xInimigo - 1;
        tela.CaixaSimples(xInimigo, y, larguraInimigo, 6, corInimigo,
            "☠ " + inimigo.Nome.ToUpperInvariant(), fundo);
        // Barra de vida do inimigo: amarela (já estava no original) com pulsância
        // também quando < 30%.
        bool chefeBaixo = inimigo.VidaMaxima > 0 && (double)inimigo.Vida / inimigo.VidaMaxima < 0.3;
        CorRgb corVidaInimigo = chefeBaixo && (t / 200) % 2 == 0
            ? PaletaRetro.FogoBrasa
            : PaletaRetro.Ouro;
        tela.Barra(xInimigo + 2, y + 2, larguraInimigo - 5, inimigo.Vida, inimigo.VidaMaxima,
            PaletaRetro.FogoEscuro, corVidaInimigo, "VIDA", fundo);
        // Atributos do inimigo distribuídos proporcionalmente — mesmo padrão do mago.
        int strideInimigo = Math.Max(10, (larguraInimigo - 6) / 3);
        tela.Texto(xInimigo + 2, y + 3, "⚔ ", tonsInimigo[3], fundo);
        tela.Texto(xInimigo + 4, y + 3, $"FOR {inimigo.Forca}", PaletaRetro.Texto, fundo, strideInimigo - 2);
        tela.Texto(xInimigo + 2 + strideInimigo, y + 3, "◆ ", tonsInimigo[3], fundo);
        tela.Texto(xInimigo + 4 + strideInimigo, y + 3, $"DEF {inimigo.Defesa}", PaletaRetro.Texto, fundo, strideInimigo - 2);
        tela.Texto(xInimigo + 2 + strideInimigo * 2, y + 3, "↯ ", tonsInimigo[3], fundo);
        tela.Texto(xInimigo + 4 + strideInimigo * 2, y + 3, $"VEL {inimigo.Velocidade}", PaletaRetro.Texto, fundo, strideInimigo - 2);
        // Estados na última linha do HUD.
        tela.Texto(xInimigo + 2, y + 4, "ESTADOS: ", PaletaRetro.TextoEscuro, fundo);
        string efeitosInimigo = PaletaArcana.DescreverEfeitos(inimigo);
        tela.Texto(xInimigo + 11, y + 4, efeitosInimigo, efeitosInimigo == "SEM EFEITOS" ? PaletaRetro.TextoEscuro : PaletaRetro.ArcanoClaro, fundo, larguraInimigo - 13);
    }

    private void DesenharArenaRgb(TelaConsole tela, ContextoTurno contexto, int y, int altura, int quadroAcao, bool ataqueDoMago, CorRgb fundo, int t)
    {
        int interiorX = 2;
        int interiorLargura = tela.Largura - 4;
        Elemento elemMapa = _mapaAtual?.Afinidade ?? Elemento.Pestilencia;
        IReadOnlyList<CorRgb> tonsMapa = PaletaRetro.TonsDoElemento(elemMapa);
        CorRgb corMapa = tonsMapa[1];
        CorRgb corMapaBrilho = tonsMapa[3];

        // Céu da arena com estrelas em arcano escuro.
        DesenharCeuArenaRgb(tela, interiorX, y + 1, interiorLargura, altura - 2, corMapa, fundo);

        // Cenário de fundo em tons do elemento.
        IReadOnlyList<string> cenario = GaleriaSprites.ObterCenario(_mapaAtual);
        int cenarioY = y + 2;
        int cenarioX = interiorX + Math.Max(0, (interiorLargura - PaletaArcana.LarguraDaArte(cenario)) / 2);
        for (int i = 0; i < cenario.Count; i++)
        {
            string linha = cenario[i];
            double g = cenario.Count <= 1 ? 0 : (double)i / (cenario.Count - 1);
            CorRgb corLinha = CorRgb.Mistura(tonsMapa[0].Escurecer(0.5), tonsMapa[2].Escurecer(0.5), g);
            tela.Texto(cenarioX, cenarioY + i, linha, corLinha, fundo, linha.Length);
        }

        // Arquitetura (pilares) com cor elemental.
        DesenharArquiteturaArenaRgb(tela, interiorX, y + 1, interiorLargura, altura - 4, corMapa, fundo);

        // Runas atmosféricas no topo da arena — preenchem o espaço vazio entre o
        // "VS" e os sprites em telas grandes. Pulsam devagar pra dar vida sem distrair.
        int runesY = y + 4;
        if (altura > 18)
        {
            double pulsoRuna = 0.4 + 0.4 * Math.Sin(t / 700.0);
            CorRgb corRuna = CorRgb.Mistura(PaletaRetro.Arcano.Escurecer(0.5), corMapa, pulsoRuna);
            // Desenha uma sequência de ✦ espaçados por toda a largura interior.
            int espacamento = Math.Max(8, interiorLargura / 10);
            for (int rx = interiorX + 4; rx < interiorX + interiorLargura - 4; rx += espacamento)
            {
                char runa = ((rx + (t / 200)) % 7) switch
                {
                    0 => '✦',
                    1 => '·',
                    2 => '◇',
                    3 => '✧',
                    4 => '·',
                    5 => '✦',
                    _ => '◦',
                };
                tela.Caractere(rx, runesY, runa, corRuna, fundo);
            }
        }

        // Chão.
        int chao = y + altura - 3;
        tela.LinhaHorizontal(interiorX, chao, interiorLargura, '═', PaletaRetro.TextoEscuro);
        tela.LinhaHorizontal(interiorX, chao + 1, interiorLargura, '▒', corMapa);

        // Sprites do mago e do inimigo com gradiente vertical.
        IReadOnlyList<string> arteMago = GaleriaSprites.ObterMago(contexto.Mago);
        IReadOnlyList<string> arteInimigo = GaleriaSprites.ObterInimigo(contexto.Inimigo);
        IReadOnlyList<CorRgb> tonsMago = PaletaRetro.TonsDoElemento(contexto.Mago.Elemento);
        IReadOnlyList<CorRgb> tonsInimigo = PaletaRetro.TonsDoElemento(contexto.Inimigo.Elemento);
        int larguraMago = PaletaArcana.LarguraDaArte(arteMago);
        int larguraInimigo = PaletaArcana.LarguraDaArte(arteInimigo);
        // Posicionamento dos sprites: em telas largas, os anchors 20%/70% deixam
        // um gap enorme no meio. Limitamos a anchor a 35 cols da borda pra sprites
        // ficarem visualmente "próximos" mesmo em 1080p fullscreen.
        int anchorMago = Math.Min(tela.Largura * 2 / 10, 35);
        int anchorInimigo = Math.Max(tela.Largura - 35, tela.Largura * 8 / 10);
        int xMago = Math.Max(4, anchorMago - larguraMago / 2);
        int xInimigo = Math.Min(tela.Largura - larguraInimigo - 4, anchorInimigo - larguraInimigo / 2);
        // Altura máxima disponível para o sprite: do topo da arena (y+2) até uma
        // linha acima do chão (chao-1). Antes, sprites de 15 linhas em arenas de 14
        // linhas de altura transbordavam para o menu. Agora o sprite é "ancorado" no
        // chão e seu topo é recortado se não couber.
        int alturaDisponivel = Math.Max(2, chao - 1 - (y + 2));
        int yMago = chao - Math.Min(arteMago.Count, alturaDisponivel);
        int yInimigo = chao - Math.Min(arteInimigo.Count, alturaDisponivel);
        // Quantas linhas pular do topo do sprite se ele for maior que o espaço.
        int pularMago = Math.Max(0, arteMago.Count - alturaDisponivel);
        int pularInimigo = Math.Max(0, arteInimigo.Count - alturaDisponivel);
        // Sprite do mago com gradiente vertical (pula linhas extras do topo).
        for (int i = pularMago; i < arteMago.Count; i++)
        {
            int linha = i - pularMago;
            double g = arteMago.Count <= 1 ? 0 : (double)i / (arteMago.Count - 1);
            CorRgb corLinha = CorRgb.Mistura(tonsMago[0], tonsMago[3], g);
            tela.Texto(xMago, yMago + linha, arteMago[i], corLinha, fundo, larguraMago);
        }
        // Sprite do inimigo com gradiente vertical (pula linhas extras do topo).
        for (int i = pularInimigo; i < arteInimigo.Count; i++)
        {
            int linha = i - pularInimigo;
            double g = arteInimigo.Count <= 1 ? 0 : (double)i / (arteInimigo.Count - 1);
            CorRgb corLinha = CorRgb.Mistura(tonsInimigo[0], tonsInimigo[3], g);
            tela.Texto(xInimigo, yInimigo + linha, arteInimigo[i], corLinha, fundo, larguraInimigo);
        }

        // Etiquetas abaixo dos sprites (no chão).
        tela.TextoCentralizadoEm(xMago - 2, chao - 1, larguraMago + 4,
            $"{PaletaArcana.SimboloElemento(contexto.Mago.Elemento)} {contexto.Mago.Nome.ToUpperInvariant()}",
            PaletaRetro.Texto, fundo);
        tela.TextoCentralizadoEm(xInimigo - 2, chao - 1, larguraInimigo + 4,
            $"☠ {contexto.Inimigo.Nome.ToUpperInvariant()}", PaletaRetro.Texto, fundo);

        // "VS" central.
        string confronto = $"{PaletaArcana.NomeElemento(contexto.Mago.Elemento)}  ×  {PaletaArcana.NomeElemento(contexto.Inimigo.Elemento)}";
        tela.TextoCentralizadoEm(interiorX, y + 2, interiorLargura, confronto.ToUpperInvariant(),
            PaletaRetro.Ouro, fundo);

        // Projétil animado se houver.
        if (quadroAcao >= 0)
        {
            CorRgb corProj = ataqueDoMago ? tonsMago[2] : tonsInimigo[2];
            DesenharProjetilRgb(tela,
                ataqueDoMago ? (xMago + larguraMago + 1) : (xInimigo - 1),
                ataqueDoMago ? (xInimigo - 2) : (xMago + larguraMago + 1),
                y + Math.Max(3, altura / 2), quadroAcao, ataqueDoMago, corProj, fundo);
        }
    }

    private static void DesenharArquiteturaArenaRgb(TelaConsole tela, int x, int y, int largura, int altura, CorRgb cor, CorRgb fundo)
    {
        if (altura >= 12)
        {
            int pilarEsquerdo = x + Math.Max(4, largura / 12);
            int pilarDireito = x + largura - Math.Max(5, largura / 12);
            int baseDosPilares = y + altura - 4;

            for (int linha = 3; linha < altura - 4; linha++)
            {
                tela.Caractere(pilarEsquerdo, y + linha, '│', PaletaRetro.TextoEscuro, fundo);
                tela.Caractere(pilarDireito, y + linha, '│', PaletaRetro.TextoEscuro, fundo);
            }

            tela.Texto(pilarEsquerdo - 2, y + 2, "┌─┐", cor, fundo);
            tela.Texto(pilarDireito - 2, y + 2, "┌─┐", cor, fundo);
            tela.Texto(pilarEsquerdo - 2, baseDosPilares, "└─┘", cor, fundo);
            tela.Texto(pilarDireito - 2, baseDosPilares, "└─┘", cor, fundo);
        }
    }

    private static void DesenharCeuArenaRgb(TelaConsole tela, int x, int y, int largura, int altura, CorRgb cor, CorRgb fundo)
    {
        for (int linha = 1; linha < altura - 2; linha += 3)
        {
            for (int coluna = linha * 7 % 13; coluna < largura; coluna += 17)
            {
                tela.Caractere(x + coluna, y + linha,
                    ((linha + coluna) % 2 == 0) ? '·' : '✦',
                    PaletaRetro.TextoEscuro, fundo);
            }
        }
        int horizonte = y + Math.Max(4, altura / 3);
        tela.LinhaHorizontal(x + Math.Max(1, largura / 8), horizonte, largura - Math.Max(2, largura / 4), '·', PaletaRetro.TextoEscuro);
    }

    private static void DesenharProjetilRgb(TelaConsole tela, int origem, int destino, int y, int quadro, bool esquerdaParaDireita, CorRgb cor, CorRgb fundo)
    {
        double fracao = Math.Clamp((double)quadro / 5.0, 0.0, 1.0);
        int x = origem + (int)Math.Round((double)(destino - origem) * fracao);
        char simbolo = quadro >= 5 ? '✹' : (quadro % 2 == 0 ? '◆' : '✦');
        int direcao = esquerdaParaDireita ? 1 : -1;
        CorRgb corP = quadro >= 5 ? PaletaRetro.Texto : cor;
        tela.Caractere(x, y, simbolo, corP, fundo);
        tela.Caractere(x - direcao, y, '═', cor, fundo);
        tela.Caractere(x - direcao * 2, y, '─', cor, fundo);
        tela.Caractere(x - direcao * 3, y, '·', PaletaRetro.TextoEscuro, fundo);
        tela.Caractere(x, y - 1, quadro % 2 == 0 ? '·' : '✦', cor, fundo);
        if (quadro >= 5)
        {
            tela.Caractere(x - 1, y - 1, '╲', cor, fundo);
            tela.Caractere(x + 1, y - 1, '╱', cor, fundo);
            tela.Caractere(x - 1, y + 1, '╱', cor, fundo);
            tela.Caractere(x + 1, y + 1, '╲', cor, fundo);
            tela.Caractere(x - 2, y, '✦', cor, fundo);
            tela.Caractere(x + 2, y, '✦', cor, fundo);
        }
    }

    private static void DesenharMenuCombateRgb(TelaConsole tela, int y, int selecionado, string mensagem, CorRgb fundo, int t)
    {
        tela.CaixaSimples(0, y, tela.Largura, tela.Altura - y, PaletaRetro.Arcano, "COMANDOS DA ARENA", fundo);
        int larguraOpcao = Math.Max(12, (tela.Largura - 4) / Acoes.Length);
        bool cursorVisivel = (t / 350) % 2 == 0;
        for (int indice = 0; indice < Acoes.Length; indice++)
        {
            int x = 2 + indice * larguraOpcao;
            bool ativo = indice == selecionado;
            // Cores das ações: cada uma com sua tonalidade.
            CorRgb corAcao = indice switch
            {
                0 => PaletaRetro.FogoClaro,    // ATAQUE
                1 => PaletaRetro.ArcanoClaro,   // MAGIA
                2 => PaletaRetro.GeloClaro,     // DEFESA
                3 => PaletaRetro.Ouro,          // ITEM
                _ => PaletaRetro.TextoEscuro,   // FUGIR
            };
            // Cursor piscante na ação selecionada.
            if (ativo)
            {
                CorRgb fundoAtivo = corAcao.Escurecer(0.55);
                tela.Preencher(x, y + 2, larguraOpcao, 1, ' ', PaletaRetro.Texto, fundoAtivo);
                string marcador = cursorVisivel ? "► " : "  ";
                // Tenta separar ícone do texto.
                string acao = Acoes[indice];
                if (acao.Length >= 2 && acao[1] == ' ')
                {
                    string icone = acao[..1];
                    string resto = acao[1..];
                    tela.Texto(x, y + 2, marcador, PaletaRetro.Ouro, fundoAtivo, 2);
                    tela.Texto(x + 2, y + 2, icone, corAcao.Clarear(0.2), fundoAtivo, 1);
                    tela.TextoCentralizadoEm(x + 2, y + 2, larguraOpcao - 2, resto, PaletaRetro.Texto, fundoAtivo);
                }
                else
                {
                    tela.TextoCentralizadoEm(x, y + 2, larguraOpcao, marcador + acao, PaletaRetro.Texto, fundoAtivo);
                }
            }
            else
            {
                string acao = Acoes[indice];
                if (acao.Length >= 2 && acao[1] == ' ')
                {
                    string icone = acao[..1];
                    string resto = acao[1..];
                    tela.TextoCentralizadoEm(x, y + 2, larguraOpcao, icone + resto,
                        PaletaRetro.TextoEscuro, fundo);
                }
                else
                {
                    tela.TextoCentralizadoEm(x, y + 2, larguraOpcao, acao, PaletaRetro.TextoEscuro, fundo);
                }
            }
        }
        // Mensagem: amarela se contém "CRÍTICO", arcano claro caso contrário.
        bool crit = mensagem.Contains("CRÍTICO", StringComparison.OrdinalIgnoreCase);
        CorRgb corMensagem = crit
            ? ((t / 200) % 2 == 0 ? PaletaRetro.Ouro : PaletaRetro.FogoBrasa)
            : PaletaRetro.ArcanoClaro;
        tela.TextoCentralizadoEm(2, y + 4, tela.Largura - 4, mensagem, corMensagem, fundo);
    }

    private void RenderizarSobreposicaoHabilidades(IReadOnlyList<Habilidade> habilidades, int selecionado)
    {
        RenderizarSobreposicaoRgb("GRIMÓRIO",
            habilidades.Select((Habilidade habilidade) => $"✦ {habilidade.Nome} • {habilidade.CustoMana} mana • " + (habilidade.EstaDisponivel ? "PRONTA" : $"RECARGA {habilidade.RecargaAtual}")).ToArray(),
            habilidades.Select((Habilidade habilidade) => habilidade.Descricao).ToArray(),
            selecionado, PaletaRetro.ArcanoClaro);
    }

    private void RenderizarSobreposicaoItens(IReadOnlyList<Item> itens, int selecionado)
    {
        RenderizarSobreposicaoRgb("INVENTÁRIO",
            itens.Select((Item item) => "▣ " + item.Nome).ToArray(),
            itens.Select((Item item) => item.Descricao).ToArray(),
            selecionado, PaletaRetro.Ouro);
    }

    private void RenderizarSobreposicaoRgb(string titulo, IReadOnlyList<string> opcoes, IReadOnlyList<string> descricoes, int selecionado, CorRgb cor)
    {
        if (_contextoAtual is ContextoTurno contexto)
        {
            // Renderiza combate + sobreposição no MESMO buffer e apresenta uma única
            // vez — evita flicker e custa menos que duas passagens separadas.
            TelaConsole tela = _terminal.CriarTela();
            CorRgb fundo = PaletaRetro.FundoEscuro;
            int t = TempoTelaMs;
            RenderizarCombateComSobreposicao(tela, contexto, titulo, opcoes, descricoes, selecionado, cor, fundo, t);
            _terminal.Apresentar(tela);
        }
    }

    /// <summary>
    /// Renderiza o combate e a sobreposição (habilidades ou itens) no mesmo buffer.
    /// Usado para evitar flicker: renderiza o combate normal e desenha o overlay por cima.
    /// </summary>
    private void RenderizarCombateComSobreposicao(TelaConsole tela, ContextoTurno contexto,
        string titulo, IReadOnlyList<string> opcoes, IReadOnlyList<string> descricoes,
        int selecionado, CorRgb cor, CorRgb fundo, int t)
    {
        // Reimplementa o RenderizarCombate mas SEM chamar _terminal.Apresentar — só
        // desenha no buffer passado. Como isso é uma duplicação, preferimos manter a
        // simplicidade em vez de fatorar mais.
        Elemento elemMapa = _mapaAtual?.Afinidade ?? Elemento.Pestilencia;
        IReadOnlyList<CorRgb> tonsMapa = PaletaRetro.TonsDoElemento(elemMapa);
        CorRgb corMapa = tonsMapa[1];
        DesenharGradienteVertical(tela, fundo, corMapa.Escurecer(0.85));
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo, "✦  ARENA  •  " + (_mapaAtual?.Nome ?? "FENDA ARCANA"),
            $"RODADA {contexto.Rodada:00}", corMapa, tonsMapa[2], t);
        int alturaRodape = 6;
        int topoArena = 10;
        int yRodape = tela.Altura - alturaRodape;
        int alturaArena = Math.Max(8, yRodape - topoArena);
        DesenharHudRgb(tela, contexto, 4, fundo, t);
        tela.CaixaSimples(1, topoArena, tela.Largura - 2, alturaArena, corMapa, "CÍRCULO DE CONTENÇÃO", fundo);
        DesenharArenaRgb(tela, contexto, topoArena, alturaArena, -1, true, fundo, t);
        DesenharMenuCombateRgb(tela, yRodape, -1, _mensagemAtual, fundo, t);

        // Agora desenha a sobreposição por cima.
        // Largura escalável — em telas largas permite descrições mais longas.
        int largura = Math.Clamp(tela.Largura - 10, 60, 120);
        int altura = Math.Min(8 + opcoes.Count * 3, tela.Altura - 10);
        int x = (tela.Largura - largura) / 2;
        int y = (tela.Altura - altura) / 2;
        // Fundo escuro semi-transparente visual: preenche com fundo escuro.
        CorRgb fundoSobreposicao = PaletaRetro.Fundo.Escurecer(0.4);
        tela.Preencher(x + 1, y + 1, largura - 2, altura - 2, ' ', PaletaRetro.Texto, fundoSobreposicao);
        // Caixa com aura pulsante.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 350.0);
        CorRgb corCaixa = CorRgb.Mistura(cor, cor.Clarear(0.3), pulso);
        tela.CaixaSimples(x, y, largura, altura, corCaixa, titulo, fundoSobreposicao);
        // Opções.
        bool cursorVisivel = (t / 350) % 2 == 0;
        for (int indice = 0; indice < opcoes.Count; indice++)
        {
            int opcaoY = y + 3 + indice * 3;
            bool ativo = indice == selecionado;
            if (ativo)
            {
                CorRgb fundoAtivo = cor.Escurecer(0.55);
                tela.Preencher(x + 3, opcaoY, largura - 6, 1, ' ', PaletaRetro.Texto, fundoAtivo);
                string marcador = cursorVisivel ? "► " : "  ";
                tela.Texto(x + 3, opcaoY, marcador + opcoes[indice], PaletaRetro.Texto, fundoAtivo, largura - 6);
            }
            else
            {
                tela.Preencher(x + 3, opcaoY, largura - 6, 1, ' ', PaletaRetro.TextoEscuro, fundoSobreposicao);
                tela.Texto(x + 3, opcaoY, "  " + opcoes[indice], PaletaRetro.TextoEscuro, fundoSobreposicao, largura - 6);
            }
            tela.Texto(x + 5, opcaoY + 1, descricoes[indice], PaletaRetro.TextoEscuro, fundoSobreposicao, largura - 10);
        }
        tela.TextoCentralizadoEm(x, y + altura - 2, largura, "ESC VOLTAR  •  ENTER CONFIRMAR", PaletaRetro.TextoEscuro, fundoSobreposicao);
    }

    private void RenderizarResultado(ResultadoPartida? resultado, string titulo)
    {
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo, "✦  " + titulo, "REGISTRO DO CÓDICE", PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, t);
        DesenharFundoRunicoRgb(tela, fundo);

        int largura = Math.Min(88, tela.Largura - 8);
        int altura = Math.Min(23, tela.Altura - 10);
        int x = (tela.Largura - largura) / 2;
        int y = Math.Max(6, (tela.Altura - altura) / 2);
        tela.CaixaSimples(x, y, largura, altura, PaletaRetro.Ouro, "RELATÓRIO DA EXPEDIÇÃO", fundo);
        if (resultado is null)
        {
            tela.TextoCentralizadoEm(x, y + altura / 2, largura, "Nenhuma jornada foi registrada.", PaletaRetro.TextoEscuro, fundo);
        }
        else
        {
            DesenharResumoResultadoRgb(tela, x + 4, y + 3, largura - 8, resultado, fundo);
        }
        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  RETORNAR AO LOBBY", fundo);
        _terminal.Apresentar(tela);
    }

    private void RenderizarConclusao(ResultadoPartida resultado, IReadOnlyList<string> opcoes, int selecionado)
    {
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;
        CorRgb cor = resultado.Vitoria ? PaletaRetro.Ouro : PaletaRetro.Fogo;

        DesenharGradienteVertical(tela, fundo, cor.Escurecer(0.85));
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, cor, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo,
            "✦  " + (resultado.Vitoria ? "JORNADA CONCLUÍDA" : "A JORNADA TERMINOU"),
            resultado.Vitoria ? "A FENDA FOI SELADA" : "OS MORTOS AINDA MARCHAM",
            cor, cor.Clarear(0.3), t);
        DesenharFundoRunicoRgb(tela, fundo);

        // Caixa maior — dá espaço pro resumo + lema + opções sem sobreposição.
        int largura = Math.Min(94, tela.Largura - 8);
        int altura = Math.Min(28, tela.Altura - 8);
        int x = (tela.Largura - largura) / 2;
        int y = Math.Max(4, (tela.Altura - altura) / 2);
        // Caixa com aura pulsante.
        double pulso = 0.5 + 0.5 * Math.Sin(t / 400.0);
        CorRgb corCaixa = CorRgb.Mistura(cor, cor.Clarear(0.4), pulso);
        tela.CaixaSimples(x, y, largura, altura, corCaixa, resultado.Vitoria ? "VITÓRIA" : "DERROTA", fundo);

        // Título grande pulsante.
        CorRgb corTitulo = CorRgb.Mistura(cor, cor.Clarear(0.5), 0.5 + 0.5 * Math.Sin(t / 250.0));
        tela.TextoCentralizadoEm(x, y + 2, largura,
            resultado.Vitoria ? "✦  JORNADA CONCLUÍDA  ✦" : "☠  O RITUAL FALHOU  ☠",
            corTitulo, fundo);
        // Resumo começa em y+4 (logo após o título) e ocupa ~16 linhas — até y+19.
        // As opções ficam em y + altura - 3 (uma linha interna antes do fim do painel).
        // Se altura >= 22: y+19 (fim do resumo) não sobrepor y+altura-3 (y+19 com altura=22).
        // Se altura >= 23: tudo cabe com 1 linha de respiro.
        int yResumo = y + 4;
        DesenharResumoResultadoRgb(tela, x + 4, yResumo, largura - 8, resultado, fundo);
        // Botões de opção — na penúltima linha do painel.
        int yOpcoes = y + altura - 3;
        int larguraOpcao = (largura - 10) / 2;
        bool cursorVisivel = (t / 350) % 2 == 0;
        for (int indice = 0; indice < opcoes.Count; indice++)
        {
            int xOp = x + 4 + indice * (larguraOpcao + 2);
            bool ativo = indice == selecionado;
            if (ativo)
            {
                CorRgb fundoAtivo = cor.Escurecer(0.55);
                tela.Preencher(xOp, yOpcoes, larguraOpcao, 1, ' ', PaletaRetro.Texto, fundoAtivo);
                string marcador = cursorVisivel ? "► " : "  ";
                tela.Texto(xOp, yOpcoes, marcador + opcoes[indice], PaletaRetro.Texto, fundoAtivo, larguraOpcao);
            }
            else
            {
                tela.Preencher(xOp, yOpcoes, larguraOpcao, 1, ' ', PaletaRetro.TextoEscuro, fundo);
                tela.Texto(xOp, yOpcoes, "  " + opcoes[indice], PaletaRetro.TextoEscuro, fundo, larguraOpcao);
            }
        }
        DesenharRodapeRgb(tela, "← → / A D  NAVEGAR   •   ENTER  CONFIRMAR", fundo);
        _terminal.Apresentar(tela);
    }

    private void ExibirHistorico(IReadOnlyList<string> eventos)
    {
        PrepararNovaTela("Historico");
        IniciarTickTela();
        TelaConsole tela = _terminal.CriarTela();
        CorRgb fundo = PaletaRetro.FundoEscuro;
        int t = TempoTelaMs;

        DesenharGradienteVertical(tela, fundo, PaletaRetro.Fundo);
        tela.CaixaSimples(0, 0, tela.Largura, tela.Altura, PaletaRetro.Arcano, fundo: fundo);
        DesenharCabecalhoTela(tela, fundo, "✦  CÓDICE COMPLETO", "REGISTRO DA ÚLTIMA EXPEDIÇÃO", PaletaRetro.Arcano, PaletaRetro.ArcanoClaro, t);

        int largura = tela.Largura - 6;
        int altura = tela.Altura - 9;
        tela.CaixaSimples(3, 5, largura, altura, PaletaRetro.Arcano, "EVENTOS", fundo);
        int maximo = Math.Min(eventos.Count, altura - 4);
        IEnumerable<string> recentes = eventos.TakeLast(maximo);
        int linha = 0;
        foreach (string evento in recentes)
        {
            CorRgb cor = linha % 2 == 0 ? PaletaRetro.Texto : PaletaRetro.TextoEscuro;
            // Numeração em ouro.
            tela.Texto(6, 8 + linha, $"{linha + 1,2}.", PaletaRetro.Ouro, fundo, 4);
            tela.Texto(11, 8 + linha, evento, cor, fundo, largura - 8);
            linha++;
        }
        DesenharRodapeRgb(tela, "QUALQUER TECLA  •  RETORNAR AO LOBBY", fundo);
        _terminal.Apresentar(tela);
        _leitor.Aguardar();
    }

    /// <summary>Versão RGB do DesenharResumoResultado.</summary>
    private static void DesenharResumoResultadoRgb(TelaConsole tela, int x, int y, int largura, ResultadoPartida resultado, CorRgb fundo)
    {
        int colunaDireita = x + largura / 2;
        // Linhas em pares: rótulo em cinza escuro, valor em branco/cores temáticas.
        tela.Texto(x, y, "◆ ", PaletaRetro.ArcanoClaro, fundo);
        tela.Texto(x + 2, y, "JOGADOR       ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 16, y, resultado.NomeJogador, PaletaRetro.Texto, fundo, largura / 2 - 16);
        tela.Texto(colunaDireita, y, "✦ ", resultado.Vitoria ? PaletaRetro.GeloClaro : PaletaRetro.Fogo, fundo);
        tela.Texto(colunaDireita + 2, y, "RESULTADO     ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(colunaDireita + 16, y, resultado.Resultado.ToString().ToUpperInvariant(),
            resultado.Vitoria ? PaletaRetro.GeloClaro : PaletaRetro.Fogo, fundo, largura / 2);

        tela.Texto(x, y + 2, "◇ ", PaletaRetro.ArcanoClaro, fundo);
        tela.Texto(x + 2, y + 2, "MAGO          ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 16, y + 2, resultado.NomeMago, PaletaRetro.GeloClaro, fundo, largura / 2 - 16);
        tela.Texto(colunaDireita, y + 2, "▣ ", PaletaRetro.ArcanoClaro, fundo);
        tela.Texto(colunaDireita + 2, y + 2, "MAPA          ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(colunaDireita + 16, y + 2, resultado.NomeMapa, PaletaRetro.ArcanoClaro, fundo, largura / 2);

        tela.Texto(x, y + 4, "☠ ", PaletaRetro.FogoClaro, fundo);
        tela.Texto(x + 2, y + 4, "DERROTADOS    ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 16, y + 4, resultado.InimigosDerrotados.ToString(), PaletaRetro.Ouro, fundo, largura / 2 - 16);
        tela.Texto(colunaDireita, y + 4, "⚔ ", PaletaRetro.FogoClaro, fundo);
        tela.Texto(colunaDireita + 2, y + 4, "DANO CAUSADO  ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(colunaDireita + 16, y + 4, resultado.DanoTotalCausado.ToString(), PaletaRetro.Ouro, fundo, largura / 2);

        tela.Texto(x, y + 6, "◆ ", PaletaRetro.FogoClaro, fundo);
        tela.Texto(x + 2, y + 6, "DANO RECEBIDO ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 16, y + 6, resultado.DanoTotalRecebido.ToString(), PaletaRetro.Fogo, fundo, largura / 2 - 16);
        tela.Texto(colunaDireita, y + 6, "✹ ", PaletaRetro.ArcanoClaro, fundo);
        tela.Texto(colunaDireita + 2, y + 6, "MAIOR GOLPE   ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(colunaDireita + 16, y + 6, resultado.MaiorGolpe.ToString(), PaletaRetro.Texto, fundo, largura / 2);

        tela.Texto(x, y + 8, "↯ ", PaletaRetro.ArcanoClaro, fundo);
        tela.Texto(x + 2, y + 8, "RODADAS       ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(x + 16, y + 8, resultado.Rodadas.ToString(), PaletaRetro.Texto, fundo, largura / 2 - 16);
        tela.Texto(colunaDireita, y + 8, "◷ ", PaletaRetro.GeloClaro, fundo);
        tela.Texto(colunaDireita + 2, y + 8, "TEMPO         ", PaletaRetro.TextoEscuro, fundo);
        tela.Texto(colunaDireita + 16, y + 8, resultado.TempoTotal.ToString(@"mm\:ss"), PaletaRetro.GeloClaro, fundo, largura / 2);

        tela.LinhaHorizontal(x, y + 10, largura, '─', PaletaRetro.Arcano);
        // Pontuação em destaque, pulsante visual pela cor fixa.
        tela.TextoCentralizadoEm(x, y + 12, largura, "PONTUAÇÃO CONQUISTADA", PaletaRetro.TextoEscuro, fundo);
        tela.TextoCentralizadoEm(x, y + 13, largura, $"◆  {resultado.Pontuacao}  ◆", PaletaRetro.Ouro, fundo);
        // A linha de dificuldade só é desenhada se houver espaço (chamador pode
        // controlar isso passando um y mais alto para a próxima linha). Aqui mantemos
        // por compatibilidade com chamadores antigos.
        tela.TextoCentralizadoEm(x, y + 15, largura, $"DIFICULDADE  •  {resultado.Dificuldade}", PaletaRetro.TextoEscuro, fundo);
    }

    private void PrepararNovaTela(string identificadorTela)
    {
        if (_telaAtiva == identificadorTela)
        {
            return;
        }

        _telaAtiva = identificadorTela;
        _terminal.ReiniciarQuadro();

        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }
    }

    private static void AoEncerrarProcesso(object? remetente, EventArgs argumentos)
    {
        if (!Console.IsOutputRedirected)
        {
            Console.Write("\u001b[0m\u001b[?25h\u001b[?1049l");
        }
    }
}
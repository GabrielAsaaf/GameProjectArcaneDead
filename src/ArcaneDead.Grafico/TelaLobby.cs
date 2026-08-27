using ArcaneDead.Entidades;
using ArcaneDead.Magos;
using ArcaneDead.Mapas;

namespace ArcaneDead.Grafico;

/// <summary>
/// Tela de seleção do protótipo Windows Forms; mantém mago e mapa escolhidos na
/// sessão visual antes de abrir a arena.
/// </summary>
internal sealed class TelaLobby : TelaBase
{
    private readonly SessaoVisual _sessao;
    private readonly IReadOnlyList<Mago> _magos = CatalogoMagos.CriarTodos();
    private readonly IReadOnlyList<MapaJogo> _mapas = CatalogoMapas.Todos;
    private readonly Dictionary<Mago, CartaoMago> _cartoesMagos = [];
    private readonly Dictionary<MapaJogo, CartaoMapa> _cartoesMapas = [];
    private readonly FichaMago _fichaMago = new() { Dock = DockStyle.Fill };
    private readonly Label _detalhesMapa = TemaArcano.TextoLabel(string.Empty, 10.5f);
    private readonly Label _resultado = TemaArcano.TextoLabel(string.Empty, 9.5f);
    private readonly Label _status = TemaArcano.TextoLabel(string.Empty, 10f, ContentAlignment.MiddleCenter);

    public TelaLobby(SessaoVisual sessao, CatalogoImagens imagens) : base(imagens)
    {
        _sessao = sessao;
        _sessao.MagoSelecionado ??= _magos[0];
        _sessao.MapaSelecionado ??= _mapas[0];

        Text = "Arcane Dead — Lobby dos Condenados";
        ConstruirInterface();
        SelecionarMago(_sessao.MagoSelecionado);
        SelecionarMapa(_sessao.MapaSelecionado);
    }

    private void ConstruirInterface()
    {
        TableLayoutPanel raiz = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(22),
            ColumnCount = 1,
            RowCount = 3
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

        raiz.Controls.Add(CriarCabecalho(), 0, 0);
        raiz.Controls.Add(CriarAreaCentral(), 0, 1);
        raiz.Controls.Add(CriarRodape(), 0, 2);
        Controls.Add(raiz);
    }

    private Control CriarCabecalho()
    {
        PainelVidro painel = new(232) { Dock = DockStyle.Fill, Margin = new Padding(7), Padding = new Padding(12) };
        TableLayoutPanel grade = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));

        Label jogador = TemaArcano.TextoLabel($"◈ SOBREVIVENTE\n{_sessao.NomeJogador}", 10.5f);
        jogador.ForeColor = TemaArcano.Ciano;
        Label titulo = TemaArcano.Titulo("ARCANE DEAD", 27f);
        Label dica = TemaArcano.TextoLabel("F11  TELA CHEIA\nESC  SAIR DA ARENA", 9.5f, ContentAlignment.MiddleRight);
        dica.ForeColor = TemaArcano.TextoSecundario;
        grade.Controls.Add(jogador, 0, 0);
        grade.Controls.Add(titulo, 1, 0);
        grade.Controls.Add(dica, 2, 0);
        painel.Controls.Add(grade);
        return painel;
    }

    private Control CriarAreaCentral()
    {
        TableLayoutPanel grade = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 3,
            RowCount = 1
        };
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
        grade.Controls.Add(CriarPainelMagos(), 0, 0);
        grade.Controls.Add(CriarPainelMapas(), 1, 0);
        grade.Controls.Add(CriarPainelCodice(), 2, 0);
        return grade;
    }

    private Control CriarPainelMagos()
    {
        PainelVidro painel = new(232) { Dock = DockStyle.Fill };
        TableLayoutPanel grade = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        grade.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 22));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 22));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 22));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        Label titulo = TemaArcano.Titulo("ESCOLHA SEU MAGO", 14.5f);
        titulo.ForeColor = TemaArcano.Ouro;
        grade.Controls.Add(titulo, 0, 0);

        for (int indice = 0; indice < _magos.Count; indice++)
        {
            Mago mago = _magos[indice];
            CartaoMago cartao = new(mago, Imagens.ObterRetrato(mago))
            {
                Dock = DockStyle.Fill
            };
            cartao.Click += (_, _) => SelecionarMago(mago);
            _cartoesMagos[mago] = cartao;
            grade.Controls.Add(cartao, 0, indice + 1);
        }

        grade.Controls.Add(_fichaMago, 0, 4);
        painel.Controls.Add(grade);
        return painel;
    }

    private Control CriarPainelMapas()
    {
        PainelVidro painel = new(218) { Dock = DockStyle.Fill };
        TableLayoutPanel grade = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        grade.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));
        Label titulo = TemaArcano.Titulo("SELEÇÃO DE MAPA", 14.5f);
        titulo.ForeColor = TemaArcano.Ouro;
        grade.Controls.Add(titulo, 0, 0);

        for (int indice = 0; indice < _mapas.Count; indice++)
        {
            MapaJogo mapa = _mapas[indice];
            CartaoMapa cartao = new()
            {
                Dock = DockStyle.Fill,
                Imagem = Imagens.ObterMapa(mapa),
                Titulo = $"{indice + 1}. {mapa.Nome.ToUpperInvariant()}",
                Subtitulo = $"Afinidade: {mapa.Afinidade}  •  Perigo: {mapa.MultiplicadorPerigo:0.00}x"
            };
            cartao.Click += (_, _) => SelecionarMapa(mapa);
            _cartoesMapas[mapa] = cartao;
            grade.Controls.Add(cartao, 0, indice + 1);
        }

        painel.Controls.Add(grade);
        return painel;
    }

    private Control CriarPainelCodice()
    {
        PainelVidro painel = new(232) { Dock = DockStyle.Fill };
        TableLayoutPanel grade = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
        grade.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        grade.RowStyles.Add(new RowStyle(SizeType.Absolute, 2));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
        grade.RowStyles.Add(new RowStyle(SizeType.Absolute, 2));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 33));

        Label titulo = TemaArcano.Titulo("CÓDICE DA EXPEDIÇÃO", 14.5f);
        titulo.ForeColor = TemaArcano.Ouro;
        grade.Controls.Add(titulo, 0, 0);
        grade.Controls.Add(_detalhesMapa, 0, 1);
        grade.Controls.Add(CriarDivisor(), 0, 2);
        grade.Controls.Add(CriarAjuda(), 0, 3);
        grade.Controls.Add(CriarDivisor(), 0, 4);
        _resultado.ForeColor = TemaArcano.TextoSecundario;
        grade.Controls.Add(_resultado, 0, 5);
        painel.Controls.Add(grade);
        return painel;
    }

    private static Control CriarDivisor()
    {
        return new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(150, TemaArcano.Roxo), Margin = new Padding(0) };
    }

    private static Control CriarAjuda()
    {
        Label ajuda = TemaArcano.TextoLabel(
            "CONTROLES DA ARENA\n\nWASD / SETAS  •  mover o mago\nESPAÇO  •  lançar magia\nF11  •  alternar tela cheia\nESC  •  retornar ao lobby",
            10f);
        ajuda.ForeColor = TemaArcano.Ciano;
        ajuda.Padding = new Padding(8);
        return ajuda;
    }

    private Control CriarRodape()
    {
        PainelVidro painel = new(235) { Dock = DockStyle.Fill, Margin = new Padding(7), Padding = new Padding(10) };
        TableLayoutPanel grade = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));

        Button restaurar = TemaArcano.Botao("IMAGEM DO LOBBY", Color.FromArgb(53, 49, 72), (_, _) => AplicarFundo(Imagens.Lobby));
        _status.ForeColor = TemaArcano.RoxoClaro;
        Button iniciar = TemaArcano.Botao("⚔  INICIAR EXPEDIÇÃO", Color.FromArgb(119, 44, 163), (_, _) => IniciarPartida());
        Button sair = TemaArcano.Botao("SAIR", Color.FromArgb(83, 38, 49), (_, _) => Close());
        grade.Controls.Add(restaurar, 0, 0);
        grade.Controls.Add(_status, 1, 0);
        grade.Controls.Add(iniciar, 2, 0);
        grade.Controls.Add(sair, 3, 0);
        painel.Controls.Add(grade);
        return painel;
    }

    private void SelecionarMago(Mago mago)
    {
        _sessao.MagoSelecionado = mago;
        foreach ((Mago item, CartaoMago cartao) in _cartoesMagos)
        {
            cartao.Selecionado = ReferenceEquals(item, mago);
        }

        _fichaMago.Mago = mago;
        AtualizarStatus();
    }

    private void SelecionarMapa(MapaJogo mapa)
    {
        _sessao.MapaSelecionado = mapa;
        AplicarFundo(Imagens.ObterMapa(mapa));
        foreach ((MapaJogo item, CartaoMapa cartao) in _cartoesMapas)
        {
            cartao.Selecionado = ReferenceEquals(item, mapa);
        }

        _detalhesMapa.Text =
            $"{mapa.Nome.ToUpperInvariant()}\n" +
            $"◈ {mapa.Descricao}\n\n" +
            $"CHEFE FINAL\n{mapa.NomeChefe}\n\n" +
            $"AFINIDADE  {mapa.Afinidade}\nPERIGO  {mapa.MultiplicadorPerigo:0.00}x\n\n" +
            "O fundo foi alterado para o cenário selecionado.";
        _detalhesMapa.ForeColor = TemaArcano.Texto;
        AtualizarStatus();
    }

    private void AtualizarStatus()
    {
        _status.Text = _sessao.MagoSelecionado is null || _sessao.MapaSelecionado is null
            ? "Escolha um mago e um mapa"
            : $"{_sessao.MagoSelecionado.Nome}  ◆  {_sessao.MapaSelecionado.Nome}";

        ResultadoVisual? ultimo = _sessao.UltimoResultado;
        _resultado.Text = ultimo is null
            ? "ÚLTIMA EXPEDIÇÃO\n\nNenhuma jornada registrada."
            : $"ÚLTIMA EXPEDIÇÃO\n\n{(ultimo.Vitoria ? "VITÓRIA" : "DERROTA")} • {ultimo.Mago}\n" +
              $"{ultimo.Mapa}\nMortos: {ultimo.Inimigos}   Pontos: {ultimo.Pontuacao}\n" +
              $"Tempo: {ultimo.Tempo:mm\\:ss}";
    }

    private void IniciarPartida()
    {
        if (_sessao.MagoSelecionado is null || _sessao.MapaSelecionado is null)
        {
            return;
        }

        Hide();
        using TelaArena arena = new(_sessao, Imagens);
        arena.ShowDialog(this);
        AtualizarStatus();
        Show();
        Activate();
    }
}

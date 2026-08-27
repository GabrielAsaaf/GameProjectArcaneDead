namespace ArcaneDead.Grafico;

internal sealed class TelaCarregamento : TelaBase
{
    private readonly System.Windows.Forms.Timer _temporizador = new() { Interval = 620 };
    private readonly BarraCarregamento _progresso = new();
    private readonly Label _mensagem = new();
    private readonly TextBox _nome = new();
    private readonly Button _entrar;
    private readonly string[] _mensagens =
    [
        "Carregando recursos...",
        "Preparando os magos...",
        "Invocando criaturas...",
        "Abrindo os portais arcanos...",
        "Entrando no mundo de Arcane Dead..."
    ];
    private int _etapa;

    public TelaCarregamento(CatalogoImagens imagens) : base(imagens)
    {
        Text = "Arcane Dead — Portal de Entrada";
        AplicarFundo(imagens.Carregamento);

        TableLayoutPanel raiz = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            RowCount = 3,
            ColumnCount = 3,
            Padding = new Padding(36)
        };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 4));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 36));

        PainelVidro painel = new(220) { Dock = DockStyle.Fill, Padding = new Padding(26, 18, 26, 18) };
        TableLayoutPanel conteudo = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
        conteudo.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label portal = TemaArcano.Titulo("◈  PORTAL DE ACESSO  ◈", 18f);
        _mensagem.Text = _mensagens[0];
        _mensagem.Dock = DockStyle.Fill;
        _mensagem.TextAlign = ContentAlignment.MiddleCenter;
        _mensagem.Font = new Font("Segoe UI Semibold", 11f);
        _mensagem.ForeColor = TemaArcano.RoxoClaro;

        _progresso.Dock = DockStyle.Fill;
        _progresso.Maximo = _mensagens.Length;

        Label convite = TemaArcano.TextoLabel("IDENTIFIQUE O SOBREVIVENTE", 9.5f, ContentAlignment.BottomLeft);
        convite.ForeColor = TemaArcano.Ouro;

        _nome.Dock = DockStyle.Fill;
        _nome.Enabled = false;
        _nome.PlaceholderText = "Digite seu nome";
        _nome.BackColor = Color.FromArgb(24, 15, 35);
        _nome.ForeColor = Color.White;
        _nome.BorderStyle = BorderStyle.FixedSingle;
        _nome.Font = new Font("Segoe UI", 13f);
        _nome.Margin = new Padding(0, 7, 0, 5);
        _entrar = TemaArcano.Botao("ENTRAR NO LOBBY", TemaArcano.Roxo, (_, _) => EntrarNoLobby());
        _entrar.Enabled = false;
        _nome.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && _entrar.Enabled)
            {
                EntrarNoLobby();
            }
        };

        conteudo.Controls.Add(portal, 0, 0);
        conteudo.Controls.Add(_mensagem, 0, 1);
        conteudo.Controls.Add(_progresso, 0, 2);
        conteudo.Controls.Add(convite, 0, 3);
        conteudo.Controls.Add(_nome, 0, 4);
        conteudo.Controls.Add(_entrar, 0, 5);
        painel.Controls.Add(conteudo);
        raiz.Controls.Add(painel, 1, 2);
        Controls.Add(raiz);

        _temporizador.Tick += AtualizarCarregamento;
        Shown += (_, _) => _temporizador.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _temporizador.Dispose();
        }

        base.Dispose(disposing);
    }

    private void AtualizarCarregamento(object? sender, EventArgs e)
    {
        _etapa++;
        _progresso.Valor = Math.Min(_etapa, _progresso.Maximo);

        if (_etapa < _mensagens.Length)
        {
            _mensagem.Text = _mensagens[_etapa];
            return;
        }

        _temporizador.Stop();
        _mensagem.Text = "Portal estabilizado. A arena aguarda.";
        _mensagem.ForeColor = TemaArcano.Verde;
        _nome.Enabled = true;
        _entrar.Enabled = true;
        _nome.Focus();
    }

    private void EntrarNoLobby()
    {
        SessaoVisual sessao = new()
        {
            NomeJogador = string.IsNullOrWhiteSpace(_nome.Text) ? "Andarilho" : _nome.Text.Trim()
        };

        Hide();
        using TelaLobby lobby = new(sessao, Imagens);
        lobby.ShowDialog(this);
        Close();
    }
}

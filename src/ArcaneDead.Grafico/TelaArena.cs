using ArcaneDead.Entidades;
using ArcaneDead.Mapas;
using System.Runtime.InteropServices;

namespace ArcaneDead.Grafico;

/// <summary>
/// Janela hospedeira da arena gráfica em tempo real. Usa dados de mago e mapa do
/// domínio, mas ainda não executa a campanha nem o motor de turnos do Console.
/// </summary>
internal sealed class TelaArena : TelaBase
{
    private readonly SessaoVisual _sessao;
    private readonly ArenaCampo _campo;
    private readonly Label _hud = TemaArcano.TextoLabel(string.Empty, 10.5f);
    private readonly Label _objetivo = TemaArcano.TextoLabel(string.Empty, 10f, ContentAlignment.MiddleRight);
    private readonly DateTime _inicio = DateTime.Now;
    private bool _encerrada;

    public TelaArena(SessaoVisual sessao, CatalogoImagens imagens) : base(imagens)
    {
        _sessao = sessao;
        Mago mago = sessao.MagoSelecionado ?? throw new InvalidOperationException("Mago não selecionado.");
        MapaJogo mapa = sessao.MapaSelecionado ?? throw new InvalidOperationException("Mapa não selecionado.");
        Text = $"Arcane Dead — {mapa.Nome}";
        AplicarFundo(imagens.ObterMapa(mapa));

        TableLayoutPanel raiz = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 3
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));

        PainelVidro topo = new(224) { Dock = DockStyle.Fill, Margin = new Padding(7), Padding = new Padding(14) };
        TableLayoutPanel topoGrade = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        topoGrade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        topoGrade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        topoGrade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        Label titulo = TemaArcano.Titulo(mapa.Nome.ToUpperInvariant(), 18f);
        titulo.ForeColor = TemaArcano.Ouro;
        topoGrade.Controls.Add(_hud, 0, 0);
        topoGrade.Controls.Add(titulo, 1, 0);
        topoGrade.Controls.Add(_objetivo, 2, 0);
        topo.Controls.Add(topoGrade);

        _campo = new ArenaCampo(mago, mapa) { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        _campo.EstadoAlterado += (_, _) => AtualizarHud();
        _campo.Encerrada += (_, venceu) => EncerrarPartida(venceu);

        PainelVidro rodape = new(224) { Dock = DockStyle.Fill, Margin = new Padding(7), Padding = new Padding(10) };
        TableLayoutPanel rodapeGrade = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        rodapeGrade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23));
        rodapeGrade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        rodapeGrade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23));
        Button voltar = TemaArcano.Botao("← RETORNAR AO LOBBY", Color.FromArgb(68, 49, 79), (_, _) => Close());
        Label controles = TemaArcano.TextoLabel(
            "WASD / SETAS  MOVER     •     ESPAÇO  ATACAR     •     Derrote a horda e o chefe final",
            10f,
            ContentAlignment.MiddleCenter);
        controles.ForeColor = TemaArcano.RoxoClaro;
        Label elemento = TemaArcano.TextoLabel($"FOCO ARCANO\n{mago.Elemento}", 9.5f, ContentAlignment.MiddleRight);
        elemento.ForeColor = TemaArcano.Ciano;
        rodapeGrade.Controls.Add(voltar, 0, 0);
        rodapeGrade.Controls.Add(controles, 1, 0);
        rodapeGrade.Controls.Add(elemento, 2, 0);
        rodape.Controls.Add(rodapeGrade);

        raiz.Controls.Add(topo, 0, 0);
        raiz.Controls.Add(_campo, 0, 1);
        raiz.Controls.Add(rodape, 0, 2);
        Controls.Add(raiz);

        AtualizarHud();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Focus();
        _campo.Iniciar();
    }

    protected override bool ProcessCmdKey(ref Message mensagem, Keys tecla)
    {
        Keys codigo = tecla & Keys.KeyCode;
        if (codigo == Keys.Escape)
        {
            Close();
            return true;
        }

        bool usado = codigo switch
        {
            Keys.W or Keys.Up or
            Keys.S or Keys.Down or
            Keys.A or Keys.Left or
            Keys.D or Keys.Right => true,
            Keys.Space => _campo.Atacar(),
            _ => false
        };
        return usado || base.ProcessCmdKey(ref mensagem, tecla);
    }

    private void AtualizarHud()
    {
        _hud.Text =
            $"{_campo.Mago.Nome.ToUpperInvariant()}  •  { _campo.Mago.Elemento}\n" +
            $"VIDA  {_campo.VidaAtual}/{_campo.Mago.VidaMaxima}    PODER  {_campo.PoderAtaque}    " +
            $"MAGIA  {_campo.NomeMagia}";
        _hud.ForeColor = _campo.VidaAtual > _campo.Mago.VidaMaxima / 3 ? TemaArcano.Ciano : TemaArcano.Vermelho;
        _objetivo.Text =
            $"HORDA RESTANTE  {_campo.InimigosRestantes}\n" +
            $"DANO CAUSADO  {_campo.DanoCausado}    RECEBIDO  {_campo.DanoRecebido}";
        _objetivo.ForeColor = TemaArcano.Texto;
    }

    private void EncerrarPartida(bool venceu)
    {
        if (_encerrada)
        {
            return;
        }

        _encerrada = true;
        TimeSpan duracao = DateTime.Now - _inicio;
        int pontuacao = Math.Max(0,
            (_campo.InimigosDerrotados * 450) +
            _campo.DanoCausado -
            (_campo.DanoRecebido * 2) +
            (venceu ? 2500 : 0));
        _sessao.UltimoResultado = new ResultadoVisual(
            _campo.Mago.Nome,
            _campo.Mapa.Nome,
            _campo.InimigosDerrotados,
            _campo.DanoCausado,
            _campo.DanoRecebido,
            duracao,
            pontuacao,
            venceu);

        BeginInvoke(() =>
        {
            Hide();
            using TelaConclusao conclusao = new(_sessao, Imagens);
            conclusao.ShowDialog(this);
            Close();
        });
    }
}

/// <summary>
/// Simulação visual em tempo real do protótipo Forms, com movimento, projéteis e
/// inimigos próprios; deve ser substituída ou adaptada para replicar as regras do núcleo.
/// </summary>
internal sealed class ArenaCampo : Control
{
    private const float LarguraMundo = 1000f;
    private const float AlturaMundo = 600f;
    private readonly System.Windows.Forms.Timer _animacao = new() { Interval = 70 };
    private readonly List<InimigoVisual> _inimigos;
    private readonly List<ProjetilVisual> _projeteis = [];
    private readonly List<TextoFlutuante> _textosFlutuantes = [];
    private PointF _jogador = new(500, 475);
    private PointF _direcaoMago = new(0, -1);
    private int _pulso;
    private int _esperaDano;
    private int _recargaAtaque;
    private int _flashConjuracao;
    private int _tremorTela;
    private int _flashDano;
    private bool _finalizado;

    public ArenaCampo(Mago mago, MapaJogo mapa)
    {
        Mago = mago;
        Mapa = mapa;
        VidaAtual = mago.VidaMaxima;
        PoderAtaque = Math.Max(22, mago.Forca + 15);
        _inimigos =
        [
            new("Zumbi Errante", new PointF(185, 205), 45, false),
            new("Corredor Morto", new PointF(790, 230), 45, false),
            new("Necromante", new PointF(310, 370), 65, false),
            new(mapa.NomeChefe, new PointF(510, 105), 125, true)
        ];
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.Selectable,
            true);
        TabStop = false;
        _animacao.Tick += Animar;
    }

    public event EventHandler? EstadoAlterado;
    public event EventHandler<bool>? Encerrada;
    public Mago Mago { get; }
    public MapaJogo Mapa { get; }
    public int VidaAtual { get; private set; }
    public int PoderAtaque { get; }
    public string NomeMagia => Mago.Habilidades.FirstOrDefault()?.Nome ?? "Rajada Arcana";
    public int DanoCausado { get; private set; }
    public int DanoRecebido { get; private set; }
    public int InimigosDerrotados { get; private set; }
    public int InimigosRestantes => _inimigos.Count(i => i.Vida > 0);

    public void Iniciar() => _animacao.Start();

    public bool Mover(int x, int y)
    {
        if (_finalizado)
        {
            return false;
        }

        MoverComPasso(x, y, 24f);
        return true;
    }

    public bool Atacar()
    {
        if (_finalizado || _recargaAtaque > 0)
        {
            return true;
        }

        InimigoVisual? alvo = _inimigos
            .Where(i => i.Vida > 0)
            .OrderBy(i => Distancia(i.Posicao, _jogador))
            .FirstOrDefault();
        PointF origem = new(_jogador.X + 31, _jogador.Y - 31);
        PointF direcao = alvo is null
            ? _direcaoMago
            : Normalizar(
                new PointF(alvo.Posicao.X - origem.X, alvo.Posicao.Y - origem.Y),
                _direcaoMago);
        _direcaoMago = direcao;
        _projeteis.Add(new ProjetilVisual(
            origem,
            new PointF(direcao.X * 31f, direcao.Y * 31f),
            alvo));
        _recargaAtaque = 6;
        _flashConjuracao = 4;

        Invalidate();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animacao.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float escalaX = Width / LarguraMundo;
        float escalaY = Height / AlturaMundo;
        e.Graphics.ScaleTransform(escalaX, escalaY);

        if (_tremorTela > 0)
        {
            float intensidade = _tremorTela / 14f;
            float deslocX = (((_pulso * 37) % 9) - 4) * intensidade;
            float deslocY = (((_pulso * 53) % 7) - 3) * intensidade;
            e.Graphics.TranslateTransform(deslocX, deslocY);
        }

        using Brush vinheta = new SolidBrush(Color.FromArgb(42, 7, 2, 15));
        e.Graphics.FillRectangle(vinheta, 0, 0, LarguraMundo, AlturaMundo);
        DesenharSelo(e.Graphics);

        foreach (InimigoVisual inimigo in _inimigos.Where(i => i.Vida > 0 || i.Morrendo))
        {
            DesenharInimigo(e.Graphics, inimigo);
        }

        foreach (ProjetilVisual projetil in _projeteis)
        {
            DesenharProjetil(e.Graphics, projetil);
        }

        DesenharMago(e.Graphics);

        foreach (TextoFlutuante texto in _textosFlutuantes)
        {
            DesenharTextoFlutuante(e.Graphics, texto);
        }

        if (_flashDano > 0)
        {
            int alpha = (int)(130 * (_flashDano / 12f));
            using Brush vinhetaDano = new SolidBrush(Color.FromArgb(alpha, 200, 25, 25));
            e.Graphics.FillRectangle(vinhetaDano, 0, 0, LarguraMundo, AlturaMundo);
        }
    }

    private static void DesenharTextoFlutuante(Graphics g, TextoFlutuante texto)
    {
        int alpha = (int)Math.Clamp(255f * (texto.Vida / 28f), 0, 255);
        using Font fonte = new("Segoe UI Semibold", 14f, FontStyle.Bold);
        using Brush sombra = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0));
        using Brush corTexto = new SolidBrush(Color.FromArgb(alpha, texto.Cor));
        using StringFormat centro = new() { Alignment = StringAlignment.Center };
        RectangleF areaSombra = new(texto.Posicao.X - 60 + 1, texto.Posicao.Y + 1, 120, 22);
        RectangleF area = new(texto.Posicao.X - 60, texto.Posicao.Y, 120, 22);
        g.DrawString(texto.Texto, fonte, sombra, areaSombra, centro);
        g.DrawString(texto.Texto, fonte, corTexto, area, centro);
    }

    private void Animar(object? sender, EventArgs e)
    {
        if (_finalizado)
        {
            return;
        }

        _pulso++;
        _recargaAtaque = Math.Max(0, _recargaAtaque - 1);
        _flashConjuracao = Math.Max(0, _flashConjuracao - 1);
        _esperaDano = Math.Max(0, _esperaDano - 1);
        _tremorTela = Math.Max(0, _tremorTela - 1);
        _flashDano = Math.Max(0, _flashDano - 1);
        AtualizarMovimentoContinuo();
        AtualizarProjeteis();
        AtualizarEfeitosInimigos();
        AtualizarTextosFlutuantes();

        foreach (InimigoVisual inimigo in _inimigos.Where(i => i.Vida > 0))
        {
            float distancia = Distancia(inimigo.Posicao, _jogador);
            if (distancia < 300 && distancia > (inimigo.Chefe ? 68 : 48))
            {
                float passo = inimigo.Chefe ? 2.0f : 2.8f;
                float dx = (_jogador.X - inimigo.Posicao.X) / distancia;
                float dy = (_jogador.Y - inimigo.Posicao.Y) / distancia;
                inimigo.Posicao = new PointF(inimigo.Posicao.X + (dx * passo), inimigo.Posicao.Y + (dy * passo));
            }
            else if (distancia <= (inimigo.Chefe ? 72 : 52) && _esperaDano == 0)
            {
                int dano = inimigo.Chefe ? 16 : 8;
                VidaAtual = Math.Max(0, VidaAtual - dano);
                DanoRecebido += dano;
                _esperaDano = 10;
                _tremorTela = inimigo.Chefe ? 14 : 8;
                _flashDano = 12;
                EstadoAlterado?.Invoke(this, EventArgs.Empty);
                if (VidaAtual == 0)
                {
                    Finalizar(false);
                    break;
                }
            }
        }

        Invalidate();
    }

    private void AtualizarMovimentoContinuo()
    {
        Form? janela = FindForm();
        if (janela is null || !janela.ContainsFocus)
        {
            return;
        }

        int horizontal =
            (TeclaPressionada(Keys.D) || TeclaPressionada(Keys.Right) ? 1 : 0) -
            (TeclaPressionada(Keys.A) || TeclaPressionada(Keys.Left) ? 1 : 0);
        int vertical =
            (TeclaPressionada(Keys.S) || TeclaPressionada(Keys.Down) ? 1 : 0) -
            (TeclaPressionada(Keys.W) || TeclaPressionada(Keys.Up) ? 1 : 0);

        if (horizontal == 0 && vertical == 0)
        {
            return;
        }

        PointF direcao = Normalizar(new PointF(horizontal, vertical), _direcaoMago);
        MoverComPasso(direcao.X, direcao.Y, 19f);
    }

    private void MoverComPasso(float x, float y, float passo)
    {
        _direcaoMago = Normalizar(new PointF(x, y), _direcaoMago);
        _jogador = new PointF(
            Math.Clamp(_jogador.X + (x * passo), 75, LarguraMundo - 75),
            Math.Clamp(_jogador.Y + (y * passo), 86, AlturaMundo - 78));
    }

    private static bool TeclaPressionada(Keys tecla)
    {
        return (GetAsyncKeyState((int)tecla) & 0x8000) != 0;
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int teclaVirtual);

    private void AtualizarProjeteis()
    {
        for (int indice = _projeteis.Count - 1; indice >= 0; indice--)
        {
            ProjetilVisual projetil = _projeteis[indice];
            projetil.Duracao--;
            projetil.PosicaoAnterior = projetil.Posicao;

            if (projetil.Alvo is not null && projetil.Alvo.Vida > 0)
            {
                PointF direcao = Normalizar(
                    new PointF(
                        projetil.Alvo.Posicao.X - projetil.Posicao.X,
                        projetil.Alvo.Posicao.Y - projetil.Posicao.Y),
                    projetil.Velocidade);
                projetil.Velocidade = new PointF(direcao.X * 31f, direcao.Y * 31f);
            }

            projetil.Posicao = new PointF(
                projetil.Posicao.X + projetil.Velocidade.X,
                projetil.Posicao.Y + projetil.Velocidade.Y);

            InimigoVisual? atingido = _inimigos
                .Where(inimigo => inimigo.Vida > 0)
                .FirstOrDefault(inimigo =>
                    Distancia(inimigo.Posicao, projetil.Posicao) <= (inimigo.Chefe ? 52 : 35));

            if (atingido is not null)
            {
                AplicarImpacto(atingido);
                _projeteis.RemoveAt(indice);
                continue;
            }

            bool foraDaArena =
                projetil.Posicao.X < -30 || projetil.Posicao.X > LarguraMundo + 30 ||
                projetil.Posicao.Y < -30 || projetil.Posicao.Y > AlturaMundo + 30;
            if (projetil.Duracao <= 0 || foraDaArena)
            {
                _projeteis.RemoveAt(indice);
            }
        }
    }

    private void AtualizarEfeitosInimigos()
    {
        foreach (InimigoVisual inimigo in _inimigos)
        {
            if (inimigo.FlashAcerto > 0)
            {
                inimigo.FlashAcerto--;
            }

            if (inimigo.Morrendo)
            {
                inimigo.QuadroMorte--;
                if (inimigo.QuadroMorte <= 0)
                {
                    inimigo.Morrendo = false;
                }
            }
        }
    }

    private void AtualizarTextosFlutuantes()
    {
        for (int indice = _textosFlutuantes.Count - 1; indice >= 0; indice--)
        {
            TextoFlutuante texto = _textosFlutuantes[indice];
            texto.Posicao = new PointF(texto.Posicao.X, texto.Posicao.Y - 1.1f);
            texto.Vida--;
            if (texto.Vida <= 0)
            {
                _textosFlutuantes.RemoveAt(indice);
            }
        }
    }

    private void AplicarImpacto(InimigoVisual alvo)
    {
        int dano = Math.Min(PoderAtaque, alvo.Vida);
        alvo.Vida -= dano;
        alvo.FlashAcerto = 6;
        DanoCausado += dano;
        _textosFlutuantes.Add(new TextoFlutuante
        {
            Texto = dano.ToString(),
            Posicao = new PointF(alvo.Posicao.X + ((_pulso % 5) - 2), alvo.Posicao.Y - (alvo.Chefe ? 78 : 56)),
            Cor = Color.White
        });

        if (alvo.Vida == 0)
        {
            InimigosDerrotados++;
            alvo.Morrendo = true;
            alvo.QuadroMorte = 18;
            _textosFlutuantes.Add(new TextoFlutuante
            {
                Texto = "ABATIDO",
                Posicao = new PointF(alvo.Posicao.X, alvo.Posicao.Y - (alvo.Chefe ? 104 : 78)),
                Cor = TemaArcano.Ouro,
                Vida = 42
            });
        }

        EstadoAlterado?.Invoke(this, EventArgs.Empty);
        if (InimigosRestantes == 0)
        {
            Finalizar(true);
        }
    }

    private void Finalizar(bool venceu)
    {
        _finalizado = true;
        _animacao.Stop();
        Encerrada?.Invoke(this, venceu);
    }

    private void DesenharSelo(Graphics g)
    {
        float pulso = 4f + (float)Math.Sin(_pulso / 5d) * 3f;
        using Pen circulo = new(Color.FromArgb(125, TemaArcano.RoxoClaro), 3f);
        using Pen raio = new(Color.FromArgb(85, TemaArcano.Ciano), 1.4f);
        g.DrawEllipse(circulo, 355 - pulso, 175 - pulso, 290 + (pulso * 2), 290 + (pulso * 2));
        g.DrawEllipse(raio, 407, 227, 186, 186);
        for (int indice = 0; indice < 8; indice++)
        {
            double angulo = Math.PI * 2 * indice / 8;
            PointF a = new(500 + ((float)Math.Cos(angulo) * 95), 320 + ((float)Math.Sin(angulo) * 95));
            PointF b = new(500 + ((float)Math.Cos(angulo) * 142), 320 + ((float)Math.Sin(angulo) * 142));
            g.DrawLine(raio, a, b);
        }
    }

    private void DesenharMago(Graphics g)
    {
        Color primaria = Mago.Elemento.ToString() switch
        {
            "Fogo" => Color.FromArgb(235, 72, 32),
            "Gelo" => Color.FromArgb(55, 176, 246),
            _ => Color.FromArgb(132, 219, 63)
        };
        float x = _jogador.X;
        float y = _jogador.Y;

        using Brush sombra = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
        g.FillEllipse(sombra, x - 34, y + 37, 68, 18);
        using Brush manto = new SolidBrush(Color.FromArgb(225, primaria));
        using Brush escuro = new SolidBrush(Color.FromArgb(26, 19, 35));
        using Pen contorno = new(Color.FromArgb(245, TemaArcano.Ouro), 3f);
        PointF[] corpo = [new(x - 30, y + 40), new(x - 18, y - 10), new(x + 18, y - 10), new(x + 33, y + 40)];
        g.FillPolygon(manto, corpo);
        g.DrawPolygon(contorno, corpo);
        g.FillEllipse(escuro, x - 19, y - 24, 38, 38);
        PointF[] chapeu = [new(x - 39, y - 22), new(x + 38, y - 22), new(x + 5, y - 77), new(x - 8, y - 48)];
        g.FillPolygon(manto, chapeu);
        g.DrawPolygon(contorno, chapeu);
        using Brush olhos = new SolidBrush(Color.White);
        g.FillEllipse(olhos, x - 10, y - 10, 6, 5);
        g.FillEllipse(olhos, x + 4, y - 10, 6, 5);
        using Pen cajado = new(Color.FromArgb(116, 74, 38), 5f);
        g.DrawLine(cajado, x + 28, y - 18, x + 43, y + 48);
        using Brush gema = new SolidBrush(primaria);
        g.FillEllipse(gema, x + 19, y - 39, 24, 24);
        g.DrawEllipse(contorno, x + 19, y - 39, 24, 24);
        if (_flashConjuracao > 0)
        {
            int tamanho = 24 + (_flashConjuracao * 4);
            using Pen brilho = new(Color.FromArgb(185, primaria), 4f);
            g.DrawEllipse(brilho, x + 31 - (tamanho / 2), y - 27 - (tamanho / 2), tamanho, tamanho);
        }
        using Font nome = new("Georgia", 10f, FontStyle.Bold);
        using StringFormat centro = new() { Alignment = StringAlignment.Center };
        g.DrawString(Mago.Nome, nome, Brushes.White, new RectangleF(x - 75, y + 57, 150, 24), centro);
    }

    private void DesenharProjetil(Graphics g, ProjetilVisual projetil)
    {
        Color primaria = Mago.Elemento.ToString() switch
        {
            "Fogo" => Color.FromArgb(255, 92, 24),
            "Gelo" => Color.FromArgb(55, 210, 255),
            _ => Color.FromArgb(133, 255, 71)
        };
        Color nucleo = Mago.Elemento.ToString() switch
        {
            "Fogo" => Color.FromArgb(255, 226, 74),
            "Gelo" => Color.White,
            _ => Color.FromArgb(220, 145, 255)
        };
        PointF posicao = projetil.Posicao;
        PointF direcao = Normalizar(projetil.Velocidade, new PointF(0, -1));
        PointF cauda = new(posicao.X - (direcao.X * 46), posicao.Y - (direcao.Y * 46));

        using Pen rastroExterno = new(Color.FromArgb(70, primaria), 18f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        using Pen rastro = new(Color.FromArgb(190, primaria), 7f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        g.DrawLine(rastroExterno, cauda, posicao);
        g.DrawLine(rastro, cauda, posicao);

        if (Mago.Elemento.ToString() == "Gelo")
        {
            PointF lateral = new(-direcao.Y * 11, direcao.X * 11);
            PointF[] cristal =
            [
                new(posicao.X + (direcao.X * 19), posicao.Y + (direcao.Y * 19)),
                new(posicao.X + lateral.X, posicao.Y + lateral.Y),
                new(posicao.X - (direcao.X * 17), posicao.Y - (direcao.Y * 17)),
                new(posicao.X - lateral.X, posicao.Y - lateral.Y)
            ];
            using Brush gelo = new SolidBrush(primaria);
            using Pen borda = new(nucleo, 3f);
            g.FillPolygon(gelo, cristal);
            g.DrawPolygon(borda, cristal);
        }
        else
        {
            using Brush aura = new SolidBrush(Color.FromArgb(90, primaria));
            using Brush esfera = new SolidBrush(primaria);
            using Brush centro = new SolidBrush(nucleo);
            g.FillEllipse(aura, posicao.X - 22, posicao.Y - 22, 44, 44);
            g.FillEllipse(esfera, posicao.X - 14, posicao.Y - 14, 28, 28);
            g.FillEllipse(centro, posicao.X - 7, posicao.Y - 7, 14, 14);
        }
    }

    private static void DesenharInimigo(Graphics g, InimigoVisual inimigo)
    {
        if (inimigo.Morrendo)
        {
            DesenharDissolucaoInimigo(g, inimigo);
            return;
        }

        float x = inimigo.Posicao.X;
        float y = inimigo.Posicao.Y;
        float escala = inimigo.Chefe ? 1.35f : 1f;
        float flash = inimigo.FlashAcerto / 6f;
        System.Drawing.Drawing2D.GraphicsState estadoArena = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(escala, escala);
        using Brush sombra = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
        Color corPele = inimigo.Chefe ? Color.FromArgb(126, 67, 143) : Color.FromArgb(84, 128, 78);
        if (flash > 0)
        {
            corPele = Misturar(corPele, Color.White, flash);
        }

        using Brush pele = new SolidBrush(corPele);
        using Brush roupa = new SolidBrush(Color.FromArgb(45, 37, 51));
        using Pen contorno = new(Color.FromArgb(210, 21, 13, 27), 3f);
        g.FillEllipse(sombra, -31, 32, 62, 16);
        g.FillRectangle(roupa, -21, -4, 42, 46);
        g.DrawRectangle(contorno, -21, -4, 42, 46);
        g.FillEllipse(pele, -23, -39, 46, 43);
        g.DrawEllipse(contorno, -23, -39, 46, 43);
        g.DrawLine(new Pen(pele, 9f), -17, 2, -39, 23);
        g.DrawLine(new Pen(pele, 9f), 17, 2, 39, 20);
        using Brush olho = new SolidBrush(inimigo.Chefe ? TemaArcano.RoxoClaro : Color.FromArgb(194, 255, 75));
        g.FillEllipse(olho, -13, -23, 8, 7);
        g.FillEllipse(olho, 6, -23, 8, 7);
        g.DrawLine(Pens.Black, -9, -9, 10, -8);
        if (inimigo.Chefe)
        {
            using Pen chifres = new(TemaArcano.Ouro, 5f);
            g.DrawLine(chifres, -18, -32, -31, -52);
            g.DrawLine(chifres, 18, -32, 31, -52);
        }

        if (flash > 0)
        {
            using Brush brilhoAcerto = new SolidBrush(Color.FromArgb((int)(150 * flash), 255, 255, 255));
            g.FillEllipse(brilhoAcerto, -25, -41, 50, 46);
        }

        g.Restore(estadoArena);

        float larguraVida = inimigo.Chefe ? 110 : 76;
        float proporcao = inimigo.Vida / (float)inimigo.VidaMaxima;
        using Brush fundoVida = new SolidBrush(Color.FromArgb(205, 16, 8, 19));
        using Brush vida = new SolidBrush(inimigo.Chefe ? TemaArcano.RoxoClaro : TemaArcano.Vermelho);
        g.FillRectangle(fundoVida, x - (larguraVida / 2), y - (inimigo.Chefe ? 83 : 63), larguraVida, 9);
        g.FillRectangle(vida, x - (larguraVida / 2), y - (inimigo.Chefe ? 83 : 63), larguraVida * proporcao, 9);
        using Font fonte = new("Segoe UI", inimigo.Chefe ? 9f : 8f, FontStyle.Bold);
        using StringFormat centro = new() { Alignment = StringAlignment.Center };
        g.DrawString(inimigo.Nome, fonte, Brushes.White, new RectangleF(x - 90, y + (inimigo.Chefe ? 61 : 48), 180, 20), centro);
    }

    /// <summary>
    /// Efeito de dissolução ao abater um inimigo: em vez de sumir instantaneamente,
    /// esvai em partículas radiais que crescem e desaparecem ao longo de ~18 quadros.
    /// </summary>
    private static void DesenharDissolucaoInimigo(Graphics g, InimigoVisual inimigo)
    {
        float progresso = 1f - Math.Clamp(inimigo.QuadroMorte / 18f, 0f, 1f);
        int alpha = (int)(235 * (1f - progresso));
        if (alpha <= 0)
        {
            return;
        }

        float x = inimigo.Posicao.X;
        float y = inimigo.Posicao.Y;
        Color corParticula = inimigo.Chefe ? TemaArcano.RoxoClaro : Color.FromArgb(230, 255, 245);
        using Brush particula = new SolidBrush(Color.FromArgb(alpha, corParticula));
        float raioMaximo = inimigo.Chefe ? 70f : 42f;
        int quantidade = inimigo.Chefe ? 12 : 8;
        for (int indice = 0; indice < quantidade; indice++)
        {
            double angulo = (Math.PI * 2 * indice / quantidade) + progresso;
            float raio = 12f + (progresso * raioMaximo);
            float px = x + ((float)Math.Cos(angulo) * raio);
            float py = y + ((float)Math.Sin(angulo) * raio);
            float tamanho = Math.Max(2f, 9f * (1f - progresso));
            g.FillEllipse(particula, px - (tamanho / 2), py - (tamanho / 2), tamanho, tamanho);
        }
    }

    private static Color Misturar(Color origem, Color destino, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            origem.A + (int)((destino.A - origem.A) * t),
            origem.R + (int)((destino.R - origem.R) * t),
            origem.G + (int)((destino.G - origem.G) * t),
            origem.B + (int)((destino.B - origem.B) * t));
    }

    private static float Distancia(PointF a, PointF b)
    {
        float x = a.X - b.X;
        float y = a.Y - b.Y;
        return MathF.Sqrt((x * x) + (y * y));
    }

    private static PointF Normalizar(PointF vetor, PointF alternativa)
    {
        float tamanho = MathF.Sqrt((vetor.X * vetor.X) + (vetor.Y * vetor.Y));
        return tamanho < 0.001f
            ? alternativa
            : new PointF(vetor.X / tamanho, vetor.Y / tamanho);
    }

    private sealed class ProjetilVisual
    {
        public ProjetilVisual(PointF posicao, PointF velocidade, InimigoVisual? alvo)
        {
            Posicao = posicao;
            PosicaoAnterior = posicao;
            Velocidade = velocidade;
            Alvo = alvo;
        }

        public PointF Posicao { get; set; }
        public PointF PosicaoAnterior { get; set; }
        public PointF Velocidade { get; set; }
        public InimigoVisual? Alvo { get; }
        public int Duracao { get; set; } = 55;
    }

    private sealed class InimigoVisual
    {
        public InimigoVisual(string nome, PointF posicao, int vida, bool chefe)
        {
            Nome = nome;
            Posicao = posicao;
            Vida = vida;
            VidaMaxima = vida;
            Chefe = chefe;
        }

        public string Nome { get; }
        public PointF Posicao { get; set; }
        public int Vida { get; set; }
        public int VidaMaxima { get; }
        public bool Chefe { get; }

        /// <summary>Quadros restantes do flash branco ao ser atingido.</summary>
        public int FlashAcerto { get; set; }

        /// <summary>Verdadeiro enquanto a animação de dissolução ao morrer está em curso.</summary>
        public bool Morrendo { get; set; }

        /// <summary>Quadros restantes da dissolução (contagem regressiva a partir de 18).</summary>
        public int QuadroMorte { get; set; }
    }

    /// <summary>Número de dano ou rótulo (ex.: "ABATIDO") que sobe e esvai sobre um alvo.</summary>
    private sealed class TextoFlutuante
    {
        public required string Texto { get; init; }
        public required PointF Posicao { get; set; }
        public required Color Cor { get; init; }
        public int Vida { get; set; } = 28;
    }
}

namespace ArcaneDead.Grafico;

internal static class TemaArcano
{
    public static readonly Color Fundo = Color.FromArgb(8, 5, 18);
    public static readonly Color Roxo = Color.FromArgb(151, 61, 220);
    public static readonly Color RoxoClaro = Color.FromArgb(211, 143, 255);
    public static readonly Color Ouro = Color.FromArgb(231, 177, 70);
    public static readonly Color Texto = Color.FromArgb(245, 239, 251);
    public static readonly Color TextoSecundario = Color.FromArgb(194, 183, 205);
    public static readonly Color Verde = Color.FromArgb(71, 210, 120);
    public static readonly Color Vermelho = Color.FromArgb(230, 74, 65);
    public static readonly Color Ciano = Color.FromArgb(68, 202, 255);

    public static Label Titulo(string texto, float tamanho = 25f)
    {
        return new Label
        {
            Text = texto,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Texto,
            BackColor = Color.Transparent,
            Font = new Font("Georgia", tamanho, FontStyle.Bold)
        };
    }

    public static Label TextoLabel(
        string texto,
        float tamanho = 10.5f,
        ContentAlignment alinhamento = ContentAlignment.MiddleLeft)
    {
        return new Label
        {
            Text = texto,
            Dock = DockStyle.Fill,
            TextAlign = alinhamento,
            ForeColor = Texto,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", tamanho)
        };
    }

    public static Button Botao(string texto, Color cor, EventHandler clique)
    {
        Button botao = new()
        {
            Text = texto,
            Height = 50,
            Dock = DockStyle.Fill,
            Margin = new Padding(6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(cor.R, cor.G, cor.B),
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false
        };
        botao.FlatAppearance.BorderColor = Color.FromArgb(220, 232, 213, 255);
        botao.FlatAppearance.BorderSize = 1;
        botao.FlatAppearance.MouseOverBackColor = ControlPaint.Light(cor, 0.12f);
        botao.Click += clique;
        return botao;
    }
}

internal sealed class PainelVidro : Panel
{
    public PainelVidro(int opacidade = 225)
    {
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint,
            true);
        BackColor = Color.FromArgb(opacidade, 8, 5, 18);
        Padding = new Padding(16);
        Margin = new Padding(8);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using Pen borda = new(Color.FromArgb(185, TemaArcano.Roxo), 2f);
        Rectangle area = ClientRectangle;
        area.Width -= 1;
        area.Height -= 1;
        e.Graphics.DrawRectangle(borda, area);
    }
}

/// <summary>
/// Barra de progresso com o mesmo verniz visual do resto do jogo — o
/// <see cref="ProgressBar"/> nativo do Windows Forms usa as cores do tema do
/// sistema operacional (verde/azul), quebrando a paleta roxo/dourado em toda
/// a tela de carregamento.
/// </summary>
internal sealed class BarraCarregamento : Control
{
    private int _valor;
    private int _maximo = 100;
    private float _valorAnimado;
    private readonly System.Windows.Forms.Timer _suavizacao = new() { Interval = 15 };

    public BarraCarregamento()
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        Height = 22;
        _suavizacao.Tick += (_, _) => AproximarValorAnimado();
    }

    public int Maximo
    {
        get => _maximo;
        set => _maximo = Math.Max(1, value);
    }

    public int Valor
    {
        get => _valor;
        set
        {
            _valor = Math.Clamp(value, 0, _maximo);
            _suavizacao.Start();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _suavizacao.Dispose();
        }

        base.Dispose(disposing);
    }

    private void AproximarValorAnimado()
    {
        float alvo = _valor;
        float diferenca = alvo - _valorAnimado;
        if (Math.Abs(diferenca) < 0.01f)
        {
            _valorAnimado = alvo;
            _suavizacao.Stop();
        }
        else
        {
            _valorAnimado += diferenca * 0.22f;
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Rectangle trilho = new(0, 0, Width - 1, Height - 1);

        using Brush fundo = new SolidBrush(Color.FromArgb(220, 20, 13, 32));
        g.FillRectangle(fundo, trilho);

        float proporcao = Math.Clamp(_valorAnimado / _maximo, 0f, 1f);
        int larguraPreenchida = (int)((Width - 2) * proporcao);
        if (larguraPreenchida > 0)
        {
            Rectangle preenchido = new(1, 1, larguraPreenchida, Height - 3);
            using System.Drawing.Drawing2D.LinearGradientBrush gradiente = new(
                preenchido,
                TemaArcano.Roxo,
                TemaArcano.Ouro,
                0f);
            g.FillRectangle(gradiente, preenchido);

            // Brilho sutil na metade superior, como um verniz de vidro.
            Rectangle brilhoArea = new(1, 1, larguraPreenchida, Math.Max(1, (Height - 3) / 2));
            using Brush brilho = new SolidBrush(Color.FromArgb(45, 255, 255, 255));
            g.FillRectangle(brilho, brilhoArea);
        }

        using Pen borda = new(Color.FromArgb(200, TemaArcano.Roxo), 1.5f);
        g.DrawRectangle(borda, trilho);
    }
}

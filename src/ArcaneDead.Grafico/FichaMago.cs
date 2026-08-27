using ArcaneDead.Entidades;

namespace ArcaneDead.Grafico;

internal sealed class FichaMago : Control
{
    private Mago? _mago;

    public FichaMago()
    {
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = Color.Transparent;
        Margin = new Padding(5, 8, 5, 2);
    }

    public Mago? Mago
    {
        get => _mago;
        set
        {
            _mago = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Mago is null || Width < 100 || Height < 80)
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Color elemental = CartaoMago.CorElemental(Mago);
        using Brush fundo = new SolidBrush(Color.FromArgb(205, 13, 8, 24));
        using Pen borda = new(Color.FromArgb(160, elemental), 1.5f);
        Rectangle painel = ClientRectangle;
        painel.Width -= 1;
        painel.Height -= 1;
        g.FillRectangle(fundo, painel);
        g.DrawRectangle(borda, painel);

        using Font titulo = new("Georgia", 10.5f, FontStyle.Bold);
        using Font pequeno = new("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using Font normal = new("Segoe UI", 8.2f);
        using Brush texto = new SolidBrush(TemaArcano.Texto);
        using Brush cor = new SolidBrush(elemental);
        g.DrawString("FICHA ARCANA", titulo, texto, 13, 9);
        using StringFormat direita = new() { Alignment = StringAlignment.Far };
        g.DrawString(
            Mago.Elemento.ToString().ToUpperInvariant(),
            pequeno,
            cor,
            new RectangleF(12, 12, Width - 25, 18),
            direita);

        int larguraUtil = Width - 26;
        DesenharBarra(g, 13, 36, larguraUtil, "VIDA", Mago.VidaMaxima, 150, TemaArcano.Vermelho);
        DesenharBarra(g, 13, 57, larguraUtil, "MANA", Mago.ManaMaxima, 150, TemaArcano.Ciano);

        int topoAtributos = 84;
        int espaco = 6;
        int larguraAtributo = (larguraUtil - (espaco * 2)) / 3;
        DesenharAtributo(g, 13, topoAtributos, larguraAtributo, "FORÇA", Mago.Forca, Color.FromArgb(244, 135, 66));
        DesenharAtributo(g, 13 + larguraAtributo + espaco, topoAtributos, larguraAtributo, "DEFESA", Mago.Defesa, Color.FromArgb(139, 163, 198));
        DesenharAtributo(g, 13 + ((larguraAtributo + espaco) * 2), topoAtributos, larguraAtributo, "VELOC.", Mago.Velocidade, TemaArcano.Verde);

        int topoHabilidades = topoAtributos + 39;
        g.DrawString("HABILIDADES", pequeno, cor, 14, topoHabilidades);
        int y = topoHabilidades + 18;
        foreach (Habilidade habilidade in Mago.Habilidades.Take(2))
        {
            using Brush linha = new SolidBrush(Color.FromArgb(150, 28, 18, 39));
            g.FillRectangle(linha, 13, y, larguraUtil, 25);
            g.DrawString($"◇ {habilidade.Nome}", normal, texto, 20, y + 5);
            string valores = $"{habilidade.DanoBase} DMG  •  {habilidade.CustoMana} MP";
            g.DrawString(valores, pequeno, cor, new RectangleF(15, y + 6, larguraUtil - 10, 16), direita);
            y += 29;
        }
    }

    private static void DesenharBarra(
        Graphics g,
        int x,
        int y,
        int largura,
        string nome,
        int valor,
        int maximo,
        Color cor)
    {
        int larguraRotulo = 44;
        Rectangle trilho = new(x + larguraRotulo, y + 3, largura - larguraRotulo, 12);
        float proporcao = Math.Clamp(valor / (float)maximo, 0.08f, 1f);
        using Font fonte = new("Segoe UI Semibold", 7.2f, FontStyle.Bold);
        using Brush texto = new SolidBrush(Color.White);
        using Brush fundo = new SolidBrush(Color.FromArgb(215, 30, 20, 42));
        using Brush preenchimento = new SolidBrush(cor);
        g.DrawString(nome, fonte, texto, x, y + 1);
        g.FillRectangle(fundo, trilho);
        g.FillRectangle(preenchimento, trilho.X, trilho.Y, (int)(trilho.Width * proporcao), trilho.Height);
        using StringFormat direita = new() { Alignment = StringAlignment.Far };
        g.DrawString(valor.ToString(), fonte, texto, new RectangleF(x, y, largura - 4, 17), direita);
    }

    private static void DesenharAtributo(Graphics g, int x, int y, int largura, string nome, int valor, Color cor)
    {
        Rectangle area = new(x, y, largura, 31);
        using Brush fundo = new SolidBrush(Color.FromArgb(180, 28, 18, 39));
        using Pen borda = new(Color.FromArgb(140, cor), 1f);
        using Font nomeFonte = new("Segoe UI", 6.8f, FontStyle.Bold);
        using Font valorFonte = new("Segoe UI Semibold", 10f, FontStyle.Bold);
        using Brush texto = new SolidBrush(Color.White);
        using Brush destaque = new SolidBrush(cor);
        using StringFormat centro = new() { Alignment = StringAlignment.Center };
        g.FillRectangle(fundo, area);
        g.DrawRectangle(borda, area);
        g.DrawString(nome, nomeFonte, destaque, new RectangleF(x, y + 2, largura, 10), centro);
        g.DrawString(valor.ToString(), valorFonte, texto, new RectangleF(x, y + 12, largura, 17), centro);
    }
}

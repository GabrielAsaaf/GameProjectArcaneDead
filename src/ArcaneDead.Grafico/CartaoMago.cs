using ArcaneDead.Entidades;

namespace ArcaneDead.Grafico;

internal sealed class CartaoMago : Control
{
    private bool _selecionado;
    private bool _sobre;

    public CartaoMago(Mago mago, Image retrato)
    {
        Mago = mago;
        Retrato = retrato;
        Cursor = Cursors.Hand;
        Margin = new Padding(5);
        MinimumSize = new Size(250, 112);
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
    }

    public Mago Mago { get; }
    public Image Retrato { get; }
    public bool Selecionado
    {
        get => _selecionado;
        set
        {
            _selecionado = value;
            Invalidate();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _sobre = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _sobre = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        DesenharPreenchendo(g, Retrato, ClientRectangle);

        int inicioSombra = Math.Max(115, (int)(Width * 0.34f));
        Rectangle areaSombra = new(inicioSombra, 0, Width - inicioSombra, Height);
        using System.Drawing.Drawing2D.LinearGradientBrush sombra = new(
            areaSombra,
            Color.FromArgb(40, 5, 3, 11),
            Color.FromArgb(246, 7, 4, 15),
            0f);
        g.FillRectangle(sombra, areaSombra);
        using Brush vinheta = new SolidBrush(Color.FromArgb(_sobre ? 18 : 42, 8, 4, 15));
        g.FillRectangle(vinheta, ClientRectangle);

        Color elemental = CorElemental(Mago);
        int textoX = Math.Max(150, (int)(Width * 0.45f));
        using Font nome = new("Georgia", 13f, FontStyle.Bold);
        using Font elemento = new("Segoe UI Semibold", 8.8f, FontStyle.Bold);
        using Font estilo = new("Segoe UI", 8.5f);
        using Brush texto = new SolidBrush(Color.White);
        using Brush corElemento = new SolidBrush(elemental);
        g.DrawString(Mago.Nome.ToUpperInvariant(), nome, texto, textoX, 15);
        g.DrawString($"◆ {Mago.Elemento.ToString().ToUpperInvariant()}", elemento, corElemento, textoX + 1, 43);

        RectangleF estiloArea = new(textoX, 64, Math.Max(40, Width - textoX - 16), Math.Max(18, Height - 68));
        using StringFormat quebra = new() { Trimming = StringTrimming.EllipsisWord };
        g.DrawString(Mago.Estilo, estilo, texto, estiloArea, quebra);

        DesenharSelo(g, Width - 92, 12, "VIDA", Mago.VidaMaxima.ToString(), TemaArcano.Vermelho);
        DesenharSelo(g, Width - 47, 12, "MANA", Mago.ManaMaxima.ToString(), TemaArcano.Ciano);

        using Pen borda = new(
            Selecionado ? TemaArcano.Ouro : Color.FromArgb(_sobre ? 220 : 145, elemental),
            Selecionado ? 4f : (_sobre ? 2.5f : 1.5f));
        Rectangle limite = ClientRectangle;
        limite.Width -= 1;
        limite.Height -= 1;
        g.DrawRectangle(borda, limite);

        if (Selecionado)
        {
            using Brush ouro = new SolidBrush(TemaArcano.Ouro);
            PointF[] marca =
            [
                new(15, Height / 2f),
                new(25, (Height / 2f) - 10),
                new(35, Height / 2f),
                new(25, (Height / 2f) + 10)
            ];
            g.FillPolygon(ouro, marca);
        }
    }

    public static Color CorElemental(Mago mago)
    {
        return mago.Elemento.ToString() switch
        {
            "Fogo" => Color.FromArgb(255, 105, 45),
            "Gelo" => Color.FromArgb(75, 205, 255),
            _ => Color.FromArgb(151, 230, 79)
        };
    }

    private static void DesenharSelo(Graphics g, int x, int y, string rotulo, string valor, Color cor)
    {
        Rectangle area = new(x, y, 40, 35);
        using Brush fundo = new SolidBrush(Color.FromArgb(205, 10, 7, 18));
        using Pen borda = new(Color.FromArgb(190, cor), 1f);
        using Font fonteRotulo = new("Segoe UI", 5.8f, FontStyle.Bold);
        using Font fonteValor = new("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        using Brush texto = new SolidBrush(Color.White);
        using Brush destaque = new SolidBrush(cor);
        using StringFormat centro = new() { Alignment = StringAlignment.Center };
        g.FillRectangle(fundo, area);
        g.DrawRectangle(borda, area);
        g.DrawString(rotulo, fonteRotulo, destaque, new RectangleF(x, y + 2, 40, 10), centro);
        g.DrawString(valor, fonteValor, texto, new RectangleF(x, y + 13, 40, 17), centro);
    }

    private static void DesenharPreenchendo(Graphics desenho, Image imagem, Rectangle destino)
    {
        float escala = Math.Max(destino.Width / (float)imagem.Width, destino.Height / (float)imagem.Height);
        float larguraFonte = destino.Width / escala;
        float alturaFonte = destino.Height / escala;
        RectangleF fonte = new(
            (imagem.Width - larguraFonte) / 2f,
            (imagem.Height - alturaFonte) / 2f,
            larguraFonte,
            alturaFonte);
        desenho.DrawImage(imagem, destino, fonte, GraphicsUnit.Pixel);
    }
}

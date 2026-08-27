namespace ArcaneDead.Grafico;

internal sealed class CartaoMapa : Control
{
    private bool _selecionado;

    public CartaoMapa()
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        Cursor = Cursors.Hand;
        Margin = new Padding(5);
        MinimumSize = new Size(220, 105);
    }

    public Image? Imagem { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string Subtitulo { get; init; } = string.Empty;
    public bool Selecionado
    {
        get => _selecionado;
        set
        {
            _selecionado = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        if (Imagem is not null)
        {
            DesenharPreenchendo(e.Graphics, Imagem, ClientRectangle);
        }

        int faixa = Math.Min(58, Math.Max(44, Height / 3));
        using Brush sombra = new SolidBrush(Color.FromArgb(218, 4, 2, 10));
        e.Graphics.FillRectangle(sombra, 0, Height - faixa, Width, faixa);
        using Font titulo = new("Georgia", 11.5f, FontStyle.Bold);
        using Font subtitulo = new("Segoe UI", 8.5f);
        using Brush texto = new SolidBrush(Color.White);
        using Brush apoio = new SolidBrush(TemaArcano.RoxoClaro);
        e.Graphics.DrawString(Titulo, titulo, texto, 12, Height - faixa + 7);
        e.Graphics.DrawString(Subtitulo, subtitulo, apoio, 13, Height - 22);
        using Pen borda = new(Selecionado ? TemaArcano.Ouro : Color.FromArgb(175, TemaArcano.Roxo), Selecionado ? 4f : 2f);
        Rectangle area = ClientRectangle;
        area.Width -= 1;
        area.Height -= 1;
        e.Graphics.DrawRectangle(borda, area);
        if (Selecionado)
        {
            using Font selo = new("Segoe UI Symbol", 14f, FontStyle.Bold);
            using Brush destaque = new SolidBrush(TemaArcano.Ouro);
            e.Graphics.DrawString("◆", selo, destaque, Width - 34, 8);
        }
    }

    private static void DesenharPreenchendo(Graphics desenho, Image imagem, Rectangle destino)
    {
        float escala = Math.Max(
            destino.Width / (float)imagem.Width,
            destino.Height / (float)imagem.Height);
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

using System.Runtime.InteropServices;

namespace ArcaneDead.Grafico;

/// <summary>
/// Formulário base do protótipo gráfico; aplica tema, imagem de fundo, desenho em
/// buffer duplo e alternância de tela cheia compartilhados por todas as telas.
/// </summary>
internal abstract class TelaBase : Form
{
    private bool _telaCheia;
    private bool _f11Pressionada;
    private IntPtr _estiloAnterior;
    private Rectangle _limitesAnteriores;
    private FormWindowState _estadoAnterior;
    private Image? _fundoAtual;

    protected TelaBase(CatalogoImagens imagens)
    {
        Imagens = imagens;
        Text = "Arcane Dead";
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = TemaArcano.Fundo;
        ForeColor = TemaArcano.Texto;
        Font = new Font("Segoe UI", 10.5f);
        MinimumSize = new Size(1180, 720);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        KeyPreview = true;
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        Icon = SystemIcons.Shield;
        KeyDown += AoPressionarTeclaGlobal;
        KeyUp += AoSoltarTeclaGlobal;
        Shown += (_, _) => ExibirAvisos();
    }

    protected CatalogoImagens Imagens { get; }

    protected void AplicarFundo(Image imagem)
    {
        _fundoAtual = imagem;
        Invalidate(true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (_fundoAtual is null)
        {
            base.OnPaintBackground(e);
            return;
        }

        e.Graphics.Clear(TemaArcano.Fundo);
        e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        e.Graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
        DesenharPreenchendo(e.Graphics, _fundoAtual, ClientRectangle);
    }

    private void AoPressionarTeclaGlobal(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.F11 || _f11Pressionada)
        {
            return;
        }

        _f11Pressionada = true;
        AlternarTelaCheiaSemPiscar();
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void AoSoltarTeclaGlobal(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F11)
        {
            _f11Pressionada = false;
        }
    }

    private void AlternarTelaCheiaSemPiscar()
    {
        IntPtr janela = Handle;
        NativeMethods.DefinirRedesenho(janela, false);
        SuspendLayout();

        try
        {
            if (!_telaCheia)
            {
                Screen monitor = Screen.FromHandle(janela);
                _estadoAnterior = WindowState;
                _limitesAnteriores = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                _estiloAnterior = NativeMethods.ObterEstilo(janela);

                WindowState = FormWindowState.Normal;
                NativeMethods.DefinirEstilo(
                    janela,
                    _estiloAnterior.ToInt64() & ~NativeMethods.EstilosDeMoldura);
                NativeMethods.Posicionar(janela, monitor.Bounds);
            }
            else
            {
                WindowState = FormWindowState.Normal;
                NativeMethods.DefinirEstilo(janela, _estiloAnterior.ToInt64());
                NativeMethods.Posicionar(janela, _limitesAnteriores);
                WindowState = _estadoAnterior;
            }

            _telaCheia = !_telaCheia;
        }
        finally
        {
            ResumeLayout(true);
            NativeMethods.DefinirRedesenho(Handle, true);
            NativeMethods.RedesenharTudo(Handle);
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

    private void ExibirAvisos()
    {
        IReadOnlyList<string> avisos = Imagens.ConsumirAvisos();
        if (avisos.Count == 0)
        {
            return;
        }

        MessageBox.Show(
            this,
            string.Join(Environment.NewLine, avisos),
            "Arcane Dead — recursos visuais",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private static class NativeMethods
    {
        private const int GwlStyle = -16;
        private const int WmSetRedraw = 0x000B;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpFrameChanged = 0x0020;
        private const uint RdwInvalidate = 0x0001;
        private const uint RdwErase = 0x0004;
        private const uint RdwAllChildren = 0x0080;
        private const uint RdwUpdateNow = 0x0100;
        private const uint RdwFrame = 0x0400;
        private const long WsCaption = 0x00C00000L;
        private const long WsThickFrame = 0x00040000L;
        private const long WsMinimizeBox = 0x00020000L;
        private const long WsMaximizeBox = 0x00010000L;
        private const long WsSystemMenu = 0x00080000L;

        public const long EstilosDeMoldura =
            WsCaption | WsThickFrame | WsMinimizeBox | WsMaximizeBox | WsSystemMenu;

        public static IntPtr ObterEstilo(IntPtr janela)
        {
            return IntPtr.Size == 8
                ? GetWindowLongPtr64(janela, GwlStyle)
                : new IntPtr(GetWindowLong32(janela, GwlStyle));
        }

        public static void DefinirEstilo(IntPtr janela, long estilo)
        {
            if (IntPtr.Size == 8)
            {
                SetWindowLongPtr64(janela, GwlStyle, new IntPtr(estilo));
            }
            else
            {
                SetWindowLong32(janela, GwlStyle, unchecked((int)estilo));
            }
        }

        public static void Posicionar(IntPtr janela, Rectangle area)
        {
            SetWindowPos(
                janela,
                IntPtr.Zero,
                area.X,
                area.Y,
                area.Width,
                area.Height,
                SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
        }

        public static void DefinirRedesenho(IntPtr janela, bool habilitado)
        {
            SendMessage(
                janela,
                WmSetRedraw,
                habilitado ? new IntPtr(1) : IntPtr.Zero,
                IntPtr.Zero);
        }

        public static void RedesenharTudo(IntPtr janela)
        {
            RedrawWindow(
                janela,
                IntPtr.Zero,
                IntPtr.Zero,
                RdwInvalidate | RdwErase | RdwAllChildren | RdwUpdateNow | RdwFrame);
        }

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr janela, int indice);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr janela, int indice);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr janela, int indice, int novoValor);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr janela, int indice, IntPtr novoValor);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr janela,
            IntPtr inserirDepois,
            int x,
            int y,
            int largura,
            int altura,
            uint opcoes);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(
            IntPtr janela,
            int mensagem,
            IntPtr parametroW,
            IntPtr parametroL);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(
            IntPtr janela,
            IntPtr area,
            IntPtr regiao,
            uint opcoes);
    }
}

using System;
using System.Threading;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Dono do terminal: mede a janela, entrega a tela do tamanho certo e envia o
/// quadro pronto. Nenhuma tela do jogo escreve em <see cref="Console"/> direto —
/// todas desenham em um <see cref="TelaConsole"/> e passam por aqui.
/// </summary>
internal sealed class TerminalArcano
{
    /// <summary>
    /// Menor janela em que o layout completo caibe sem sobreposição. Abaixo disso o
    /// jogo mostra um pedido de redimensionamento em vez de desenhar torto.
    /// </summary>
    public const int LarguraMinima = 100;
    public const int AlturaMinima = 30;

    // Tamanho usado quando a saída é redirecionada (testes, pipe): sem janela para
    // medir, um tamanho fixo mantém a saída estável e comparável.
    private const int LarguraRedirecionada = 118;
    private const int AlturaRedirecionada = 38;

    // Início de toda sequência ANSI. Declarado assim, e não como literal de escape,
    // para o código não depender de o arquivo preservar um byte de controle.
    private const char Escape = (char)27;

    private int _larguraDoUltimoQuadro = -1;
    private int _alturaDoUltimoQuadro = -1;
    private bool _avisoDeEspacoNaTela;

    public TelaConsole CriarTela()
    {
        (int largura, int altura) = MedirJanela();
        return new TelaConsole(largura, altura);
    }

    public void Apresentar(TelaConsole tela)
    {
        if (!EspacoSuficiente())
        {
            ApresentarPedidoDeEspaco();
            return;
        }

        _avisoDeEspacoNaTela = false;
        Console.Write(tela.GerarSaida(!Console.IsOutputRedirected, PrecisaLimpar(tela)));
    }

    public void ReiniciarQuadro()
    {
        _larguraDoUltimoQuadro = -1;
        _alturaDoUltimoQuadro = -1;
    }

    public bool EspacoSuficiente()
    {
        if (Console.IsOutputRedirected)
        {
            return true;
        }

        (int largura, int altura) = MedirJanela();
        return largura >= LarguraMinima && altura >= AlturaMinima;
    }

    public void Transicao(ConsoleColor cor)
    {
        if (Console.IsOutputRedirected || !EspacoSuficiente())
        {
            return;
        }

        TelaConsole referencia = CriarTela();
        const int totalQuadros = 7;

        for (int quadro = 0; quadro < totalQuadros; quadro++)
        {
            Apresentar(DesenharQuadroDaTransicao(referencia, quadro, totalQuadros, cor));
            Pausar(35);
        }
    }

    public static void Pausar(int milissegundos)
    {
        if (!Console.IsOutputRedirected)
        {
            Thread.Sleep(milissegundos);
        }
    }

    private static TelaConsole DesenharQuadroDaTransicao(
        TelaConsole referencia,
        int quadro,
        int totalQuadros,
        ConsoleColor cor)
    {
        TelaConsole tela = new TelaConsole(referencia.Largura, referencia.Altura);
        int alcanceX = tela.Largura * (quadro + 1) / (totalQuadros * 2);
        int alcanceY = tela.Altura * (quadro + 1) / (totalQuadros * 2);
        int centroX = tela.Largura / 2;
        int centroY = tela.Altura / 2;

        for (int y = centroY - alcanceY; y <= centroY + alcanceY; y++)
        {
            for (int x = centroX - alcanceX; x <= centroX + alcanceX; x++)
            {
                bool borda = x == centroX - alcanceX || x == centroX + alcanceX ||
                    y == centroY - alcanceY || y == centroY + alcanceY;
                tela.Caractere(x, y, borda ? '▓' : '░', cor);
            }
        }

        tela.TextoCentralizado(centroY, "✦  A FENDA SE ABRE  ✦", ConsoleColor.White);
        return tela;
    }

    private static (int Largura, int Altura) MedirJanela()
    {
        if (Console.IsOutputRedirected)
        {
            // Sem janela para medir, o tamanho vem das variáveis de ambiente quando
            // definidas. É assim que se conferem os layouts em vários tamanhos sem
            // precisar redimensionar o terminal à mão.
            return (
                LerTamanhoDoAmbiente("ARCANE_DEAD_LARGURA", LarguraRedirecionada),
                LerTamanhoDoAmbiente("ARCANE_DEAD_ALTURA", AlturaRedirecionada));
        }

        // Uma coluna e uma linha de folga: escrever na última coluna faz o terminal
        // quebrar a linha sozinho, o que desalinharia todo o quadro seguinte.
        return (Math.Max(20, Console.WindowWidth - 1), Math.Max(10, Console.WindowHeight));
    }

    private static int LerTamanhoDoAmbiente(string variavel, int padrao)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(variavel), out int valor) && valor > 0
            ? valor
            : padrao;
    }

    /// <summary>
    /// O quadro é enviado com o cursor no topo, sem apagar o que já estava lá: é o
    /// que evita piscar. Só que, quando a janela encolhe, o quadro novo é menor que
    /// o anterior e as sobras continuam visíveis — então aí a limpeza é obrigatória.
    /// </summary>
    private bool PrecisaLimpar(TelaConsole tela)
    {
        bool mudou = tela.Largura != _larguraDoUltimoQuadro ||
            tela.Altura != _alturaDoUltimoQuadro;
        _larguraDoUltimoQuadro = tela.Largura;
        _alturaDoUltimoQuadro = tela.Altura;
        return mudou;
    }

    private void ApresentarPedidoDeEspaco()
    {
        if (_avisoDeEspacoNaTela)
        {
            return;
        }

        _avisoDeEspacoNaTela = true;
        ReiniciarQuadro();
        Console.Write($"{Escape}[2J{Escape}[H{Escape}[0m");
        Console.WriteLine();
        Console.WriteLine("  ✦ ARCANE DEAD");
        Console.WriteLine();
        Console.WriteLine("  A janela do terminal está pequena para a arena.");
        Console.WriteLine($"  Necessário: {LarguraMinima} x {AlturaMinima} caracteres.");
        Console.WriteLine($"  Atual:      {Console.WindowWidth} x {Console.WindowHeight}.");
        Console.WriteLine();
        Console.WriteLine("  Aumente a janela, ou reduza a fonte com Ctrl + tecla de menos.");
        Console.WriteLine("  O jogo volta a desenhar sozinho assim que houver espaço.");
    }
}

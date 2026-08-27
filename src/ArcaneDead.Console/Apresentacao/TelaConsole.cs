using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Back-buffer bidimensional do terminal; recebe caracteres e cores fora da tela
/// e gera um quadro único para reduzir cintilação e desalinhamento.
/// </summary>
/// <remarks>
/// Aceita duas famílias de cor: <see cref="ConsoleColor"/> (16 cores, caminho
/// original, usado por todas as telas que ainda não migraram) e <see cref="CorRgb"/>
/// (24 bits, caminho novo, usado pelas telas retrô). Quando o terminal detectado
/// suporta TrueColor, ambas as famílias são emitidas como sequências RGB; quando
/// não suporta, o caminho RGB cai para a <c>ConsoleColor</c> mais próxima.
/// </remarks>
internal sealed class TelaConsole
{
    /// <summary>
    /// Célula do back-buffer. Carrega <see cref="CorRgb"/> opcional: quando ausente,
    /// a renderização usa <see cref="Cor"/>/<see cref="Fundo"/> (16 cores); quando
    /// presente e o terminal suporta TrueColor, ignora os dois e emite RGB direto.
    /// </summary>
    private readonly record struct Celula(
        char Caractere,
        ConsoleColor Cor,
        ConsoleColor? Fundo,
        CorRgb? CorRgb,
        CorRgb? FundoRgb);

    private readonly Celula[,] _celulas;

    public int Largura { get; }

    public int Altura { get; }

    public TelaConsole(int largura, int altura)
    {
        Largura = Math.Max(40, largura);
        Altura = Math.Max(20, altura);
        _celulas = new Celula[Altura, Largura];
        Limpar();
    }

    public void Limpar(char caractere = ' ', ConsoleColor cor = ConsoleColor.Gray, ConsoleColor? fundo = null)
    {
        Celula celula = new Celula(caractere, cor, fundo, null, null);
        for (int y = 0; y < Altura; y++)
        {
            for (int x = 0; x < Largura; x++)
            {
                _celulas[y, x] = celula;
            }
        }
    }

    /// <summary>Limpa a tela com uma cor RGB de fundo, útil para gradientes.</summary>
    public void Limpar(CorRgb fundo)
    {
        Celula celula = new Celula(' ', fundo.ParaConsoleColor(), fundo.ParaConsoleColor(), null, fundo);
        for (int y = 0; y < Altura; y++)
        {
            for (int x = 0; x < Largura; x++)
            {
                _celulas[y, x] = celula;
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  API ConsoleColor (caminho original, mantido intacto)
    // ─────────────────────────────────────────────────────────────────────────────

    public void Caractere(int x, int y, char caractere, ConsoleColor cor = ConsoleColor.Gray, ConsoleColor? fundo = null)
    {
        if (x >= 0 && x < Largura && y >= 0 && y < Altura)
        {
            _celulas[y, x] = new Celula(caractere, cor, fundo, null, null);
        }
    }

    public void Texto(int x, int y, string texto, ConsoleColor cor = ConsoleColor.Gray, ConsoleColor? fundo = null, int larguraMaxima = int.MaxValue)
    {
        int limite = Math.Min(texto.Length, Math.Max(0, larguraMaxima));
        for (int indice = 0; indice < limite; indice++)
        {
            Caractere(x + indice, y, texto[indice], cor, fundo);
        }
    }

    public void TextoCentralizado(int y, string texto, ConsoleColor cor = ConsoleColor.Gray, ConsoleColor? fundo = null)
    {
        string textoVisivel = texto[..Math.Min(texto.Length, Largura)];
        Texto(Math.Max(0, (Largura - textoVisivel.Length) / 2), y, textoVisivel, cor, fundo);
    }

    public void TextoCentralizadoEm(int x, int y, int largura, string texto, ConsoleColor cor = ConsoleColor.Gray, ConsoleColor? fundo = null)
    {
        int larguraUtil = Math.Max(0, largura);
        string textoVisivel = texto[..Math.Min(texto.Length, larguraUtil)];
        int inicio = x + Math.Max(0, (larguraUtil - textoVisivel.Length) / 2);
        Texto(inicio, y, textoVisivel, cor, fundo, larguraUtil);
    }

    public void TextoQuebrado(int x, int y, int largura, string texto, ConsoleColor cor, int maximoLinhas = int.MaxValue)
    {
        string[] palavras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        StringBuilder linha = new StringBuilder();
        int linhaAtual = 0;
        string[] array = palavras;
        foreach (string palavra in array)
        {
            if (linha.Length > 0 && linha.Length + palavra.Length + 1 > largura)
            {
                Texto(x, y + linhaAtual, linha.ToString(), cor, null, largura);
                linha.Clear();
                linhaAtual++;
                if (linhaAtual >= maximoLinhas)
                {
                    return;
                }
            }
            if (linha.Length > 0)
            {
                linha.Append(' ');
            }
            linha.Append((palavra.Length > largura) ? palavra.Substring(0, largura) : palavra);
        }
        if (linha.Length > 0 && linhaAtual < maximoLinhas)
        {
            Texto(x, y + linhaAtual, linha.ToString(), cor, null, largura);
        }
    }

    public void Preencher(int x, int y, int largura, int altura, char caractere, ConsoleColor cor, ConsoleColor? fundo = null)
    {
        for (int linha = 0; linha < altura; linha++)
        {
            for (int coluna = 0; coluna < largura; coluna++)
            {
                Caractere(x + coluna, y + linha, caractere, cor, fundo);
            }
        }
    }

    public void Caixa(int x, int y, int largura, int altura, ConsoleColor cor, string titulo = "", ConsoleColor? fundo = null)
    {
        if (largura >= 2 && altura >= 2)
        {
            Caractere(x, y, '╔', cor, fundo);
            Caractere(x + largura - 1, y, '╗', cor, fundo);
            Caractere(x, y + altura - 1, '╚', cor, fundo);
            Caractere(x + largura - 1, y + altura - 1, '╝', cor, fundo);
            for (int coluna = 1; coluna < largura - 1; coluna++)
            {
                Caractere(x + coluna, y, '═', cor, fundo);
                Caractere(x + coluna, y + altura - 1, '═', cor, fundo);
            }
            for (int linha = 1; linha < altura - 1; linha++)
            {
                Caractere(x, y + linha, '║', cor, fundo);
                Caractere(x + largura - 1, y + linha, '║', cor, fundo);
            }
            if (titulo.Length > 0 && largura > 6)
            {
                string rotulo = "[ " + titulo + " ]";
                Texto(x + 2, y, rotulo, cor, fundo, largura - 4);
            }
        }
    }

    public void LinhaHorizontal(int x, int y, int largura, char caractere, ConsoleColor cor)
    {
        for (int coluna = 0; coluna < largura; coluna++)
        {
            Caractere(x + coluna, y, caractere, cor);
        }
    }

    public void Arte(int x, int y, IReadOnlyList<string> linhas, ConsoleColor cor, int larguraMaxima = int.MaxValue)
    {
        for (int indice = 0; indice < linhas.Count; indice++)
        {
            Texto(x, y + indice, linhas[indice], cor, null, larguraMaxima);
        }
    }

    public void ArteCentralizadaEm(int x, int y, int largura, IReadOnlyList<string> linhas, ConsoleColor cor)
    {
        int maiorLinha = ((linhas.Count != 0) ? linhas.Max((string linha) => linha.Length) : 0);
        Arte(x + Math.Max(0, (largura - maiorLinha) / 2), y, linhas, cor, largura);
    }

    public void Barra(int x, int y, int largura, int valor, int maximo, ConsoleColor cor, string rotulo)
    {
        int larguraBarra = Math.Max(3, largura - rotulo.Length - 9);
        int preenchido = ((maximo > 0) ? ((int)Math.Round(Math.Clamp((double)valor / (double)maximo, 0.0, 1.0) * (double)larguraBarra)) : 0);
        string barra = rotulo + " [" + new string('█', preenchido) + new string('░', larguraBarra - preenchido) + $"] {valor,3}";
        Texto(x, y, barra, cor, null, largura);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  API CorRgb (caminho novo — TrueColor 24-bit)
    // ─────────────────────────────────────────────────────────────────────────────
    //
    //  Tudo que existe em ConsoleColor tem um par RGB. Quando o terminal detectado
    //  suporta TrueColor, a saída usa \u001b[38;2;R;G;Bm; quando não suporta, cai
    //  para a ConsoleColor mais próxima via ParaConsoleColor(). Em ambos os casos o
    //  quadro final é o mesmo — só muda a riqueza de cor.

    public void Caractere(int x, int y, char caractere, CorRgb cor, CorRgb? fundo = null)
    {
        if (x >= 0 && x < Largura && y >= 0 && y < Altura)
        {
            _celulas[y, x] = new Celula(caractere, cor.ParaConsoleColor(), fundo?.ParaConsoleColor(), cor, fundo);
        }
    }

    public void Texto(int x, int y, string texto, CorRgb cor, CorRgb? fundo = null, int larguraMaxima = int.MaxValue)
    {
        int limite = Math.Min(texto.Length, Math.Max(0, larguraMaxima));
        for (int indice = 0; indice < limite; indice++)
        {
            Caractere(x + indice, y, texto[indice], cor, fundo);
        }
    }

    public void TextoCentralizado(int y, string texto, CorRgb cor, CorRgb? fundo = null)
    {
        string textoVisivel = texto[..Math.Min(texto.Length, Largura)];
        Texto(Math.Max(0, (Largura - textoVisivel.Length) / 2), y, textoVisivel, cor, fundo);
    }

    public void TextoCentralizadoEm(int x, int y, int largura, string texto, CorRgb cor, CorRgb? fundo = null)
    {
        int larguraUtil = Math.Max(0, largura);
        string textoVisivel = texto[..Math.Min(texto.Length, larguraUtil)];
        int inicio = x + Math.Max(0, (larguraUtil - textoVisivel.Length) / 2);
        Texto(inicio, y, textoVisivel, cor, fundo, larguraUtil);
    }

    public void TextoQuebrado(int x, int y, int largura, string texto, CorRgb cor, CorRgb? fundo, int maximoLinhas = int.MaxValue)
    {
        string[] palavras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        StringBuilder linha = new StringBuilder();
        int linhaAtual = 0;
        foreach (string palavra in palavras)
        {
            if (linha.Length > 0 && linha.Length + palavra.Length + 1 > largura)
            {
                Texto(x, y + linhaAtual, linha.ToString(), cor, fundo, largura);
                linha.Clear();
                linhaAtual++;
                if (linhaAtual >= maximoLinhas)
                {
                    return;
                }
            }
            if (linha.Length > 0)
            {
                linha.Append(' ');
            }
            linha.Append((palavra.Length > largura) ? palavra.Substring(0, largura) : palavra);
        }
        if (linha.Length > 0 && linhaAtual < maximoLinhas)
        {
            Texto(x, y + linhaAtual, linha.ToString(), cor, fundo, largura);
        }
    }

    public void TextoQuebrado(int x, int y, int largura, string texto, CorRgb cor, int maximoLinhas = int.MaxValue)
    {
        TextoQuebrado(x, y, largura, texto, cor, null, maximoLinhas);
    }

    public void Preencher(int x, int y, int largura, int altura, char caractere, CorRgb cor, CorRgb? fundo = null)
    {
        for (int linha = 0; linha < altura; linha++)
        {
            for (int coluna = 0; coluna < largura; coluna++)
            {
                Caractere(x + coluna, y + linha, caractere, cor, fundo);
            }
        }
    }

    /// <summary>
    /// Caixa com cantos duplos (estilo antigo). Em terminais TrueColor a cor é RGB;
    /// em cmd.exe legado cai para a ConsoleColor mais próxima.
    /// </summary>
    public void Caixa(int x, int y, int largura, int altura, CorRgb cor, string titulo = "", CorRgb? fundo = null)
    {
        if (largura >= 2 && altura >= 2)
        {
            Caractere(x, y, '╔', cor, fundo);
            Caractere(x + largura - 1, y, '╗', cor, fundo);
            Caractere(x, y + altura - 1, '╚', cor, fundo);
            Caractere(x + largura - 1, y + altura - 1, '╝', cor, fundo);
            for (int coluna = 1; coluna < largura - 1; coluna++)
            {
                Caractere(x + coluna, y, '═', cor, fundo);
                Caractere(x + coluna, y + altura - 1, '═', cor, fundo);
            }
            for (int linha = 1; linha < altura - 1; linha++)
            {
                Caractere(x, y + linha, '║', cor, fundo);
                Caractere(x + largura - 1, y + linha, '║', cor, fundo);
            }
            if (titulo.Length > 0 && largura > 6)
            {
                string rotulo = "[ " + titulo + " ]";
                Texto(x + 2, y, rotulo, cor, fundo, largura - 4);
            }
        }
    }

    /// <summary>
    /// Caixa com cantos simples (estilo fino/contemporâneo). Cantos ┌┐└┘ e bordas ─│.
    /// </summary>
    public void CaixaSimples(int x, int y, int largura, int altura, CorRgb cor, string titulo = "", CorRgb? fundo = null)
    {
        if (largura >= 2 && altura >= 2)
        {
            Caractere(x, y, '┌', cor, fundo);
            Caractere(x + largura - 1, y, '┐', cor, fundo);
            Caractere(x, y + altura - 1, '└', cor, fundo);
            Caractere(x + largura - 1, y + altura - 1, '┘', cor, fundo);
            for (int coluna = 1; coluna < largura - 1; coluna++)
            {
                Caractere(x + coluna, y, '─', cor, fundo);
                Caractere(x + coluna, y + altura - 1, '─', cor, fundo);
            }
            for (int linha = 1; linha < altura - 1; linha++)
            {
                Caractere(x, y + linha, '│', cor, fundo);
                Caractere(x + largura - 1, y + linha, '│', cor, fundo);
            }
            if (titulo.Length > 0 && largura > 6)
            {
                string rotulo = " " + titulo + " ";
                Texto(x + 2, y, rotulo, cor, fundo, largura - 4);
            }
        }
    }

    public void LinhaHorizontal(int x, int y, int largura, char caractere, CorRgb cor)
    {
        for (int coluna = 0; coluna < largura; coluna++)
        {
            Caractere(x + coluna, y, caractere, cor);
        }
    }

    public void LinhaVertical(int x, int y, int altura, char caractere, CorRgb cor)
    {
        for (int linha = 0; linha < altura; linha++)
        {
            Caractere(x, y + linha, caractere, cor);
        }
    }

    public void Arte(int x, int y, IReadOnlyList<string> linhas, CorRgb cor, int larguraMaxima = int.MaxValue)
    {
        for (int indice = 0; indice < linhas.Count; indice++)
        {
            Texto(x, y + indice, linhas[indice], cor, null, larguraMaxima);
        }
    }

    /// <summary>
    /// Versão de <see cref="Arte(int, int, IReadOnlyList{string}, CorRgb, int)"/> que
    /// preserva o fundo. Sem isso, cada caractere da arte substitui o fundo da célula
    /// por preto, apagando o gradiente ou a textura que estiver por baixo.
    /// </summary>
    public void Arte(int x, int y, IReadOnlyList<string> linhas, CorRgb cor, CorRgb? fundo, int larguraMaxima = int.MaxValue)
    {
        for (int indice = 0; indice < linhas.Count; indice++)
        {
            Texto(x, y + indice, linhas[indice], cor, fundo, larguraMaxima);
        }
    }

    public void ArteCentralizadaEm(int x, int y, int largura, IReadOnlyList<string> linhas, CorRgb cor)
    {
        int maiorLinha = ((linhas.Count != 0) ? linhas.Max((string linha) => linha.Length) : 0);
        Arte(x + Math.Max(0, (largura - maiorLinha) / 2), y, linhas, cor, largura);
    }

    /// <summary>
    /// Barra de progresso com gradiente RGB: começa em <paramref name="corInicio"/> e
    /// termina em <paramref name="corFim"/>. Em cmd.exe legado cai para a cor inicial.
    /// </summary>
    /// <param name="fundo">
    /// Cor de fundo da barra. Sem isso, cada caractere (preenchido ou vazio) apagaria
    /// o fundo da tela por baixo, criando um "buraco" no gradiente.
    /// </param>
    public void Barra(int x, int y, int largura, int valor, int maximo, CorRgb corInicio, CorRgb corFim, string rotulo, CorRgb? fundo = null)
    {
        int larguraBarra = Math.Max(3, largura - rotulo.Length - 9);
        int preenchido = ((maximo > 0) ? ((int)Math.Round(Math.Clamp((double)valor / (double)maximo, 0.0, 1.0) * (double)larguraBarra)) : 0);

        // Prefixo "RITUAL [" na cor inicial. Total de chars: rotulo.Length + 2.
        string prefixo = rotulo + " [";
        Texto(x, y, prefixo, corInicio, fundo, largura);

        // Faixa da barra: do caractere após '[' até o caractere antes de ']'.
        int xBarra = x + prefixo.Length;
        for (int i = 0; i < larguraBarra; i++)
        {
            if (i < preenchido)
            {
                double t = larguraBarra <= 1 ? 0 : (double)i / (larguraBarra - 1);
                CorRgb cor = CorRgb.Mistura(corInicio, corFim, t);
                Caractere(xBarra + i, y, '█', cor, fundo);
            }
            else
            {
                Caractere(xBarra + i, y, '░', corInicio.Escurecer(0.6), fundo);
            }
        }

        // Sufixo "] 56" — 5 caracteres no total.
        Texto(xBarra + larguraBarra, y, $"] {valor,3}", corInicio, fundo, 5);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Geração de saída ANSI / texto puro
    // ─────────────────────────────────────────────────────────────────────────────

    public string GerarSaida(bool usarAnsi, bool limparAntes)
    {
        Capacidades capacidades = CapacidadesTerminal.Atual;
        bool usarTrueColor = usarAnsi && capacidades == Capacidades.TrueColor;
        bool usar16Cores = usarAnsi && capacidades != Capacidades.Ascii;

        StringBuilder saida = new StringBuilder(Largura * Altura * 2);
        if (usarAnsi)
        {
            saida.Append(limparAntes ? "\u001b[2J\u001b[H" : "\u001b[H");
        }

        CorRgb corAtualRgb = default;
        CorRgb? fundoAtualRgb = null;
        bool corRgbInicializada = false;
        ConsoleColor? corAtual = null;
        ConsoleColor? fundoAtual = null;

        for (int y = 0; y < Altura; y++)
        {
            for (int x = 0; x < Largura; x++)
            {
                Celula celula = _celulas[y, x];

                if (usarTrueColor)
                {
                    CorRgb corFinal = celula.CorRgb ?? CorRgb.DeConsoleColor(celula.Cor);
                    CorRgb? fundoFinal = celula.FundoRgb ?? (celula.Fundo.HasValue ? CorRgb.DeConsoleColor(celula.Fundo.Value) : null);

                    bool corMudou = !corRgbInicializada || corFinal != corAtualRgb;
                    bool fundoMudou = fundoFinal != fundoAtualRgb;
                    if (corMudou || fundoMudou)
                    {
                        saida.Append(corFinal.CodigoAnsiFrente());
                        saida.Append(fundoFinal?.CodigoAnsiFundo() ?? "\u001b[49m");
                        corAtualRgb = corFinal;
                        fundoAtualRgb = fundoFinal;
                        corRgbInicializada = true;
                    }
                }
                else if (usar16Cores)
                {
                    if (corAtual != celula.Cor || fundoAtual != celula.Fundo)
                    {
                        saida.Append(CodigoAnsi(celula.Cor, celula.Fundo));
                        corAtual = celula.Cor;
                        fundoAtual = celula.Fundo;
                    }
                }

                saida.Append(celula.Caractere);
            }
            if (y < Altura - 1)
            {
                saida.Append('\n');
            }
        }
        if (usarAnsi)
        {
            saida.Append("\u001b[0m");
        }
        if (!usarAnsi)
        {
            // Sem ANSI não há reposicionamento de cursor, então sem esta quebra a
            // última linha de um quadro colaria na primeira do quadro seguinte.
            saida.Append('\n');
        }

        return saida.ToString();
    }

    private static string CodigoAnsi(ConsoleColor cor, ConsoleColor? fundo)
    {
        int num = cor switch
        {
            ConsoleColor.Black => 30,
            ConsoleColor.DarkRed => 31,
            ConsoleColor.DarkGreen => 32,
            ConsoleColor.DarkYellow => 33,
            ConsoleColor.DarkBlue => 34,
            ConsoleColor.DarkMagenta => 35,
            ConsoleColor.DarkCyan => 36,
            ConsoleColor.Gray => 37,
            ConsoleColor.DarkGray => 90,
            ConsoleColor.Red => 91,
            ConsoleColor.Green => 92,
            ConsoleColor.Yellow => 93,
            ConsoleColor.Blue => 94,
            ConsoleColor.Magenta => 95,
            ConsoleColor.Cyan => 96,
            _ => 97,
        };
        int frente = num;
        int traseira = ((!fundo.HasValue) ? 49 : CodigoFundo(fundo.Value));
        return $"\u001b[{frente};{traseira}m";
    }

    private static int CodigoFundo(ConsoleColor fundo)
    {
        int result = fundo switch
        {
            ConsoleColor.Black => 40,
            ConsoleColor.DarkRed => 41,
            ConsoleColor.DarkGreen => 42,
            ConsoleColor.DarkYellow => 43,
            ConsoleColor.DarkBlue => 44,
            ConsoleColor.DarkMagenta => 45,
            ConsoleColor.DarkCyan => 46,
            ConsoleColor.Gray => 47,
            ConsoleColor.DarkGray => 100,
            ConsoleColor.Red => 101,
            ConsoleColor.Green => 102,
            ConsoleColor.Yellow => 103,
            ConsoleColor.Blue => 104,
            ConsoleColor.Magenta => 105,
            ConsoleColor.Cyan => 106,
            _ => 107,
        };
        return result;
    }
}

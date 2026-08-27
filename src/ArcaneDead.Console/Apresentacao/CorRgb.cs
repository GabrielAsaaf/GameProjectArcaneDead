using System;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Cor RGB de 24 bits. Vive na apresentação porque o domínio não sabe (nem precisa
/// saber) que o terminal agora consegue pintar com 16 milhões de cores em vez de 16.
/// </summary>
/// <remarks>
/// Em terminais modernos (Windows Terminal, terminais Linux com COLORTERM=truecolor)
/// emitimos <c>\u001b[38;2;R;G;Bm</c> para frente e <c>\u001b[48;2;R;G;Bm</c> para
/// fundo. Em cmd.exe legado o <see cref="CapacidadesTerminal"/> retorna <c>false</c> e
/// o <see cref="TelaConsole"/> cai para a <c>ConsoleColor</c> mais próxima.
/// </remarks>
internal readonly record struct CorRgb(byte R, byte G, byte B)
{
    /// <summary>Conversão para HSV usada pela <see cref="PaletaRetro"/> para misturar tons.</summary>
    public (double H, double S, double V) ParaHsv()
    {
        double r = R / 255.0;
        double g = G / 255.0;
        double b = B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;
        double h;
        if (delta == 0)
        {
            h = 0;
        }
        else if (max == r)
        {
            h = ((g - b) / delta) % 6.0;
            if (h < 0) h += 6.0;
        }
        else if (max == g)
        {
            h = (b - r) / delta + 2.0;
        }
        else
        {
            h = (r - g) / delta + 4.0;
        }
        h *= 60.0;
        double s = max == 0 ? 0 : delta / max;
        return (h, s, max);
    }

    public static CorRgb DeHsv(double h, double s, double v)
    {
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = v - c;
        double r, g, b;
        if (h < 60) { r = c; g = x; b = 0; }
        else if (h < 120) { r = x; g = c; b = 0; }
        else if (h < 180) { r = 0; g = c; b = x; }
        else if (h < 240) { r = 0; g = x; b = c; }
        else if (h < 300) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return new CorRgb(
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }

    /// <summary>
    /// Mistura linear entre duas cores. <paramref name="t"/> = 0 devolve <paramref name="a"/>,
    /// <paramref name="t"/> = 1 devolve <paramref name="b"/>.
    /// </summary>
    public static CorRgb Mistura(CorRgb a, CorRgb b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return new CorRgb(
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    /// <summary>
    /// Escurece a cor por um fator (0 = sem mudança, 1 = preto). Útil para gradientes
    /// verticais de fundo e para sombrear sprites.
    /// </summary>
    public CorRgb Escurecer(double fator)
    {
        fator = Math.Clamp(fator, 0.0, 1.0);
        return new CorRgb(
            (byte)Math.Round(R * (1 - fator)),
            (byte)Math.Round(G * (1 - fator)),
            (byte)Math.Round(B * (1 - fator)));
    }

    /// <summary>Clareia misturando com branco.</summary>
    public CorRgb Clarear(double fator)
    {
        fator = Math.Clamp(fator, 0.0, 1.0);
        return Mistura(this, new CorRgb(255, 255, 255), fator);
    }

    /// <summary>
    /// Mapeia esta cor RGB para a <c>ConsoleColor</c> mais próxima, usando a paleta
    /// padrão do Windows. Necessário para o fallback em <c>cmd.exe</c> legado.
    /// </summary>
    public ConsoleColor ParaConsoleColor()
    {
        // Mapeamento direto para a paleta de 16 cores do console: escolhe a cor cuja
        // distância euclidiana no cubo RGB é a menor. A tabela é estática para não
        // ser realocada em cada chamada — ParaConsoleColor() é chamada milhares de
        // vezes por quadro durante a renderização.
        double melhorDistancia = double.MaxValue;
        ConsoleColor melhor = ConsoleColor.Gray;
        for (int i = 0; i < TabelaConsole.Length; i++)
        {
            (ConsoleColor cor, CorRgb amostra) = TabelaConsole[i];
            int dr = R - amostra.R;
            int dg = G - amostra.G;
            int db = B - amostra.B;
            double distancia = dr * dr + dg * dg + db * db;
            if (distancia < melhorDistancia)
            {
                melhorDistancia = distancia;
                melhor = cor;
            }
        }
        return melhor;
    }

    private static readonly (ConsoleColor Cor, CorRgb Amostra)[] TabelaConsole =
    {
        (ConsoleColor.Black, new CorRgb(0, 0, 0)),
        (ConsoleColor.DarkBlue, new CorRgb(0, 0, 139)),
        (ConsoleColor.DarkGreen, new CorRgb(0, 100, 0)),
        (ConsoleColor.DarkCyan, new CorRgb(0, 139, 139)),
        (ConsoleColor.DarkRed, new CorRgb(139, 0, 0)),
        (ConsoleColor.DarkMagenta, new CorRgb(139, 0, 139)),
        (ConsoleColor.DarkYellow, new CorRgb(139, 139, 0)),
        (ConsoleColor.Gray, new CorRgb(192, 192, 192)),
        (ConsoleColor.DarkGray, new CorRgb(128, 128, 128)),
        (ConsoleColor.Blue, new CorRgb(0, 0, 255)),
        (ConsoleColor.Green, new CorRgb(0, 255, 0)),
        (ConsoleColor.Cyan, new CorRgb(0, 255, 255)),
        (ConsoleColor.Red, new CorRgb(255, 0, 0)),
        (ConsoleColor.Magenta, new CorRgb(255, 0, 255)),
        (ConsoleColor.Yellow, new CorRgb(255, 255, 0)),
        (ConsoleColor.White, new CorRgb(255, 255, 255)),
    };

    public string CodigoAnsiFrente()
    {
        return $"\u001b[38;2;{R};{G};{B}m";
    }

    public string CodigoAnsiFundo()
    {
        return $"\u001b[48;2;{R};{G};{B}m";
    }

    public static CorRgb DeConsoleColor(ConsoleColor cor)
    {
        return cor switch
        {
            ConsoleColor.Black => new CorRgb(0, 0, 0),
            ConsoleColor.DarkBlue => new CorRgb(0, 0, 139),
            ConsoleColor.DarkGreen => new CorRgb(0, 100, 0),
            ConsoleColor.DarkCyan => new CorRgb(0, 139, 139),
            ConsoleColor.DarkRed => new CorRgb(139, 0, 0),
            ConsoleColor.DarkMagenta => new CorRgb(139, 0, 139),
            ConsoleColor.DarkYellow => new CorRgb(139, 139, 0),
            ConsoleColor.Gray => new CorRgb(192, 192, 192),
            ConsoleColor.DarkGray => new CorRgb(128, 128, 128),
            ConsoleColor.Blue => new CorRgb(0, 0, 255),
            ConsoleColor.Green => new CorRgb(0, 255, 0),
            ConsoleColor.Cyan => new CorRgb(0, 255, 255),
            ConsoleColor.Red => new CorRgb(255, 0, 0),
            ConsoleColor.Magenta => new CorRgb(255, 0, 255),
            ConsoleColor.Yellow => new CorRgb(255, 255, 0),
            _ => new CorRgb(255, 255, 255),
        };
    }
}

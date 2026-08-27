using System;
using System.Collections.Generic;
using ArcaneDead.Enumeradores;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Paleta retrô 8-bit inspirada na NES: 3 a 4 cores saturadas por elemento, mais
/// uma camada neutra para UI. As cores são deliberadamente limitadas — quanto menos
/// tons por elemento, mais nítida fica a identidade gráfica.
/// </summary>
/// <remarks>
/// Toda cor aqui também tem mapeamento direto para <c>ConsoleColor</c> via
/// <see cref="CorRgb.ParaConsoleColor"/>, então o mesmo esquema funciona em cmd.exe
/// legado: cai para a cor de 16 mais próxima, perdendo o gradiente mas mantendo a
/// hierarquia visual (escuro no fundo, médio nas bordas, claro nos destaques).
/// </remarks>
internal static class PaletaRetro
{
    // ─── Fogo (Ignis) ───────────────────────────────────────────────────────────
    // Vermelho-arquivo → laranja → amarelo: três passos de brasa.
    public static readonly CorRgb FogoEscuro = new(0x6B, 0x1A, 0x0F);
    public static readonly CorRgb Fogo = new(0xC7, 0x24, 0x20);
    public static readonly CorRgb FogoClaro = new(0xE8, 0x73, 0x30);
    public static readonly CorRgb FogoBrasa = new(0xFB, 0xC0, 0x2D);

    // ─── Gelo (Nivor) ───────────────────────────────────────────────────────────
    // Azul noite → azul royal → ciano → branco gelo.
    public static readonly CorRgb GeloEscuro = new(0x0B, 0x1F, 0x70);
    public static readonly CorRgb Gelo = new(0x20, 0x52, 0xC8);
    public static readonly CorRgb GeloClaro = new(0x5C, 0xC3, 0xFF);
    public static readonly CorRgb GeloBrilho = new(0xF0, 0xF8, 0xFF);

    // ─── Pestilência (Mortis) ────────────────────────────────────────────────────
    // Verde pântano → verde tóxico → lima. O roxo fica como acento raro.
    // VenenoEscuro é mais claro que o "escuro" dos outros elementos de propósito:
    // (20,46,11) caía na mesma ConsoleColor.Black do fundo padrão (FundoEscuro) no
    // fallback de 16 cores do cmd.exe legado, apagando a cabeça de magos e inimigos
    // de Pestilência. (18,78,20) mapeia para DarkGreen, distinto do fundo.
    public static readonly CorRgb VenenoEscuro = new(0x12, 0x4E, 0x14);
    public static readonly CorRgb Veneno = new(0x2E, 0x7D, 0x32);
    public static readonly CorRgb VenenoClaro = new(0x76, 0xFF, 0x03);
    public static readonly CorRgb Pustula = new(0x9C, 0x27, 0xB0);

    // ─── Arcano / UI base ───────────────────────────────────────────────────────
    // Toda a interface "neutra" gira em torno de púrpura arcano.
    public static readonly CorRgb FundoEscuro = new(0x0F, 0x0F, 0x1B);
    public static readonly CorRgb Fundo = new(0x1A, 0x1A, 0x2E);
    public static readonly CorRgb Borda = new(0x4A, 0x4A, 0x8E);
    public static readonly CorRgb Texto = new(0xC0, 0xC0, 0xE0);
    public static readonly CorRgb TextoEscuro = new(0x5A, 0x5A, 0x7A);
    public static readonly CorRgb Ouro = new(0xFF, 0xD7, 0x00);
    public static readonly CorRgb Arcano = new(0x9C, 0x27, 0xB0);
    public static readonly CorRgb ArcanoClaro = new(0xE1, 0xBE, 0xE7);

    /// <summary>Quatro tons do elemento, do escuro ao claro.</summary>
    public static IReadOnlyList<CorRgb> TonsDoElemento(Elemento elemento) => elemento switch
    {
        Elemento.Fogo => [FogoEscuro, Fogo, FogoClaro, FogoBrasa],
        Elemento.Gelo => [GeloEscuro, Gelo, GeloClaro, GeloBrilho],
        _ => [VenenoEscuro, Veneno, VenenoClaro, Pustula],
    };

    /// <summary>Cor principal do elemento (a do meio).</summary>
    public static CorRgb CorDoElemento(Elemento elemento) => elemento switch
    {
        Elemento.Fogo => Fogo,
        Elemento.Gelo => Gelo,
        _ => Veneno,
    };

    /// <summary>Cor de realce do elemento (a mais clara).</summary>
    public static CorRgb BrilhoDoElemento(Elemento elemento) => elemento switch
    {
        Elemento.Fogo => FogoBrasa,
        Elemento.Gelo => GeloBrilho,
        _ => VenenoClaro,
    };

    /// <summary>
    /// Gradiente vertical de fundo para uma tela: do escuro no topo a um toque
    /// elementar no pé. Devolve uma linha por faixa de 1 caractere de altura.
    /// </summary>
    public static IEnumerable<CorRgb> GradienteVertical(int altura, CorRgb topo, CorRgb baseCor)
    {
        for (int y = 0; y < altura; y++)
        {
            double t = altura <= 1 ? 0 : (double)y / (altura - 1);
            yield return CorRgb.Mistura(topo, baseCor, t);
        }
    }

    /// <summary>
    /// Mapa de cores para cada tipo de partícula atmosférica. Cada tipo recebe 3 tons
    /// para que o sistema de partículas consiga um efeito de "fade out" sem inventar
    /// novas cores — só mistura dentro da própria paleta do elemento.
    /// </summary>
    public static (CorRgb Nucleo, CorRgb Halo, CorRgb Fosca) CoresDaParticula(Elemento elemento) => elemento switch
    {
        Elemento.Fogo => (FogoBrasa, FogoClaro, Fogo),
        Elemento.Gelo => (GeloBrilho, GeloClaro, Gelo),
        _ => (VenenoClaro, Veneno, VenenoEscuro),
    };
}

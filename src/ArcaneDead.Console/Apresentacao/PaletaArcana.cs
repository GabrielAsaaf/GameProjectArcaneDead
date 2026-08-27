using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Mapas;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Traduz valores do domínio em cor e símbolo de terminal. Vive na apresentação de
/// propósito: cor não é regra de jogo, e o domínio não deve saber que existe um
/// terminal. Os <c>switch</c> daqui decidem aparência a partir de um
/// <c>enum</c> — nunca comportamento a partir do tipo de um objeto.
/// </summary>
internal static class PaletaArcana
{
    public static ConsoleColor CorDoElemento(Elemento elemento)
    {
        return elemento switch
        {
            Elemento.Fogo => ConsoleColor.Red,
            Elemento.Gelo => ConsoleColor.Cyan,
            _ => ConsoleColor.Green
        };
    }

    public static string SimboloElemento(Elemento elemento)
    {
        return elemento switch
        {
            Elemento.Fogo => "▲",
            Elemento.Gelo => "◆",
            _ => "☠"
        };
    }

    public static string NomeElemento(Elemento elemento)
    {
        return elemento switch
        {
            Elemento.Fogo => "Fogo",
            Elemento.Gelo => "Gelo",
            _ => "Pestilência"
        };
    }

    public static ConsoleColor CorDoResultado(ResultadoBatalha resultado)
    {
        return resultado switch
        {
            ResultadoBatalha.Vitoria => ConsoleColor.Green,
            ResultadoBatalha.Fuga => ConsoleColor.Yellow,
            _ => ConsoleColor.Red
        };
    }

    public static string SimboloResultado(ResultadoBatalha resultado)
    {
        return resultado switch
        {
            ResultadoBatalha.Vitoria => "✦",
            ResultadoBatalha.Fuga => "↯",
            _ => "☠"
        };
    }

    public static string MedidorDePerigo(double multiplicador)
    {
        int cheios = multiplicador < 0.95 ? 1 : multiplicador < 1.08 ? 2 : 3;
        return new string('◆', cheios) + new string('◇', 3 - cheios);
    }

    public static string DescreverEfeitos(Personagem personagem)
    {
        return personagem.EfeitosAtivos.Count == 0
            ? "SEM EFEITOS"
            : string.Join(", ", personagem.EfeitosAtivos.Select(efeito => efeito.Tipo));
    }

    public static int LarguraDaArte(IReadOnlyList<string> arte)
    {
        return arte.Count == 0 ? 0 : arte.Max(linha => linha.Length);
    }

    /// <summary>
    /// Cor RGB de cada glifo de terreno. A chave é o id do mapa porque é ele que o
    /// domínio usa para escolher os glifos em <c>MapaExploracao</c>: manter a mesma
    /// chave evita que as duas listas saiam de sincronia. Recebe o fundo do quadro
    /// para que espaços vazios ('  ') se fundam ao gradiente da tela em vez de
    /// caírem no fundo padrão do terminal.
    /// </summary>
    public static CorRgb CorRgbDoTerreno(MapaJogo mapa, char simbolo, CorRgb fundo)
    {
        if (simbolo == ' ')
        {
            return fundo;
        }

        return mapa.Id switch
        {
            "cemiterio" when simbolo is '†' or '╬' => PaletaRetro.Arcano,
            "vila" when simbolo == '◆' => PaletaRetro.GeloClaro,
            "vila" when simbolo == '▓' => PaletaRetro.FogoBrasa,
            "fortaleza" when simbolo is '≈' or '▲' => PaletaRetro.Fogo,
            _ => PaletaRetro.TextoEscuro,
        };
    }
}

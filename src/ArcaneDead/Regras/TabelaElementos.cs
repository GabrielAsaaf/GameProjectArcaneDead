using ArcaneDead.Enumeradores;
using ArcaneDead.Game;

namespace ArcaneDead.Regras;

public static class TabelaElementos
{
    public static double ObterMultiplicador(Elemento ataque, Elemento defesa)
    {
        if (ataque == defesa)
        {
            return ConfiguracaoJogo.MultiplicadorResistencia;
        }

        return PossuiVantagem(ataque, defesa)
            ? ConfiguracaoJogo.MultiplicadorVantagem
            : ConfiguracaoJogo.MultiplicadorResistencia;
    }

    public static string Descrever(double multiplicador)
    {
        if (multiplicador > 1)
        {
            return " VANTAGEM ELEMENTAL!";
        }

        return multiplicador < 1 ? " O alvo resistiu ao elemento." : string.Empty;
    }

    private static bool PossuiVantagem(Elemento ataque, Elemento defesa)
    {
        return (ataque == Elemento.Fogo && defesa == Elemento.Pestilencia) ||
               (ataque == Elemento.Pestilencia && defesa == Elemento.Gelo) ||
               (ataque == Elemento.Gelo && defesa == Elemento.Fogo);
    }
}

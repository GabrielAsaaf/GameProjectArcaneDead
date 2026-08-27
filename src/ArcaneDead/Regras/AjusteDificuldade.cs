using ArcaneDead.Enumeradores;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Regras;

public static class AjusteDificuldade
{
    public static (double Vida, double Dano) Obter(NivelDificuldade dificuldade)
    {
        return dificuldade switch
        {
            NivelDificuldade.Aprendiz => (VidaAprendiz, DanoAprendiz),
            NivelDificuldade.Arquimago => (VidaArquimago, DanoArquimago),
            _ => (VidaMagoDificuldade, DanoMagoDificuldade)
        };
    }
}

using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Inimigos;

public sealed class MortoVivoFraco : Inimigo
{
    public MortoVivoFraco(double vida = 1, double dano = 1)
        : base(
            "Morto-vivo Fraco",
            (int)Math.Round(VidaMortoVivo * vida),
            (int)Math.Round(ForcaMortoVivo * dano),
            DefesaMortoVivo,
            VelocidadeMortoVivo,
            Elemento.Pestilencia,
            CriticoMortoVivo,
            EsquivaMortoVivo,
            ExperienciaMortoVivo)
    {
        Fome = FomeMortoVivo;
    }

    public int Fome { get; }

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        return alvo.Vida * 2 <= alvo.VidaMaxima ? Fome : 0;
    }

    public override TipoAcao DecidirAcao(ContextoTurno contexto)
    {
        double proporcaoVida = (double)Vida / VidaMaxima;

        if (proporcaoVida < VidaBaixaMortoVivo && !EstaDefendendo &&
            contexto.Combate.Aleatorio.TestarChance(ChanceDefesaMortoVivo))
        {
            return TipoAcao.Defender;
        }

        return contexto.Combate.Aleatorio.TestarChance(ChanceEspecialMortoVivo)
            ? TipoAcao.Habilidade
            : TipoAcao.AtaqueBasico;
    }

    public override ResultadoAcao ExecutarHabilidadeEspecial(
        Mago alvo,
        ContextoCombate contexto)
    {
        RegistrarAcaoNaoDefensiva();
        return contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Mordida Cadavérica",
            DanoMordida,
            Elemento.Pestilencia);
    }
}

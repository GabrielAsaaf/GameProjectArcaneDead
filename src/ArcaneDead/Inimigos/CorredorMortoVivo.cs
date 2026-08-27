using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Inimigos;

public sealed class CorredorMortoVivo : Inimigo
{
    public CorredorMortoVivo(double vida = 1, double dano = 1)
        : base(
            "Corredor Morto-vivo",
            (int)Math.Round(VidaCorredor * vida),
            (int)Math.Round(ForcaCorredor * dano),
            DefesaCorredor,
            VelocidadeCorredor,
            Elemento.Fogo,
            CriticoCorredor,
            EsquivaCorredor,
            ExperienciaCorredor)
    {
        ImpulsoPredador = ImpulsoCorredor;
    }

    public int ImpulsoPredador { get; }

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        return ImpulsoPredador +
               (Velocidade > alvo.Velocidade ? BonusVelocidadeCorredor : 0);
    }

    public override TipoAcao DecidirAcao(ContextoTurno contexto)
    {
        if ((double)Vida / VidaMaxima < VidaBaixaCorredor &&
            contexto.Combate.Aleatorio.TestarChance(ChanceDefesaCorredor))
        {
            return TipoAcao.Defender;
        }

        return contexto.Combate.Aleatorio.TestarChance(ChanceEspecialCorredor)
            ? TipoAcao.Habilidade
            : TipoAcao.AtaqueBasico;
    }

    public override ResultadoAcao ExecutarHabilidadeEspecial(
        Mago alvo,
        ContextoCombate contexto)
    {
        RegistrarAcaoNaoDefensiva();
        ResultadoAcao primeiro = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Investida Dupla",
            DanoInvestida,
            Elemento.Fogo);

        if (!alvo.EstaVivo)
        {
            return primeiro;
        }

        ResultadoAcao segundo = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Investida Dupla",
            DanoInvestida,
            Elemento.Fogo);
        return Combinar(primeiro, segundo);
    }

    private static ResultadoAcao Combinar(ResultadoAcao primeiro, ResultadoAcao segundo)
    {
        return ResultadoAcao.Concluida(
            $"{primeiro.Mensagem} {segundo.Mensagem}",
            primeiro.Dano + segundo.Dano,
            primeiro.Critico || segundo.Critico,
            segundo.AlvoDerrotado);
    }
}

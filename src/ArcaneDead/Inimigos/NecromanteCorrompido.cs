using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Inimigos;

public sealed class NecromanteCorrompido : Inimigo
{
    public NecromanteCorrompido(double vida = 1, double dano = 1)
        : base(
            "Necromante Corrompido",
            (int)Math.Round(VidaNecromante * vida),
            (int)Math.Round(ForcaNecromante * dano),
            DefesaNecromante,
            VelocidadeNecromante,
            Elemento.Gelo,
            CriticoNecromante,
            EsquivaNecromante,
            ExperienciaNecromante)
    {
        PoderDaMaldicao = PoderMaldicao;
    }

    public int PoderDaMaldicao { get; }

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        int estadosNoAlvo = alvo.EfeitosAtivos.Count;
        return PoderDaMaldicao + (estadosNoAlvo * BonusPorEstadoMaldicao);
    }

    public override TipoAcao DecidirAcao(ContextoTurno contexto)
    {
        bool alvoEnvenenado = contexto.Mago.EfeitosAtivos.Any(
            efeito => efeito.Tipo == TipoEstado.Veneno);

        if ((double)Vida / VidaMaxima < VidaBaixaNecromante && !EstaDefendendo)
        {
            return TipoAcao.Defender;
        }

        return !alvoEnvenenado || contexto.Combate.Aleatorio.TestarChance(ChanceEspecialNecromante)
            ? TipoAcao.Habilidade
            : TipoAcao.AtaqueBasico;
    }

    public override ResultadoAcao ExecutarHabilidadeEspecial(
        Mago alvo,
        ContextoCombate contexto)
    {
        RegistrarAcaoNaoDefensiva();
        ResultadoAcao resultado = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Maldição Pestilenta",
            DanoMaldicao,
            Elemento.Gelo);

        if (resultado.Dano > 0 && alvo.EstaVivo)
        {
            alvo.AdicionarEfeito(new Veneno(DanoVenenoNecromante, DuracaoVenenoNecromante));
            return resultado with
            {
                Mensagem = $"{resultado.Mensagem} Veneno aplicado por {DuracaoVenenoNecromante} rodadas."
            };
        }

        return resultado;
    }
}

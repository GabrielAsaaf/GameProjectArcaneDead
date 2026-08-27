using ArcaneDead.Enumeradores;
using ArcaneDead.Interfaces;
using ArcaneDead.Itens;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Entidades;

/// <summary>
/// Participante autônomo que decide ações de combate e concede experiência e
/// possíveis itens quando é derrotado.
/// </summary>
public abstract class Inimigo : Personagem, IRecompensavel
{
    protected Inimigo(
        string nome,
        int vidaMaxima,
        int forca,
        int defesa,
        int velocidade,
        Elemento elemento,
        double chanceCritica,
        double chanceEsquiva,
        int experienciaEntregue)
        : base(nome, vidaMaxima, forca, defesa, velocidade, elemento, chanceCritica, chanceEsquiva)
    {
        ExperienciaEntregue = Math.Max(0, experienciaEntregue);
    }

    public int ExperienciaEntregue { get; }
    public virtual bool EhChefe => false;

    public abstract TipoAcao DecidirAcao(ContextoTurno contexto);

    public abstract ResultadoAcao ExecutarHabilidadeEspecial(
        Mago alvo,
        ContextoCombate contexto);

    public virtual IReadOnlyList<string> ObterAvisosDeFase()
    {
        return [];
    }

    public ResultadoAcao ExecutarAtaqueBasico(Mago alvo, ContextoCombate contexto)
    {
        RegistrarAcaoNaoDefensiva();
        return contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Golpe Profano",
            DanoBaseAtaqueInimigo,
            Elemento);
    }

    public IReadOnlyList<string> ConcederRecompensa(
        Mago mago,
        GeradorAleatorio aleatorio)
    {
        List<string> mensagens =
        [
            $"{mago.Nome} recebeu {ExperienciaEntregue} XP de {Nome}."
        ];
        mensagens.AddRange(mago.ReceberExperiencia(ExperienciaEntregue));

        if (aleatorio.TestarChance(ChanceItemInimigo))
        {
            Item item = aleatorio.TestarChance(ChancePocaoVida)
                ? new PocaoVida()
                : new PocaoMana();
            mago.AdicionarItem(item);
            mensagens.Add($"Recompensa encontrada: {item.Nome}.");
        }

        return mensagens;
    }

    public override string ToString()
    {
        return $"{base.ToString()} | Recompensa {ExperienciaEntregue} XP";
    }
}

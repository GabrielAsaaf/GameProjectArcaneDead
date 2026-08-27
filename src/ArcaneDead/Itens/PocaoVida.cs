using ArcaneDead.Entidades;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Itens;

public sealed class PocaoVida : Item
{
    public PocaoVida()
        : base("Poção de Vida", "Recupera 35 pontos de vida.")
    {
    }

    public override ResultadoAcao Usar(
        Mago usuario,
        Personagem alvo,
        ContextoCombate contexto)
    {
        int recuperado = usuario.RecuperarVida(CuraPocaoVida);
        return recuperado == 0
            ? ResultadoAcao.Recusada("A vida já está cheia. O item não foi consumido.")
            : ResultadoAcao.Concluida($"{usuario.Nome} recuperou {recuperado} de vida.");
    }
}

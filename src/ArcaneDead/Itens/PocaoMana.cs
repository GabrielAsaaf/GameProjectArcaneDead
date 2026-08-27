using ArcaneDead.Entidades;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Itens;

public sealed class PocaoMana : Item
{
    public PocaoMana()
        : base("Poção de Mana", "Recupera 40 pontos de mana.")
    {
    }

    public override ResultadoAcao Usar(
        Mago usuario,
        Personagem alvo,
        ContextoCombate contexto)
    {
        int recuperado = usuario.RecuperarMana(ManaPocaoMana);
        return recuperado == 0
            ? ResultadoAcao.Recusada("A mana já está cheia. O item não foi consumido.")
            : ResultadoAcao.Concluida($"{usuario.Nome} recuperou {recuperado} de mana.");
    }
}

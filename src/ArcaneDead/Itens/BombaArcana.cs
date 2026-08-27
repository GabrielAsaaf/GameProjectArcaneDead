using ArcaneDead.Entidades;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Itens;

public sealed class BombaArcana : Item
{
    public BombaArcana()
        : base("Bomba Arcana", "Causa 30 de dano direto e ignora a barreira temporária.")
    {
    }

    public override ResultadoAcao Usar(
        Mago usuario,
        Personagem alvo,
        ContextoCombate contexto)
    {
        int dano = alvo.ReceberDano(DanoBombaArcana, true);
        return ResultadoAcao.Concluida(
            $"{usuario.Nome} detona uma Bomba Arcana: {dano} de dano em {alvo.Nome}.",
            dano,
            alvoDerrotado: !alvo.EstaVivo);
    }
}

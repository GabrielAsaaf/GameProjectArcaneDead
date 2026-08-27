using ArcaneDead.Entidades;
using ArcaneDead.Interfaces;
using ArcaneDead.Itens;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Regras;

public sealed class BauArcano : IRecompensavel
{
    public IReadOnlyList<string> ConcederRecompensa(
        Mago mago,
        GeradorAleatorio aleatorio)
    {
        IReadOnlyList<Item> opcoes =
        [
            new PocaoMana(),
            new BombaArcana()
        ];
        Item curaGarantida = new PocaoVida();
        Item curaReserva = new PocaoVida();
        Item itemExtra = aleatorio.Escolher(opcoes);
        mago.AdicionarItem(curaGarantida);
        mago.AdicionarItem(curaReserva);
        mago.AdicionarItem(itemExtra);
        List<string> mensagens =
        [
            $"Baú Arcano aberto: 2x {curaGarantida.Nome} e {itemExtra.Nome} foram encontrados."
        ];
        mensagens.AddRange(mago.ReceberExperiencia(ExperienciaBau));
        return mensagens;
    }
}

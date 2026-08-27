using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Itens;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Magos;

public sealed class Nivor : Mago
{
    public Nivor()
        : base(
            "Nivor",
            "O guardião da Geada atravessa Véspera para libertar as almas presas no gelo.",
            "Controle, barreiras e congelamento",
            VidaNivor,
            ManaNivor,
            ForcaNivor,
            DefesaNivor,
            VelocidadeNivor,
            Elemento.Gelo,
            CriticoNivor,
            EsquivaNivor,
            RegeneracaoManaNivor)
    {
        EspessuraDoGelo = EspessuraGelo;
        AdicionarHabilidade(new Habilidade(
            "Estilhaço de Gelo",
            Elemento.Gelo,
            DanoEstilhaco,
            ManaEstilhaco,
            RecargaEstilhaco,
            "Perfura a armadura e pode congelar o alvo.",
            TipoEstado.Atordoamento,
            ChanceAtordoamento,
            DuracaoAtordoamento));
        AdicionarHabilidade(new Habilidade(
            "Prisão Glacial",
            Elemento.Gelo,
            DanoNevasca,
            ManaNevasca,
            RecargaNevasca,
            "Aprisiona o inimigo em uma tempestade de cristais."));
        AdicionarItem(new PocaoVida());
        AdicionarItem(new PocaoMana());
        AdicionarItem(new BombaArcana());
    }

    public int EspessuraDoGelo { get; }

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        return elemento == Elemento.Gelo
            ? EspessuraDoGelo + (Defesa / DivisorBonusDefesaNivor)
            : 0;
    }
}

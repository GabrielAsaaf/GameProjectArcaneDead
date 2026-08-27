using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Itens;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Magos;

public sealed class Mortis : Mago
{
    public Mortis()
        : base(
            "Mortis",
            "Um curandeiro corrompido que aprendeu a comandar as vozes dos mortos.",
            "Veneno, drenagem e pestilência",
            VidaMortis,
            ManaMortis,
            ForcaMortis,
            DefesaMortis,
            VelocidadeMortis,
            Elemento.Pestilencia,
            CriticoMortis,
            EsquivaMortis,
            RegeneracaoManaMortis)
    {
        CargaNecrotica = ArcaneDead.Game.BalanceamentoJogo.CargaNecrotica;
        AdicionarHabilidade(new Habilidade(
            "Toque Pútrido",
            Elemento.Pestilencia,
            DanoOrbeSombrio,
            ManaOrbeSombrio,
            RecargaOrbeSombrio,
            "Contamina o alvo com veneno crescente.",
            TipoEstado.Veneno,
            ChanceVeneno,
            DuracaoVeneno));
        AdicionarHabilidade(new Habilidade(
            "Nuvem Tóxica",
            Elemento.Pestilencia,
            DanoColheitaAlmas,
            ManaColheitaAlmas,
            RecargaColheitaAlmas,
            "Espalha uma nuvem corrosiva alimentada pelos ecos dos mortos."));
        AdicionarItem(new PocaoVida());
        AdicionarItem(new PocaoMana());
        AdicionarItem(new BombaArcana());
    }

    public int CargaNecrotica { get; }

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        int bonus = elemento == Elemento.Pestilencia ? CargaNecrotica : 0;
        bool alvoEnvenenado = alvo.EfeitosAtivos.Any(
            efeito => efeito.Tipo == TipoEstado.Veneno);
        return bonus + (alvoEnvenenado ? BonusAlvoEnvenenado : 0);
    }
}

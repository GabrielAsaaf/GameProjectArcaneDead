using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Itens;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Magos;

public sealed class Ignis : Mago
{
    public Ignis()
        : base(
            "Ignis",
            "O último piromante da Ordem carrega uma chama que se recusa a morrer.",
            "Dano explosivo e queimaduras",
            VidaIgnis,
            ManaIgnis,
            ForcaIgnis,
            DefesaIgnis,
            VelocidadeIgnis,
            Elemento.Fogo,
            CriticoIgnis,
            EsquivaIgnis,
            RegeneracaoManaIgnis)
    {
        IntensidadeDaChama = IntensidadeChama;
        AdicionarHabilidade(new Habilidade(
            "Faísca",
            Elemento.Fogo,
            DanoBolaFogo,
            ManaBolaFogo,
            RecargaBolaFogo,
            "Explode no alvo e pode causar queimadura.",
            TipoEstado.Queimadura,
            ChanceQueimadura,
            DuracaoQueimadura));
        AdicionarHabilidade(new Habilidade(
            "Chama Crescente",
            Elemento.Fogo,
            DanoMeteoro,
            ManaMeteoro,
            RecargaMeteoro,
            "Uma labareda que cresce ao consumir os ecos do alvo."));
        AdicionarItem(new PocaoVida());
        AdicionarItem(new PocaoMana());
        AdicionarItem(new BombaArcana());
    }

    public int IntensidadeDaChama { get; }

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        int bonusElemental = elemento == Elemento.Fogo ? IntensidadeDaChama : 0;
        int bonusDesespero = Vida * 2 <= VidaMaxima ? BonusDesesperoIgnis : 0;
        return bonusElemental + bonusDesespero;
    }
}

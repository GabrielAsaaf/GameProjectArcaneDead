using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Inimigos;
using ArcaneDead.Mapas;

namespace ArcaneDead.Regras;

public static class FabricaInimigos
{
    public static IReadOnlyList<Inimigo> CriarCampanha(
        MapaJogo mapa,
        NivelDificuldade dificuldade)
    {
        (double vida, double dano) = AjusteDificuldade.Obter(dificuldade);
        vida *= mapa.MultiplicadorPerigo;
        dano *= mapa.MultiplicadorPerigo;
        return
        [
            new MortoVivoFraco(vida, dano),
            new CorredorMortoVivo(vida, dano),
            new NecromanteCorrompido(vida, dano),
            new ChefeDoMapa(mapa, vida, dano)
        ];
    }
}

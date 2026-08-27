using ArcaneDead.Enumeradores;

namespace ArcaneDead.Mapas;

public static class CatalogoMapas
{
    public static IReadOnlyList<MapaJogo> Todos { get; } =
    [
        new MapaJogo(
            "cemiterio",
            "Cemitério Torcido",
            "Primeira rota da Pestilência: túmulos vivos, raízes profanas e ecos sem nome.",
            "Colosso Decomposto",
            Elemento.Pestilencia,
            0.90),
        new MapaJogo(
            "vila",
            "Mina de Cristal",
            "Rota da Geada: galerias partidas onde cristais repetem as últimas palavras dos mortos.",
            "Vigia Congelado",
            Elemento.Gelo,
            1.00),
        new MapaJogo(
            "fortaleza",
            "Forja Rubra",
            "Rota da Chama: muralhas sobre lava, fornalhas corrompidas e altares do Selo.",
            "General de Cinzas",
            Elemento.Fogo,
            1.12)
    ];
}

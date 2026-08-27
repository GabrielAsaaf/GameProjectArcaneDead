namespace ArcaneDead.Game;

public static class CodiceNarrativo
{
    public const string Reino = "Reino de Véspera";
    public const string Antagonista = "Aster Vhal, o Necromante do Véu";
    public const string Guia = "Lyra, a Cartógrafa Cega";
    public const string Lema = "Toda magia deixa um eco. Toda morte cobra um nome.";

    public static IReadOnlyList<string> Prologo { get; } =
    [
        "Véspera sobrevive sob a sombra de uma guerra que nunca terminou.",
        "Aster Vhal rompeu os selos da Chama, da Geada e da Pestilência.",
        "Do Refúgio das Cinzas, Lyra traçou uma última rota entre os mortos.",
        "Três magos responderam. Apenas um carregará os selos até o Véu."
    ];

    public static FichaNarrativaMago ObterFicha(string nome)
    {
        return nome.ToUpperInvariant() switch
        {
            "IGNIS" => new FichaNarrativaMago(
                "Ignis",
                "Herdeiro da Chama",
                "SELO DA CHAMA",
                "Queimar a corrupção antes que ela alcance o último refúgio.",
                "Fogo vence Pestilência",
                "Gelo resiste ao Fogo",
                [
                    new("Faísca", 1, "dano direto e Queimando"),
                    new("Chama Crescente", 7, "dano progressivo"),
                    new("Manto de Brasas", 15, "retaliação e proteção"),
                    new("Inferno Arcano", 25, "explosão em área")
                ]),
            "NIVOR" => new FichaNarrativaMago(
                "Nivor",
                "Guardião da Geada",
                "SELO DA GEADA",
                "Libertar as almas congeladas na Cidadela de Cristal.",
                "Gelo vence Fogo",
                "Pestilência corrói o Gelo",
                [
                    new("Estilhaço de Gelo", 1, "dano e lentidão"),
                    new("Prisão Glacial", 7, "controle de turno"),
                    new("Barreira de Nivor", 15, "escudo arcano"),
                    new("Zero Absoluto", 25, "congelamento total")
                ]),
            _ => new FichaNarrativaMago(
                "Mortis",
                "Médico da Pestilência",
                "SELO DA PESTILÊNCIA",
                "Ouvir os mortos sem permitir que o Véu os escravize.",
                "Pestilência vence Gelo",
                "Fogo purifica a Pestilência",
                [
                    new("Toque Pútrido", 1, "dano e Envenenado"),
                    new("Nuvem Tóxica", 7, "veneno em área"),
                    new("Pacto Fúnebre", 15, "drenagem e cura"),
                    new("Colheita de Almas", 25, "execução e recuperação")
                ])
        };
    }
}

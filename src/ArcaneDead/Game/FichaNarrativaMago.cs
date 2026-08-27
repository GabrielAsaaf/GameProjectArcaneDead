using System.Collections.Generic;

namespace ArcaneDead.Game;

public sealed record FichaNarrativaMago(
    string Nome,
    string Titulo,
    string Selo,
    string Juramento,
    string Vantagem,
    string Resistencia,
    IReadOnlyList<MagiaDoCodice> Magias);

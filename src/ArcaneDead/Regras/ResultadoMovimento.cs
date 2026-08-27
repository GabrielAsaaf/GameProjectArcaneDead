namespace ArcaneDead.Regras;

public sealed record ResultadoMovimento(
    bool Moveu,
    bool EncontrouInimigo,
    string Mensagem);

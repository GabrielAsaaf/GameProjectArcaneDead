using ArcaneDead.Enumeradores;

namespace ArcaneDead.Game;

public sealed record ResultadoPartida(
    string NomeJogador,
    string NomeMago,
    string NomeMapa,
    NivelDificuldade Dificuldade,
    int InimigosDerrotados,
    int DanoTotalCausado,
    int DanoTotalRecebido,
    int MaiorGolpe,
    int Rodadas,
    TimeSpan TempoTotal,
    int Pontuacao,
    ResultadoBatalha Resultado)
{
    public bool Vitoria => Resultado == ResultadoBatalha.Vitoria;

    public override string ToString()
    {
        return $"{Resultado} | {NomeMago} em {NomeMapa} | " +
               $"{InimigosDerrotados} inimigos | {Pontuacao} pontos | {TempoTotal:mm\\:ss}";
    }
}

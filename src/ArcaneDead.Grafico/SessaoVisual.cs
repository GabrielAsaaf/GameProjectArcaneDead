using ArcaneDead.Entidades;
using ArcaneDead.Mapas;

namespace ArcaneDead.Grafico;

internal sealed class SessaoVisual
{
    public string NomeJogador { get; set; } = "Andarilho";
    public Mago? MagoSelecionado { get; set; }
    public MapaJogo? MapaSelecionado { get; set; }
    public ResultadoVisual? UltimoResultado { get; set; }
}

internal sealed record ResultadoVisual(
    string Mago,
    string Mapa,
    int Inimigos,
    int DanoCausado,
    int DanoRecebido,
    TimeSpan Tempo,
    int Pontuacao,
    bool Vitoria);

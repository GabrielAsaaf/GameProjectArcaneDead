using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Mapas;

namespace ArcaneDead.Interfaces;

/// <summary>
/// Contrato de apresentação para as transições de entrada e saída de cada etapa
/// da campanha.
/// </summary>
public interface IApresentacaoCampanha
{
    void ExibirInicioEtapa(
        MapaJogo mapa,
        Mago mago,
        Inimigo inimigo,
        int etapa,
        int totalEtapas);

    void ExibirFimEtapa(ResultadoBatalha resultado, IReadOnlyList<string> mensagens);
}

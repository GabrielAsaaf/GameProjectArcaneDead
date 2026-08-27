using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Regras;

namespace ArcaneDead.Interfaces;

/// <summary>
/// Contrato de apresentação e entrada usado enquanto o jogador percorre o mapa
/// até o próximo encontro.
/// </summary>
public interface IApresentacaoExploracao
{
    void ExibirExploracao(
        MapaExploracao mapa,
        Mago mago,
        Inimigo inimigo,
        int etapa,
        int totalEtapas,
        string mensagem);

    ComandoExploracao SolicitarComandoExploracao();

    void ExibirStatusExploracao(Mago mago, MapaExploracao mapa);
}

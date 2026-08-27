using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Regras;

namespace ArcaneDead.Interfaces;

/// <summary>
/// Contrato pelo qual o domínio exibe o combate e recebe as escolhas do jogador,
/// permitindo trocar Console, Windows Forms ou outra interface.
/// </summary>
public interface IApresentacaoCombate
{
    void ExibirEstado(ContextoTurno contexto);
    TipoAcao SolicitarAcao();
    int SolicitarHabilidade(IReadOnlyList<Habilidade> habilidades);
    int SolicitarItem(IReadOnlyList<Item> itens);
    void Narrar(string mensagem);
}

using ArcaneDead.Entidades;

namespace ArcaneDead.Regras;

public sealed class ContextoTurno
{
    public ContextoTurno(
        Mago mago,
        Inimigo inimigo,
        int rodada,
        ContextoCombate combate,
        HistoricoPartida historico)
    {
        Mago = mago;
        Inimigo = inimigo;
        Rodada = rodada;
        Combate = combate;
        Historico = historico;
    }

    public Mago Mago { get; }
    public Inimigo Inimigo { get; }
    public int Rodada { get; }
    public ContextoCombate Combate { get; }
    public HistoricoPartida Historico { get; }
}

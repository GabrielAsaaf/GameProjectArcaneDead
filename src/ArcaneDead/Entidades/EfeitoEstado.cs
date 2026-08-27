using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

/// <summary>
/// Condição temporária aplicada a um personagem no início de seus turnos e
/// removida automaticamente quando sua duração termina.
/// </summary>
public abstract class EfeitoEstado
{
    private int _rodadasRestantes;

    protected EfeitoEstado(TipoEstado tipo, int rodadas)
    {
        Tipo = tipo;
        _rodadasRestantes = Math.Max(1, rodadas);
    }

    public TipoEstado Tipo { get; }
    public int RodadasRestantes => _rodadasRestantes;
    public bool Expirou => _rodadasRestantes <= 0;
    public virtual bool ImpedeAcao => false;

    public abstract string AplicarNoInicio(Personagem alvo);

    public void DecrementarDuracao()
    {
        _rodadasRestantes = Math.Max(0, _rodadasRestantes - 1);
    }
    
    public override string ToString()
    {
        return $"{Tipo} ({RodadasRestantes} rodada(s))";
    }
}

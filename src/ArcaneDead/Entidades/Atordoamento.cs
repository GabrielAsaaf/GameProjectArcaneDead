using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

public sealed class Atordoamento : EfeitoEstado
{
    public Atordoamento(int rodadas)
        : base(TipoEstado.Atordoamento, rodadas)
    {
    }

    public override bool ImpedeAcao => true;

    public override string AplicarNoInicio(Personagem alvo)
    {
        return $"{alvo.Nome} está atordoado e não consegue agir.";
    }
}

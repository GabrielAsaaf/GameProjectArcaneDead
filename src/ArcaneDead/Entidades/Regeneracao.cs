using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

public sealed class Regeneracao : EfeitoEstado
{
    private readonly int _cura;

    public Regeneracao(int cura, int rodadas)
        : base(TipoEstado.Regeneracao, rodadas)
    {
        _cura = Math.Max(1, cura);
    }

    public override string AplicarNoInicio(Personagem alvo)
    {
        int recuperado = alvo.RecuperarVida(_cura);
        return $"A energia vital restaura {recuperado} de vida de {alvo.Nome}.";
    }
}

using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

public sealed class Queimadura : EfeitoEstado
{
    private readonly int _dano;

    public Queimadura(int dano, int rodadas)
        : base(TipoEstado.Queimadura, rodadas)
    {
        _dano = Math.Max(1, dano);
    }

    public override string AplicarNoInicio(Personagem alvo)
    {
        int aplicado = alvo.ReceberDano(_dano, true);
        return $"As chamas consomem {alvo.Nome}: {aplicado} de dano.";
    }
}

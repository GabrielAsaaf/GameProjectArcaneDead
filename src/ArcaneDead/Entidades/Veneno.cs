using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

public sealed class Veneno : EfeitoEstado
{
    private readonly int _danoBase;

    public Veneno(int danoBase, int rodadas)
        : base(TipoEstado.Veneno, rodadas)
    {
        _danoBase = Math.Max(1, danoBase);
    }

    public override string AplicarNoInicio(Personagem alvo)
    {
        int danoCrescente = _danoBase + Math.Max(0, 3 - RodadasRestantes);
        int aplicado = alvo.ReceberDano(danoCrescente, true);
        return $"O veneno se aprofunda em {alvo.Nome}: {aplicado} de dano.";
    }
}

namespace ArcaneDead.Regras;

public sealed class ContextoCombate
{
    public ContextoCombate(ServicoCombate servicoCombate, GeradorAleatorio aleatorio)
    {
        ServicoCombate = servicoCombate;
        Aleatorio = aleatorio;
    }

    public ServicoCombate ServicoCombate { get; }
    public GeradorAleatorio Aleatorio { get; }
}

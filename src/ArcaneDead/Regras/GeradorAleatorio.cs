namespace ArcaneDead.Regras;

public sealed class GeradorAleatorio
{
    private readonly Random _random;

    public GeradorAleatorio()
    {
        _random = new Random();
    }

    public GeradorAleatorio(int semente)
    {
        _random = new Random(semente);
    }

    public bool TestarChance(double chance)
    {
        return _random.NextDouble() < Math.Clamp(chance, 0, 1);
    }

    public int ProximoInteiro(int minimoInclusivo, int maximoExclusivo)
    {
        return _random.Next(minimoInclusivo, maximoExclusivo);
    }

    public double ProximoDecimal(double minimo, double maximo)
    {
        return minimo + (_random.NextDouble() * (maximo - minimo));
    }

    public T Escolher<T>(IReadOnlyList<T> opcoes)
    {
        if (opcoes.Count == 0)
        {
            throw new ArgumentException("A lista de opções não pode estar vazia.", nameof(opcoes));
        }

        return opcoes[ProximoInteiro(0, opcoes.Count)];
    }
}

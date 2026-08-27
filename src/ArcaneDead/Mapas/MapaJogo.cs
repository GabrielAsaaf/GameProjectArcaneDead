using ArcaneDead.Enumeradores;

namespace ArcaneDead.Mapas;

public sealed class MapaJogo
{
    public MapaJogo(
        string id,
        string nome,
        string descricao,
        string nomeChefe,
        Elemento afinidade,
        double multiplicadorPerigo)
    {
        Id = id;
        Nome = nome;
        Descricao = descricao;
        NomeChefe = nomeChefe;
        Afinidade = afinidade;
        MultiplicadorPerigo = Math.Max(0.75, multiplicadorPerigo);
    }

    public string Id { get; }
    public string Nome { get; }
    public string Descricao { get; }
    public string NomeChefe { get; }
    public Elemento Afinidade { get; }
    public double MultiplicadorPerigo { get; }

    public override string ToString()
    {
        return $"{Nome} [{Afinidade}] - {Descricao} Chefe: {NomeChefe}.";
    }
}

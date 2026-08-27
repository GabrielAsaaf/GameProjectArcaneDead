using ArcaneDead.Interfaces;
using ArcaneDead.Regras;

namespace ArcaneDead.Entidades;

/// <summary>
/// Base dos consumíveis do inventário; cada item define como altera o usuário,
/// o alvo ou o contexto do combate.
/// </summary>
public abstract class Item : IUsavel
{
    protected Item(string nome, string descricao)
    {
        Nome = nome;
        Descricao = descricao;
    }

    public string Nome { get; }
    public string Descricao { get; }

    public abstract ResultadoAcao Usar(
        Mago usuario,
        Personagem alvo,
        ContextoCombate contexto);

    public override string ToString()
    {
        return $"{Nome} - {Descricao}";
    }
}

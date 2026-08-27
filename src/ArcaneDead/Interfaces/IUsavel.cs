using ArcaneDead.Entidades;
using ArcaneDead.Regras;

namespace ArcaneDead.Interfaces;

public interface IUsavel
{
    string Nome { get; }
    ResultadoAcao Usar(Mago usuario, Personagem alvo, ContextoCombate contexto);
}

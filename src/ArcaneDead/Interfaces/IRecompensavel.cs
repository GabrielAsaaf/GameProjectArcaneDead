using ArcaneDead.Entidades;
using ArcaneDead.Regras;

namespace ArcaneDead.Interfaces;

public interface IRecompensavel
{
    IReadOnlyList<string> ConcederRecompensa(Mago mago, GeradorAleatorio aleatorio);
}

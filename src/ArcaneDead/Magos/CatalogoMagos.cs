using ArcaneDead.Entidades;

namespace ArcaneDead.Magos;

public static class CatalogoMagos
{
    public static IReadOnlyList<Mago> CriarTodos()
    {
        return [new Ignis(), new Nivor(), new Mortis()];
    }
}

namespace ArcaneDead.Enumeradores;

public enum Elemento
{
    Fogo,
    Gelo,
    Pestilencia,

    // Mantém compatibilidade com salvamentos e integrações da versão anterior.
    [Obsolete("Use Pestilencia, o nome canônico definido na bíblia narrativa.")]
    Necromancia = Pestilencia
}

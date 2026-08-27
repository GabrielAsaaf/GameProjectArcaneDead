namespace ArcaneDead.Regras;

public readonly record struct PosicaoMapa(int X, int Y)
{
    public PosicaoMapa Mover(int deslocamentoX, int deslocamentoY)
    {
        return new PosicaoMapa(X + deslocamentoX, Y + deslocamentoY);
    }
}

namespace ArcaneDead.Excecoes;

public sealed class RecursoInsuficienteException : Exception
{
    public RecursoInsuficienteException(string mensagem)
        : base(mensagem)
    {
    }
}

using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

public sealed record ResultadoAcao(
    string Mensagem,
    bool Sucesso,
    bool ConsomeTurno,
    int Dano,
    bool Critico,
    bool AlvoDerrotado,
    ResultadoBatalha ResultadoImediato)
{
    public static ResultadoAcao Concluida(
        string mensagem,
        int dano = 0,
        bool critico = false,
        bool alvoDerrotado = false)
    {
        return new ResultadoAcao(
            mensagem,
            true,
            true,
            dano,
            critico,
            alvoDerrotado,
            ResultadoBatalha.EmAndamento);
    }

    public static ResultadoAcao Recusada(string mensagem)
    {
        return new ResultadoAcao(
            mensagem,
            false,
            false,
            0,
            false,
            false,
            ResultadoBatalha.EmAndamento);
    }

    public static ResultadoAcao Encerrada(string mensagem, ResultadoBatalha resultado)
    {
        return new ResultadoAcao(mensagem, true, true, 0, false, false, resultado);
    }
}

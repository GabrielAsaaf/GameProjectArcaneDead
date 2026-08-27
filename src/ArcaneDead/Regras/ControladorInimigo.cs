using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Interfaces;

namespace ArcaneDead.Regras;

public sealed class ControladorInimigo : IControladorTurno
{
    private readonly Inimigo _inimigo;
    private readonly IApresentacaoCombate _apresentacao;

    public ControladorInimigo(Inimigo inimigo, IApresentacaoCombate apresentacao)
    {
        _inimigo = inimigo;
        _apresentacao = apresentacao;
    }

    public Personagem Personagem => _inimigo;

    public int PrioridadeDesempate => 0;

    public ResultadoAcao ExecutarTurno(ContextoTurno contexto)
    {
        foreach (string aviso in _inimigo.ObterAvisosDeFase())
        {
            _apresentacao.Narrar(aviso);
            contexto.Historico.RegistrarEvento(aviso);
        }

        TipoAcao escolha = _inimigo.DecidirAcao(contexto);
        ResultadoAcao resultado = escolha switch
        {
            TipoAcao.Habilidade => _inimigo.ExecutarHabilidadeEspecial(
                contexto.Mago,
                contexto.Combate),
            TipoAcao.Defender => _inimigo.Defender(0),
            _ => _inimigo.ExecutarAtaqueBasico(contexto.Mago, contexto.Combate)
        };
        _apresentacao.Narrar(resultado.Mensagem);
        contexto.Historico.RegistrarAcaoInimigo(resultado);
        return resultado;
    }
}

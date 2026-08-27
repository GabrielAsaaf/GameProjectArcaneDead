using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Interfaces;

namespace ArcaneDead.Regras;

public sealed class ControladorJogador : IControladorTurno
{
    private readonly Mago _mago;
    private readonly IApresentacaoCombate _apresentacao;

    public ControladorJogador(Mago mago, IApresentacaoCombate apresentacao)
    {
        _mago = mago;
        _apresentacao = apresentacao;
    }

    public Personagem Personagem => _mago;

    // Em empate de velocidade o mago age primeiro: a decisão do jogador é a
    // informação que ele tem para reagir, então o benefício da dúvida é dele.
    public int PrioridadeDesempate => 1;

    public ResultadoAcao ExecutarTurno(ContextoTurno contexto)
    {
        _mago.AvancarRecargas();
        _mago.RecuperarMana(_mago.RegeneracaoMana);

        while (true)
        {
            _apresentacao.ExibirEstado(contexto);
            ResultadoAcao resultado = ExecutarAcaoEscolhida(contexto);
            _apresentacao.Narrar(resultado.Mensagem);

            if (!resultado.ConsomeTurno)
            {
                continue;
            }

            contexto.Historico.RegistrarAcaoJogador(resultado);
            return resultado;
        }
    }

    private ResultadoAcao ExecutarAcaoEscolhida(ContextoTurno contexto)
    {
        return _apresentacao.SolicitarAcao() switch
        {
            TipoAcao.AtaqueBasico => _mago.ExecutarAtaqueBasico(
                contexto.Inimigo,
                contexto.Combate),
            TipoAcao.Habilidade => UsarHabilidade(contexto),
            TipoAcao.Defender => _mago.AssumirDefesa(),
            TipoAcao.Item => UsarItem(contexto),
            TipoAcao.Fugir => TentarFugir(contexto),
            _ => ResultadoAcao.Recusada("Ação inválida. Tente novamente.")
        };
    }

    private ResultadoAcao UsarHabilidade(ContextoTurno contexto)
    {
        int indice = _apresentacao.SolicitarHabilidade(_mago.Habilidades);
        return _mago.ExecutarHabilidade(indice, contexto.Inimigo, contexto.Combate);
    }

    private ResultadoAcao UsarItem(ContextoTurno contexto)
    {
        if (_mago.Inventario.Count == 0)
        {
            return ResultadoAcao.Recusada("O inventário está vazio. O turno não foi gasto.");
        }

        int indice = _apresentacao.SolicitarItem(_mago.Inventario);

        if (indice < 0 || indice >= _mago.Inventario.Count)
        {
            return ResultadoAcao.Recusada("Item inválido. O turno não foi gasto.");
        }

        Item item = _mago.Inventario[indice];
        ResultadoAcao resultado = item.Usar(_mago, contexto.Inimigo, contexto.Combate);

        if (resultado.Sucesso)
        {
            _mago.RegistrarAcaoNaoDefensiva();
            _mago.RemoverItem(item);
        }

        return resultado;
    }

    private ResultadoAcao TentarFugir(ContextoTurno contexto)
    {
        _mago.RegistrarAcaoNaoDefensiva();

        if (contexto.Combate.Aleatorio.TestarChance(Game.ConfiguracaoJogo.ChanceFuga))
        {
            return ResultadoAcao.Encerrada(
                $"{_mago.Nome} rompe o cerco e foge da batalha.",
                ResultadoBatalha.Fuga);
        }

        return ResultadoAcao.Concluida(
            $"{_mago.Nome} tenta fugir, mas os mortos bloqueiam a passagem.");
    }
}

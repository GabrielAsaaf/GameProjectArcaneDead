using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Game;
using ArcaneDead.Interfaces;

namespace ArcaneDead.Regras;

/// <summary>
/// Executa uma batalha por rodadas, ordena participantes por iniciativa e
/// centraliza a determinação de vitória, derrota ou encerramento imediato.
/// </summary>
public sealed class MotorTurnos
{
    private readonly GeradorAleatorio _aleatorio;
    private readonly IApresentacaoCombate _apresentacao;
    private readonly HistoricoPartida _historico;

    public MotorTurnos(
        GeradorAleatorio aleatorio,
        IApresentacaoCombate apresentacao,
        HistoricoPartida historico)
    {
        _aleatorio = aleatorio;
        _apresentacao = apresentacao;
        _historico = historico;
    }

    public ResultadoBatalha Executar(Mago mago, Inimigo inimigo)
    {
        ContextoCombate combate = new(new ServicoCombate(_aleatorio), _aleatorio);
        List<IControladorTurno> controladores =
        [
            new ControladorJogador(mago, _apresentacao),
            new ControladorInimigo(inimigo, _apresentacao)
        ];

        for (int rodada = 1; rodada <= ConfiguracaoJogo.MaximoRodadasBatalha; rodada++)
        {
            ResultadoBatalha resultado = ExecutarRodada(
                mago,
                inimigo,
                rodada,
                combate,
                controladores);

            if (resultado != ResultadoBatalha.EmAndamento)
            {
                return resultado;
            }
        }

        return DeterminarResultado(mago, inimigo, ConfiguracaoJogo.MaximoRodadasBatalha + 1);
    }

    private ResultadoBatalha ExecutarRodada(
        Mago mago,
        Inimigo inimigo,
        int rodada,
        ContextoCombate combate,
        IReadOnlyList<IControladorTurno> controladores)
    {
        _historico.RegistrarRodada(rodada);
        ContextoTurno contexto = new(mago, inimigo, rodada, combate, _historico);
        IEnumerable<IControladorTurno> ordem = controladores
            .OrderByDescending(controlador => controlador.Personagem.Velocidade)
            .ThenByDescending(controlador => controlador.PrioridadeDesempate);

        foreach (IControladorTurno controlador in ordem)
        {
            ResultadoBatalha resultado = ExecutarTurno(controlador, contexto);

            if (resultado != ResultadoBatalha.EmAndamento)
            {
                return resultado;
            }
        }

        return DeterminarResultado(mago, inimigo, rodada);
    }

    private ResultadoBatalha ExecutarTurno(
        IControladorTurno controlador,
        ContextoTurno contexto)
    {
        NarrarInicioTurno(controlador.Personagem);
        ResultadoBatalha resultado = DeterminarResultado(
            contexto.Mago,
            contexto.Inimigo,
            contexto.Rodada);

        if (resultado != ResultadoBatalha.EmAndamento)
        {
            return resultado;
        }

        if (controlador.Personagem.EstaAtordoado)
        {
            controlador.Personagem.FinalizarTurno();
            return DeterminarResultado(contexto.Mago, contexto.Inimigo, contexto.Rodada);
        }

        ResultadoAcao acao = controlador.ExecutarTurno(contexto);
        controlador.Personagem.FinalizarTurno();
        return acao.ResultadoImediato != ResultadoBatalha.EmAndamento
            ? acao.ResultadoImediato
            : DeterminarResultado(contexto.Mago, contexto.Inimigo, contexto.Rodada);
    }

    private void NarrarInicioTurno(Personagem personagem)
    {
        foreach (string mensagem in personagem.IniciarTurno())
        {
            _apresentacao.Narrar(mensagem);
            _historico.RegistrarEvento(mensagem);
        }
    }

    private static ResultadoBatalha DeterminarResultado(
        Mago mago,
        Inimigo inimigo,
        int rodada)
    {
        if (!mago.EstaVivo || rodada > ConfiguracaoJogo.MaximoRodadasBatalha)
        {
            return ResultadoBatalha.Derrota;
        }

        return inimigo.EstaVivo
            ? ResultadoBatalha.EmAndamento
            : ResultadoBatalha.Vitoria;
    }
}

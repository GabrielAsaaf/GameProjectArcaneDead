using System.Diagnostics;
using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Game;
using ArcaneDead.Interfaces;
using ArcaneDead.Mapas;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Regras;

/// <summary>
/// Orquestra exploração, encontros, recompensas, descanso e resultado final,
/// preservando o mesmo mago durante toda a jornada.
/// </summary>
public sealed class Campanha
{
    private readonly GeradorAleatorio _aleatorio;
    private readonly IApresentacaoCombate _combate;
    private readonly IApresentacaoCampanha _apresentacao;

    public Campanha(
        GeradorAleatorio aleatorio,
        IApresentacaoCombate combate,
        IApresentacaoCampanha apresentacao)
    {
        _aleatorio = aleatorio;
        _combate = combate;
        _apresentacao = apresentacao;
    }

    public ResultadoPartida Executar(
        string nomeJogador,
        Mago mago,
        MapaJogo mapa,
        NivelDificuldade dificuldade,
        HistoricoPartida historico)
    {
        Stopwatch cronometro = Stopwatch.StartNew();
        IReadOnlyList<Inimigo> inimigos = FabricaInimigos.CriarCampanha(mapa, dificuldade);
        ResultadoBatalha resultado = PercorrerEtapas(mago, mapa, inimigos, historico);
        cronometro.Stop();
        return CriarResultado(
            nomeJogador,
            mago,
            mapa,
            dificuldade,
            historico,
            cronometro.Elapsed,
            resultado);
    }

    private ResultadoBatalha PercorrerEtapas(
        Mago mago,
        MapaJogo mapa,
        IReadOnlyList<Inimigo> inimigos,
        HistoricoPartida historico)
    {
        MapaExploracao exploracao = new(mapa, inimigos.Count);

        for (int indice = 0; indice < inimigos.Count; indice++)
        {
            ResultadoBatalha resultado = ExecutarEtapa(
                mago,
                mapa,
                exploracao,
                inimigos[indice],
                indice,
                inimigos.Count,
                historico);

            if (resultado != ResultadoBatalha.Vitoria)
            {
                return resultado;
            }
        }

        return ResultadoBatalha.Vitoria;
    }

    private ResultadoBatalha ExecutarEtapa(
        Mago mago,
        MapaJogo mapa,
        MapaExploracao exploracao,
        Inimigo inimigo,
        int indice,
        int total,
        HistoricoPartida historico)
    {
        ExplorarAteEncontro(exploracao, mago, inimigo, indice, total);
        _apresentacao.ExibirInicioEtapa(mapa, mago, inimigo, indice + 1, total);
        MotorTurnos motor = new(_aleatorio, _combate, historico);
        ResultadoBatalha resultado = motor.Executar(mago, inimigo);
        IReadOnlyList<string> recompensas = ProcessarFimEtapa(
            resultado,
            mago,
            inimigo,
            indice,
            total,
            historico);

        if (resultado == ResultadoBatalha.Vitoria)
        {
            exploracao.ConcluirEncontro();
        }

        _apresentacao.ExibirFimEtapa(resultado, recompensas);
        return resultado;
    }

    private void ExplorarAteEncontro(
        MapaExploracao mapa,
        Mago mago,
        Inimigo inimigo,
        int indice,
        int total)
    {
        if (_apresentacao is not IApresentacaoExploracao apresentacao)
        {
            return;
        }

        mapa.AtivarEncontro(indice);
        string mensagem = $"Siga o pulso arcano e localize {inimigo.Nome}.";

        while (!mapa.EstaNoEncontro())
        {
            apresentacao.ExibirExploracao(
                mapa,
                mago,
                inimigo,
                indice + 1,
                total,
                mensagem);
            ComandoExploracao comando = apresentacao.SolicitarComandoExploracao();

            if (comando == ComandoExploracao.Status)
            {
                apresentacao.ExibirStatusExploracao(mago, mapa);
                mensagem = "O Códice foi fechado. A caçada continua.";
                continue;
            }

            ResultadoMovimento movimento = mapa.Mover(comando);
            mensagem = movimento.Mensagem;
        }

        apresentacao.ExibirExploracao(
            mapa,
            mago,
            inimigo,
            indice + 1,
            total,
            "ENCONTRO! A arena de combate está sendo invocada.");
    }

    private IReadOnlyList<string> ProcessarFimEtapa(
        ResultadoBatalha resultado,
        Mago mago,
        Inimigo inimigo,
        int indice,
        int total,
        HistoricoPartida historico)
    {
        if (resultado != ResultadoBatalha.Vitoria)
        {
            return [];
        }

        historico.RegistrarInimigoDerrotado();
        List<string> mensagens = inimigo.ConcederRecompensa(mago, _aleatorio).ToList();
        AdicionarBauAntesDoChefe(mago, indice, total, mensagens);
        AplicarDescanso(mago, indice, total, mensagens);
        mensagens.ForEach(historico.RegistrarEvento);
        return mensagens;
    }

    private void AdicionarBauAntesDoChefe(
        Mago mago,
        int indice,
        int total,
        List<string> mensagens)
    {
        if (indice == total - 2)
        {
            mensagens.AddRange(new BauArcano().ConcederRecompensa(mago, _aleatorio));
        }
    }

    private static void AplicarDescanso(
        Mago mago,
        int indice,
        int total,
        List<string> mensagens)
    {
        if (indice < total - 1)
        {
            mago.DescansarEntreEtapas();
            mensagens.Add("Descanso: parte da vida e da mana foi restaurada.");
        }
    }

    private static ResultadoPartida CriarResultado(
        string nomeJogador,
        Mago mago,
        MapaJogo mapa,
        NivelDificuldade dificuldade,
        HistoricoPartida historico,
        TimeSpan tempo,
        ResultadoBatalha resultado)
    {
        int pontos = Math.Max(
            0,
            (historico.InimigosDerrotados * PontosPorInimigo) +
            (historico.DanoTotalCausado * PontosPorDano) -
            (historico.DanoTotalRecebido * PenalidadePorDanoRecebido) +
            (resultado == ResultadoBatalha.Vitoria ? BonusVitoria : 0));
        return new ResultadoPartida(
            nomeJogador,
            mago.Nome,
            mapa.Nome,
            dificuldade,
            historico.InimigosDerrotados,
            historico.DanoTotalCausado,
            historico.DanoTotalRecebido,
            historico.MaiorGolpe,
            historico.Rodadas,
            tempo,
            pontos,
            resultado);
    }
}

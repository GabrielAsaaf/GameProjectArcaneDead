using System.Collections.Generic;
using System.Linq;
using ArcaneDead.Apresentacao;
using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Mapas;
using ArcaneDead.Regras;
using ArcaneDead.Servicos;

namespace ArcaneDead.Game;

/// <summary>
/// Raiz de composição do executável de Console: liga apresentação, persistência,
/// seleção no lobby e execução da campanha do domínio.
/// </summary>
public sealed class Jogo
{
    private readonly ApresentacaoConsole _apresentacao = new ApresentacaoConsole();

    private readonly ServicoProgresso _servicoProgresso = new ServicoProgresso();

    private readonly GeradorAleatorio _aleatorio = new GeradorAleatorio();

    public IReadOnlyList<string> Argumentos { get; }

    public Jogo(string[] argumentos)
    {
        Argumentos = argumentos.ToArray();
    }

    public void Iniciar()
    {
        _apresentacao.PrepararTerminal();
        _apresentacao.ExibirCarregamento();
        ProgressoJogador progresso = _servicoProgresso.Carregar();
        string nome = _apresentacao.SolicitarNome(progresso.NomeJogador);
        progresso.AtualizarNome(nome);
        _servicoProgresso.Salvar(progresso);
        if (progresso.Partidas == 0)
        {
            _apresentacao.ExibirPrologo();
        }
        ExecutarLobby(progresso, _servicoProgresso.UltimoAviso);
    }

    private void ExecutarLobby(ProgressoJogador progresso, string avisoInicial)
    {
        string aviso = avisoInicial;
        bool executando = true;
        while (executando)
        {
            int opcao = _apresentacao.ExibirMenu(progresso, aviso);
            aviso = string.Empty;
            executando = ProcessarOpcao(opcao, progresso, ref aviso);
        }
    }

    private bool ProcessarOpcao(int opcao, ProgressoJogador progresso, ref string aviso)
    {
        switch (opcao)
        {
        case 1:
            IniciarNovaJornada(progresso, ref aviso);
            return true;
        case 2:
            _apresentacao.ExibirUltimoResultado(progresso.UltimoResultado);
            return true;
        case 3:
            _apresentacao.ExibirCreditos();
            return true;
        case 4:
            AlterarNome(progresso, ref aviso);
            return true;
        default:
            return false;
        }
    }

    private void IniciarNovaJornada(ProgressoJogador progresso, ref string aviso)
    {
        Mago mago = _apresentacao.SelecionarMago();
        MapaJogo mapa = _apresentacao.SelecionarMapa();
        NivelDificuldade dificuldade = _apresentacao.SelecionarDificuldade();
        HistoricoPartida historico = new HistoricoPartida();
        Campanha campanha = new Campanha(_aleatorio, _apresentacao, _apresentacao);
        ResultadoPartida resultado = campanha.Executar(progresso.NomeJogador, mago, mapa, dificuldade, historico);
        progresso.RegistrarPartida(resultado);
        aviso = (_servicoProgresso.Salvar(progresso) ? "Progresso salvo com sucesso." : _servicoProgresso.UltimoAviso);
        _apresentacao.ExibirResultadoFinal(resultado, historico);
    }

    private void AlterarNome(ProgressoJogador progresso, ref string aviso)
    {
        string nome = _apresentacao.SolicitarNome(progresso.NomeJogador);
        progresso.AtualizarNome(nome);
        aviso = (_servicoProgresso.Salvar(progresso) ? "Nome atualizado e salvo." : _servicoProgresso.UltimoAviso);
    }
}

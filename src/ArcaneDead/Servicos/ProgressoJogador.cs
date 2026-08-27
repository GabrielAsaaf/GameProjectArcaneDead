using System.Text.Json.Serialization;
using ArcaneDead.Game;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Servicos;

public sealed class ProgressoJogador
{
    public ProgressoJogador()
        : this("Andarilho", 0, 0, 0, null)
    {
    }

    [JsonConstructor]
    public ProgressoJogador(
        string nomeJogador,
        int partidas,
        int vitorias,
        int fragmentosArcanos,
        ResultadoPartida? ultimoResultado)
    {
        NomeJogador = string.IsNullOrWhiteSpace(nomeJogador) ? "Andarilho" : nomeJogador.Trim();
        Partidas = Math.Max(0, partidas);
        Vitorias = Math.Clamp(vitorias, 0, Partidas);
        FragmentosArcanos = Math.Max(0, fragmentosArcanos);
        UltimoResultado = ultimoResultado;
    }

    public string NomeJogador { get; private set; }
    public int Partidas { get; private set; }
    public int Vitorias { get; private set; }
    public int FragmentosArcanos { get; private set; }
    public ResultadoPartida? UltimoResultado { get; private set; }

    public void AtualizarNome(string nome)
    {
        if (!string.IsNullOrWhiteSpace(nome))
        {
            NomeJogador = nome.Trim();
        }
    }

    public void RegistrarPartida(ResultadoPartida resultado)
    {
        Partidas++;
        Vitorias += resultado.Vitoria ? 1 : 0;
        FragmentosArcanos += Math.Max(1, resultado.Pontuacao / DivisorFragmentos);
        UltimoResultado = resultado;
    }

    public override string ToString()
    {
        return $"{NomeJogador} | Partidas {Partidas} | Vitórias {Vitorias} | Fragmentos {FragmentosArcanos}";
    }
}

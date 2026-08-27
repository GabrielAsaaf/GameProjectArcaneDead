using ArcaneDead.Entidades;

namespace ArcaneDead.Regras;

public sealed class HistoricoPartida
{
    private readonly List<string> _eventos = [];

    public IReadOnlyList<string> Eventos => _eventos.AsReadOnly();
    public int DanoTotalCausado { get; private set; }
    public int DanoTotalRecebido { get; private set; }
    public int MaiorGolpe { get; private set; }
    public int InimigosDerrotados { get; private set; }
    public int Rodadas { get; private set; }

    public void RegistrarAcaoJogador(ResultadoAcao resultado)
    {
        DanoTotalCausado += resultado.Dano;
        MaiorGolpe = Math.Max(MaiorGolpe, resultado.Dano);
        RegistrarEvento(resultado.Mensagem);
    }

    public void RegistrarAcaoInimigo(ResultadoAcao resultado)
    {
        DanoTotalRecebido += resultado.Dano;
        RegistrarEvento(resultado.Mensagem);
    }

    public void RegistrarEvento(string mensagem)
    {
        _eventos.Add(mensagem);
    }

    public void RegistrarRodada(int rodada)
    {
        Rodadas = Math.Max(Rodadas, rodada);
    }

    public void RegistrarInimigoDerrotado()
    {
        InimigosDerrotados++;
    }
}

using ArcaneDead.Enumeradores;

namespace ArcaneDead.Entidades;

/// <summary>
/// Base de todos os participantes do combate; protege vida e atributos e coordena
/// defesa temporária e efeitos de estado sem depender de qualquer interface visual.
/// </summary>
public abstract class Personagem
{
    private readonly List<EfeitoEstado> _efeitos = new List<EfeitoEstado>();
    private int _vida;
    private int _vidaMaxima;
    private int _forca;
    private int _defesa;
    private bool _defendendo;
    private double _reducaoTemporaria;
    private int _defesasConsecutivas;

    protected Personagem(
        string nome,
        int vidaMaxima,
        int forca,
        int defesa,
        int velocidade,
        Elemento elemento,
        double chanceCritica,
        double chanceEsquiva)
    {
        Nome = nome;
        _vidaMaxima = Math.Max(1, vidaMaxima);
        _vida = _vidaMaxima;
        _forca = Math.Max(0, forca);
        _defesa = Math.Max(0, defesa);
        Velocidade = Math.Max(1, velocidade);
        Elemento = elemento;
        ChanceCritica = Math.Clamp(chanceCritica, 0, 0.75);
        ChanceEsquiva = Math.Clamp(chanceEsquiva, 0, 0.60);
    }

    public string Nome { get; }
    public int Vida => _vida;
    public int VidaMaxima => _vidaMaxima;
    public int Forca => _forca;
    public int Defesa => _defesa;
    public int Velocidade { get; protected set; }
    public Elemento Elemento { get; }
    public double ChanceCritica { get; protected set; }
    public double ChanceEsquiva { get; protected set; }
    public bool EstaVivo => _vida > 0;
    public bool EstaDefendendo => _defendendo;
    public bool EstaAtordoado => _efeitos.Any(efeito => efeito.ImpedeAcao);
    public IReadOnlyList<EfeitoEstado> EfeitosAtivos => _efeitos.AsReadOnly();

    public abstract int CalcularBonusDeAcao(Elemento elemento, Personagem alvo);

    public int ReceberDano(int quantidade)
    {
        return ReceberDano(quantidade, false);
    }

    public int ReceberDano(int quantidade, bool ignorarDefesaTemporaria)
    {
        int dano = Math.Max(0, quantidade);

        if (_defendendo && !ignorarDefesaTemporaria)
        {
            dano = Math.Max(1, (int)Math.Round(dano * (1 - _reducaoTemporaria)));
        }

        int vidaAnterior = _vida;
        _vida = Math.Clamp(_vida - dano, 0, _vidaMaxima);
        return vidaAnterior - _vida;
    }

    public int RecuperarVida(int quantidade)
    {
        int vidaAnterior = _vida;
        _vida = Math.Clamp(_vida + Math.Max(0, quantidade), 0, _vidaMaxima);
        return _vida - vidaAnterior;
    }

    public ResultadoAcao Defender(int manaRecuperada)
    {
        _defesasConsecutivas++;
        _reducaoTemporaria = Game.ConfiguracaoJogo.ReducaoDefesaInicial /
            _defesasConsecutivas;
        _defendendo = true;
        return ResultadoAcao.Concluida(
            $"{Nome} ergue uma barreira: redução de {_reducaoTemporaria:P0} e recupera {manaRecuperada} de mana.");
    }

    public void RegistrarAcaoNaoDefensiva()
    {
        _defesasConsecutivas = 0;
    }

    public void AdicionarEfeito(EfeitoEstado efeito)
    {
        _efeitos.Add(efeito);
    }

    public IReadOnlyList<string> IniciarTurno()
    {
        List<string> mensagens = EncerrarDefesaAnterior();
        mensagens.AddRange(_efeitos.Select(efeito => efeito.AplicarNoInicio(this)));
        return mensagens.Where(mensagem => mensagem.Length > 0).ToArray();
    }

    public void FinalizarTurno()
    {
        foreach (EfeitoEstado efeito in _efeitos)
        {
            efeito.DecrementarDuracao();
        }

        _efeitos.RemoveAll(efeito => efeito.Expirou);
    }

    public void AumentarAtributos(int vida, int forca, int defesa)
    {
        _vidaMaxima += Math.Max(0, vida);
        _vida += Math.Max(0, vida);
        _forca += Math.Max(0, forca);
        _defesa += Math.Max(0, defesa);
    }

    public override string ToString()
    {
        return $"{Nome} | Vida {Vida}/{VidaMaxima} | Força {Forca} | Defesa {Defesa} | {Elemento}";
    }

    private List<string> EncerrarDefesaAnterior()
    {
        if (!_defendendo)
        {
            return [];
        }

        _defendendo = false;
        _reducaoTemporaria = 0;
        return [$"A barreira defensiva de {Nome} se dissipou."];
    }
}

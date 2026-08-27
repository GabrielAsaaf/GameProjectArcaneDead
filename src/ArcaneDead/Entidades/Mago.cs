using ArcaneDead.Enumeradores;
using ArcaneDead.Excecoes;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Entidades;

/// <summary>
/// Participante controlado pelo jogador, responsável por mana, habilidades,
/// inventário e progressão entre os encontros da campanha.
/// </summary>
public abstract class Mago : Personagem
{
    private readonly List<Habilidade> _habilidades = [];
    private readonly List<Item> _inventario = [];
    private int _mana;
    private int _manaMaxima;
    private int _experiencia;

    protected Mago(
        string nome,
        string historia,
        string estilo,
        int vidaMaxima,
        int manaMaxima,
        int forca,
        int defesa,
        int velocidade,
        Elemento elemento,
        double chanceCritica,
        double chanceEsquiva,
        int regeneracaoMana)
        : base(nome, vidaMaxima, forca, defesa, velocidade, elemento, chanceCritica, chanceEsquiva)
    {
        Historia = historia;
        Estilo = estilo;
        _manaMaxima = Math.Max(1, manaMaxima);
        _mana = _manaMaxima;
        RegeneracaoMana = Math.Max(0, regeneracaoMana);
    }

    public string Historia { get; }
    public string Estilo { get; }
    public int Mana => _mana;
    public int ManaMaxima => _manaMaxima;
    public int RegeneracaoMana { get; }
    public int Nivel { get; private set; } = 1;
    public int Experiencia => _experiencia;
    public int ExperienciaProximoNivel => Nivel >= NivelMaximo
        ? 0
        : CalcularExperienciaNecessaria(Nivel);
    public IReadOnlyList<Habilidade> Habilidades => _habilidades.AsReadOnly();
    public IReadOnlyList<Item> Inventario => _inventario.AsReadOnly();

    public ResultadoAcao ExecutarAtaqueBasico(Personagem alvo, ContextoCombate contexto)
    {
        RegistrarAcaoNaoDefensiva();
        return contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Rajada Arcana",
            DanoBaseAtaqueMago,
            Elemento);
    }

    public ResultadoAcao ExecutarHabilidade(
        int indice,
        Personagem alvo,
        ContextoCombate contexto)
    {
        if (indice < 0 || indice >= _habilidades.Count)
        {
            return ResultadoAcao.Recusada("Habilidade inválida. O turno não foi gasto.");
        }

        RegistrarAcaoNaoDefensiva();
        return _habilidades[indice].Usar(this, alvo, contexto);
    }

    public ResultadoAcao AssumirDefesa()
    {
        int manaAnterior = _mana;
        RecuperarMana(Game.ConfiguracaoJogo.ManaRecuperadaAoDefender);
        return Defender(_mana - manaAnterior);
    }

    public void ConsumirMana(int quantidade)
    {
        int custo = Math.Max(0, quantidade);

        if (_mana < custo)
        {
            throw new RecursoInsuficienteException(
                $"{Nome} precisa de {custo} de mana, mas possui {_mana}.");
        }

        _mana -= custo;
    }

    public int RecuperarMana(int quantidade)
    {
        int manaAnterior = _mana;
        _mana = Math.Clamp(_mana + Math.Max(0, quantidade), 0, _manaMaxima);
        return _mana - manaAnterior;
    }

    public IReadOnlyList<string> ReceberExperiencia(int quantidade)
    {
        List<string> mensagens = [];
        if (Nivel >= NivelMaximo)
        {
            return [$"{Nome} já alcançou o nível máximo {NivelMaximo}."];
        }

        _experiencia += Math.Max(0, quantidade);

        while (Nivel < NivelMaximo && _experiencia >= ExperienciaProximoNivel)
        {
            _experiencia -= ExperienciaProximoNivel;
            SubirNivel();
            mensagens.Add(
                $"{Nome} alcançou o nível {Nivel}: +{VidaPorNivel} Vida, " +
                $"+{ForcaPorNivel} Força, +{DefesaPorNivel} Defesa.");
        }

        if (Nivel >= NivelMaximo)
        {
            _experiencia = 0;
        }

        return mensagens;
    }

    public void AdicionarHabilidade(Habilidade habilidade)
    {
        _habilidades.Add(habilidade);
    }

    public void AdicionarItem(Item item)
    {
        _inventario.Add(item);
    }

    public void RemoverItem(Item item)
    {
        _inventario.Remove(item);
    }

    public void AvancarRecargas()
    {
        _habilidades.ForEach(habilidade => habilidade.AvancarRecarga());
    }

    public void DescansarEntreEtapas()
    {
        RecuperarVida(Game.ConfiguracaoJogo.VidaRecuperadaEntreEtapas);
        RecuperarMana(Game.ConfiguracaoJogo.ManaRecuperadaEntreEtapas);
    }

    public override string ToString()
    {
        return $"{base.ToString()} | Mana {Mana}/{ManaMaxima} | Nível {Nivel} | {Estilo}";
    }

    private static int CalcularExperienciaNecessaria(int nivel)
    {
        int nivelAtual = Math.Clamp(nivel, 1, NivelMaximo);
        return ExperienciaBaseNivel +
               (CrescimentoQuadraticoNivel * nivelAtual * nivelAtual);
    }

    private void SubirNivel()
    {
        Nivel++;
        AumentarAtributos(VidaPorNivel, ForcaPorNivel, DefesaPorNivel);
        _manaMaxima += ManaPorNivel;
        _mana = _manaMaxima;
    }
}

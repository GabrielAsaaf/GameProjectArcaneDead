using ArcaneDead.Enumeradores;
using ArcaneDead.Excecoes;
using ArcaneDead.Interfaces;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Entidades;

/// <summary>
/// Ação configurável de um mago, com dano, custo de mana, recarga e aplicação
/// opcional de um efeito de estado.
/// </summary>
public sealed class Habilidade : IUsavel
{
    private int _recargaAtual;

    public Habilidade(
        string nome,
        Elemento elemento,
        int danoBase,
        int custoMana,
        int recarga,
        string descricao)
        : this(nome, elemento, danoBase, custoMana, recarga, descricao, null, 0, 0)
    {
    }

    public Habilidade(
        string nome,
        Elemento elemento,
        int danoBase,
        int custoMana,
        int recarga,
        string descricao,
        TipoEstado? estado,
        double chanceEstado,
        int duracaoEstado)
    {
        Nome = nome;
        Elemento = elemento;
        DanoBase = Math.Max(1, danoBase);
        CustoMana = Math.Max(0, custoMana);
        RecargaMaxima = Math.Max(0, recarga);
        Descricao = descricao;
        Estado = estado;
        ChanceEstado = Math.Clamp(chanceEstado, 0, 1);
        DuracaoEstado = Math.Max(0, duracaoEstado);
    }

    public string Nome { get; }
    public Elemento Elemento { get; }
    public int DanoBase { get; }
    public int CustoMana { get; }
    public int RecargaMaxima { get; }
    public int RecargaAtual => _recargaAtual;
    public string Descricao { get; }
    public TipoEstado? Estado { get; }
    public double ChanceEstado { get; }
    public int DuracaoEstado { get; }
    public bool EstaDisponivel => _recargaAtual == 0;

    public ResultadoAcao Usar(Mago usuario, Personagem alvo, ContextoCombate contexto)
    {
        ResultadoAcao? falha = ValidarUso(usuario);

        if (falha is not null)
        {
            return falha;
        }

        ResultadoAcao resultado = contexto.ServicoCombate.ExecutarAtaque(
            usuario,
            alvo,
            Nome,
            DanoBase,
            Elemento);
        _recargaAtual = RecargaMaxima;
        return AplicarEstadoSePossivel(resultado, alvo, contexto.Aleatorio);
    }

    private ResultadoAcao? ValidarUso(Mago usuario)
    {
        if (!EstaDisponivel)
        {
            return ResultadoAcao.Recusada(
                $"{Nome} estará disponível em {_recargaAtual} rodada(s). O turno não foi gasto.");
        }

        try
        {
            usuario.ConsumirMana(CustoMana);
            return null;
        }
        catch (RecursoInsuficienteException excecao)
        {
            return ResultadoAcao.Recusada($"{excecao.Message} O turno não foi gasto.");
        }
    }

    public void AvancarRecarga()
    {
        _recargaAtual = Math.Max(0, _recargaAtual - 1);
    }

    public override string ToString()
    {
        string recarga = EstaDisponivel ? "pronta" : $"recarga {_recargaAtual}";
        return $"{Nome} [{Elemento}] Dano {DanoBase}, Mana {CustoMana}, {recarga} - {Descricao}";
    }

    private ResultadoAcao AplicarEstadoSePossivel(
        ResultadoAcao resultado,
        Personagem alvo,
        GeradorAleatorio aleatorio)
    {
        if (Estado is null || resultado.Dano == 0 || !alvo.EstaVivo ||
            !aleatorio.TestarChance(ChanceEstado))
        {
            return resultado;
        }

        EfeitoEstado efeito = CriarEfeito(Estado.Value);
        alvo.AdicionarEfeito(efeito);
        return resultado with { Mensagem = $"{resultado.Mensagem} {alvo.Nome} recebeu {efeito.Tipo}." };
    }

    private EfeitoEstado CriarEfeito(TipoEstado tipo)
    {
        int danoPeriodico = Math.Max(DanoPeriodicoMinimo, DanoBase / DivisorDanoPeriodico);
        return tipo switch
        {
            TipoEstado.Queimadura => new Queimadura(danoPeriodico, DuracaoEstado),
            TipoEstado.Veneno => new Veneno(danoPeriodico, DuracaoEstado),
            TipoEstado.Regeneracao => new Regeneracao(danoPeriodico, DuracaoEstado),
            _ => new Atordoamento(DuracaoEstado)
        };
    }
}

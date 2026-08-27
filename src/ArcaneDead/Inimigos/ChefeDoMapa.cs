using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Mapas;
using ArcaneDead.Regras;
using static ArcaneDead.Game.BalanceamentoJogo;

namespace ArcaneDead.Inimigos;

public sealed class ChefeDoMapa : Inimigo
{
    private FaseChefe _fase = FaseChefe.ArquimagoCorrompido;
    private string? _avisoPendente;

    public ChefeDoMapa(MapaJogo mapa, double vida = 1, double dano = 1)
        : base(
            mapa.NomeChefe,
            (int)Math.Round(VidaChefe * vida),
            (int)Math.Round(ForcaChefe * dano),
            DefesaChefe,
            VelocidadeChefe,
            mapa.Afinidade,
            CriticoChefe,
            EsquivaChefe,
            ExperienciaChefe)
    {
        FocoArcano = FocoChefe;
    }

    public int FocoArcano { get; }
    public FaseChefe Fase => _fase;
    public override bool EhChefe => true;

    public override int CalcularBonusDeAcao(Elemento elemento, Personagem alvo)
    {
        return FocoArcano * (int)_fase;
    }

    public override TipoAcao DecidirAcao(ContextoTurno contexto)
    {
        AtualizarFase();
        double chanceEspecial = _fase switch
        {
            FaseChefe.ArquimagoCorrompido => EspecialFaseUm,
            FaseChefe.SenhorDosMortos => EspecialFaseDois,
            _ => EspecialFaseTres
        };

        if (_fase == FaseChefe.SenhorDosMortos &&
            !EstaDefendendo &&
            contexto.Combate.Aleatorio.TestarChance(DefesaFaseDois))
        {
            return TipoAcao.Defender;
        }

        return contexto.Combate.Aleatorio.TestarChance(chanceEspecial)
            ? TipoAcao.Habilidade
            : TipoAcao.AtaqueBasico;
    }

    public override ResultadoAcao ExecutarHabilidadeEspecial(
        Mago alvo,
        ContextoCombate contexto)
    {
        RegistrarAcaoNaoDefensiva();
        return _fase switch
        {
            FaseChefe.ArquimagoCorrompido => LancarExplosao(alvo, contexto),
            FaseChefe.SenhorDosMortos => LancarTempestade(alvo, contexto),
            _ => LancarColapso(alvo, contexto)
        };
    }

    public override IReadOnlyList<string> ObterAvisosDeFase()
    {
        AtualizarFase();

        if (_avisoPendente is null)
        {
            return [];
        }

        string aviso = _avisoPendente;
        _avisoPendente = null;
        return [aviso];
    }

    private void AtualizarFase()
    {
        double proporcao = (double)Vida / VidaMaxima;

        if (proporcao <= LimiteFaseTres && _fase != FaseChefe.CoracaoArcano)
        {
            _fase = FaseChefe.CoracaoArcano;
            RecuperarVida(CuraFaseTres);
            _avisoPendente = "FASE 3 - CORAÇÃO ARCANO: o chefe se cura e passa a agir duas vezes.";
        }
        else if (proporcao <= LimiteFaseDois && _fase == FaseChefe.ArquimagoCorrompido)
        {
            _fase = FaseChefe.SenhorDosMortos;
            _avisoPendente = "FASE 2 - SENHOR DOS MORTOS: maldições e barreiras foram despertadas.";
        }
    }

    private ResultadoAcao LancarExplosao(Mago alvo, ContextoCombate contexto)
    {
        ResultadoAcao resultado = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Explosão Corrompida",
            DanoExplosao,
            Elemento);

        if (resultado.Dano > 0 &&
            contexto.Aleatorio.TestarChance(ChanceAtordoarChefe) &&
            alvo.EstaVivo)
        {
            alvo.AdicionarEfeito(new Atordoamento(1));
            return resultado with { Mensagem = $"{resultado.Mensagem} O impacto atordoou {alvo.Nome}." };
        }

        return resultado;
    }

    private ResultadoAcao LancarTempestade(Mago alvo, ContextoCombate contexto)
    {
        ResultadoAcao resultado = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Tempestade de Almas",
            DanoTempestade,
            Elemento.Pestilencia);

        if (resultado.Dano > 0 && alvo.EstaVivo)
        {
            alvo.AdicionarEfeito(new Veneno(DanoVenenoChefe, DuracaoVenenoChefe));
        }

        return resultado;
    }

    private ResultadoAcao LancarColapso(Mago alvo, ContextoCombate contexto)
    {
        ResultadoAcao primeiro = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Colapso Arcano",
            DanoColapso,
            Elemento);

        if (!alvo.EstaVivo)
        {
            return primeiro;
        }

        ResultadoAcao segundo = contexto.ServicoCombate.ExecutarAtaque(
            this,
            alvo,
            "Explosão do Coração",
            DanoExplosaoCoracao,
            Elemento.Pestilencia);
        return ResultadoAcao.Concluida(
            $"{primeiro.Mensagem} {segundo.Mensagem}",
            primeiro.Dano + segundo.Dano,
            primeiro.Critico || segundo.Critico,
            segundo.AlvoDerrotado);
    }
}

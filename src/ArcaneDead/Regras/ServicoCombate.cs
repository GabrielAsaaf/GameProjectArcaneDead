using ArcaneDead.Entidades;
using ArcaneDead.Enumeradores;
using ArcaneDead.Game;

namespace ArcaneDead.Regras;

/// <summary>
/// Resolve ataques de forma determinística a partir de uma fonte de aleatoriedade,
/// aplicando esquiva, atributos, elemento, variação, crítico e defesa.
/// </summary>
public sealed class ServicoCombate
{
    private readonly GeradorAleatorio _aleatorio;

    public ServicoCombate(GeradorAleatorio aleatorio)
    {
        _aleatorio = aleatorio;
    }

    public ResultadoAcao ExecutarAtaque(
        Personagem atacante,
        Personagem alvo,
        string nomeAcao,
        int danoBase,
        Elemento elemento)
    {
        if (_aleatorio.TestarChance(alvo.ChanceEsquiva))
        {
            return ResultadoAcao.Concluida(
                $"{atacante.Nome} usa {nomeAcao}, mas {alvo.Nome} esquiva.");
        }

        (int calculado, bool critico, double elemental) = CalcularDano(
            atacante,
            alvo,
            danoBase,
            elemento);
        int dano = alvo.ReceberDano(Math.Max(ConfiguracaoJogo.DanoMinimo, calculado));
        string mensagem = CriarMensagem(atacante, alvo, nomeAcao, dano, critico, elemental);
        return ResultadoAcao.Concluida(mensagem, dano, critico, !alvo.EstaVivo);
    }

    private (int Dano, bool Critico, double Elemental) CalcularDano(
        Personagem atacante,
        Personagem alvo,
        int danoBase,
        Elemento elemento)
    {
        double elemental = TabelaElementos.ObterMultiplicador(elemento, alvo.Elemento);
        int bruto = danoBase + atacante.Forca + atacante.CalcularBonusDeAcao(elemento, alvo);
        double variacao = _aleatorio.ProximoDecimal(
            ConfiguracaoJogo.VariacaoDanoMinima,
            ConfiguracaoJogo.VariacaoDanoMaxima);
        bool critico = _aleatorio.TestarChance(atacante.ChanceCritica);
        double multiplicadorCritico = critico ? ConfiguracaoJogo.MultiplicadorCritico : 1;
        int dano = (int)Math.Round(
            Math.Max(ConfiguracaoJogo.DanoMinimo, bruto - alvo.Defesa) *
            elemental * variacao * multiplicadorCritico);
        return (dano, critico, elemental);
    }

    private static string CriarMensagem(
        Personagem atacante,
        Personagem alvo,
        string acao,
        int dano,
        bool critico,
        double elemental)
    {
        string destaque = critico ? " CRÍTICO!" : string.Empty;
        string elemento = TabelaElementos.Descrever(elemental);
        string derrota = alvo.EstaVivo ? string.Empty : $" {alvo.Nome} foi derrotado.";
        return $"{atacante.Nome} usa {acao}: {dano} de dano.{destaque}{elemento}{derrota}";
    }
}

using System;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// A moldura fixa de toda tela do jogo: cabeçalho, rodapé e a área útil entre os
/// dois. Existe para que nenhuma tela precise adivinhar em que linha o conteúdo
/// pode começar ou terminar — ela pergunta.
/// </summary>
internal readonly struct Moldura
{
    // Linhas reservadas: 0 borda, 1 título, 2 vazio, 3 régua.
    private const int AlturaCabecalho = 4;

    // Linhas reservadas no pé: régua, texto de ajuda, borda.
    private const int AlturaRodape = 3;

    private Moldura(TelaConsole tela)
    {
        Tela = tela;
    }

    public TelaConsole Tela { get; }

    /// <summary>Primeira linha livre para conteúdo.</summary>
    public int Topo => AlturaCabecalho;

    /// <summary>Primeira coluna livre para conteúdo.</summary>
    public int Esquerda => 1;

    public int Largura => Math.Max(1, Tela.Largura - 2);

    /// <summary>Quantidade de linhas livres entre cabeçalho e rodapé.</summary>
    public int Altura => Math.Max(1, Tela.Altura - AlturaCabecalho - AlturaRodape);

    /// <summary>Linha imediatamente após a última linha de conteúdo.</summary>
    public int Base => Topo + Altura;

    /// <summary>
    /// Envolve uma tela já desenhada, para consultar as regiões sem redesenhar a
    /// borda. Usado pelas telas que só precisam do cálculo de layout.
    /// </summary>
    public static Moldura De(TelaConsole tela)
    {
        return new Moldura(tela);
    }

    /// <summary>
    /// Desenha borda, título e subtítulo, e devolve a moldura já pronta para o
    /// conteúdo. O subtítulo é cortado quando não cabe, para nunca invadir o título.
    /// </summary>
    public static Moldura Criar(TerminalArcano terminal, string titulo, string subtitulo)
    {
        TelaConsole tela = terminal.CriarTela();
        tela.Caixa(0, 0, tela.Largura, tela.Altura, ConsoleColor.DarkMagenta);

        const string marca = "✦ ARCANE DEAD";
        tela.Texto(3, 1, marca, ConsoleColor.Magenta);
        tela.TextoCentralizado(1, titulo, ConsoleColor.White);

        int espacoDoSubtitulo = Math.Max(0, tela.Largura - marca.Length - 8);
        int inicioDoSubtitulo = Math.Max(marca.Length + 5, tela.Largura - subtitulo.Length - 3);
        tela.Texto(inicioDoSubtitulo, 1, subtitulo, ConsoleColor.Cyan, null, espacoDoSubtitulo);

        tela.LinhaHorizontal(1, 3, tela.Largura - 2, '═', ConsoleColor.DarkMagenta);
        return new Moldura(tela);
    }

    public void DesenharRodape(string ajuda)
    {
        Tela.LinhaHorizontal(1, Tela.Altura - 3, Tela.Largura - 2, '═', ConsoleColor.DarkMagenta);
        Tela.TextoCentralizado(Tela.Altura - 2, ajuda);
    }

    /// <summary>
    /// Divide a largura útil em colunas proporcionais aos pesos informados,
    /// descontando o espaço entre elas. Devolve sempre larguras positivas: é o que
    /// garante que nenhum painel colapse para zero em janela estreita.
    /// </summary>
    public int[] DividirEmColunas(int espacamento, params int[] pesos)
    {
        int disponivel = Largura - espacamento * (pesos.Length - 1);
        int minimoPorColuna = 8;

        if (disponivel < minimoPorColuna * pesos.Length)
        {
            return Distribuir(Math.Max(minimoPorColuna, disponivel / pesos.Length), pesos.Length);
        }

        int somaDosPesos = 0;
        foreach (int peso in pesos)
        {
            somaDosPesos += Math.Max(1, peso);
        }

        int[] larguras = new int[pesos.Length];
        int usado = 0;
        for (int indice = 0; indice < pesos.Length - 1; indice++)
        {
            larguras[indice] = Math.Max(minimoPorColuna, disponivel * Math.Max(1, pesos[indice]) / somaDosPesos);
            usado += larguras[indice];
        }

        // A última coluna recebe a sobra, para o arredondamento nunca deixar um
        // buraco de uma coluna na borda direita.
        larguras[^1] = Math.Max(minimoPorColuna, disponivel - usado);
        return larguras;
    }

    /// <summary>Coluna inicial da coluna <paramref name="indice"/>.</summary>
    public int InicioDaColuna(int[] larguras, int espacamento, int indice)
    {
        int x = Esquerda;
        for (int anterior = 0; anterior < indice; anterior++)
        {
            x += larguras[anterior] + espacamento;
        }

        return x;
    }

    /// <summary>
    /// Converte uma fração da altura útil em número de linha. Usar isto no lugar de
    /// deslocamentos fixos é o que faz a tela caber em janelas de alturas diferentes.
    /// </summary>
    public int LinhaEm(double fracao)
    {
        return Topo + Math.Clamp((int)Math.Round(Altura * fracao), 0, Altura - 1);
    }

    private static int[] Distribuir(int largura, int quantidade)
    {
        int[] larguras = new int[quantidade];
        Array.Fill(larguras, largura);
        return larguras;
    }
}

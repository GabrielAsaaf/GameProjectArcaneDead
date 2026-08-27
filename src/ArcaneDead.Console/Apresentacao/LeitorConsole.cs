using System;
using System.Threading;
using ArcaneDead.Enumeradores;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Traduz teclado ou entrada redirecionada em comandos válidos e redesenha a tela
/// quando o terminal é redimensionado durante uma seleção.
/// </summary>
public sealed class LeitorConsole
{
    public ComandoExploracao LerComandoExploracao(Action? renderizarAoRedimensionar = null)
    {
        ComandoExploracao comando;
        while (true)
        {
            ConsoleKey tecla = (Console.IsInputRedirected ? LerTeclaRedirecionada() : LerTeclaResponsiva(renderizarAoRedimensionar));
            ComandoExploracao comandoExploracao;
            switch (tecla)
            {
            case ConsoleKey.UpArrow:
            case ConsoleKey.W:
                comandoExploracao = ComandoExploracao.Cima;
                break;
            case ConsoleKey.DownArrow:
            case ConsoleKey.S:
                comandoExploracao = ComandoExploracao.Baixo;
                break;
            case ConsoleKey.LeftArrow:
            case ConsoleKey.A:
                comandoExploracao = ComandoExploracao.Esquerda;
                break;
            case ConsoleKey.RightArrow:
            case ConsoleKey.D:
                comandoExploracao = ComandoExploracao.Direita;
                break;
            case ConsoleKey.B:
                comandoExploracao = ComandoExploracao.Status;
                break;
            default:
                comandoExploracao = ComandoExploracao.Nenhum;
                break;
            }
            comando = comandoExploracao;
            if (comando != ComandoExploracao.Nenhum)
            {
                break;
            }
            AvisarEntradaInvalida();
        }
        return comando;
    }

    public int LerSelecao(int quantidade, Action<int> renderizar, int indiceInicial = 0, bool permitirVoltar = false)
    {
        return LerSelecaoAnimado(quantidade, renderizar, null, indiceInicial, permitirVoltar);
    }

    /// <summary>
    /// Versão do <see cref="LerSelecao"/> com callback de animação. O callback
    /// <paramref name="animar"/> é chamado a cada <c>~80ms</c> enquanto o
    /// <see cref="Console.ReadKey"/> está bloqueado — isso permite que telas como o
    /// lobby tenham portal pulsante e cursor piscante sem precisar de uma thread
    /// paralela.
    /// </summary>
    /// <remarks>
    /// A implementação usa <see cref="Console.KeyAvailable"/> com polling
    /// controlado por Thread.Sleep. Em terminais redirecionados (testes) o método
    /// cai para o caminho original sem animar — não há como dormir entre renders
    /// quando a entrada vem de um pipe.
    /// </remarks>
    public int LerSelecaoAnimado(int quantidade, Action<int> renderizar, Action<int>? animar,
        int indiceInicial = 0, bool permitirVoltar = false)
    {
        int indice = Math.Clamp(indiceInicial, 0, Math.Max(0, quantidade - 1));
        if (Console.IsInputRedirected)
        {
            renderizar(indice);
            int minimo = ((!permitirVoltar) ? 1 : 0);
            int opcao = LerOpcao(minimo, quantidade);
            return (opcao == 0) ? (-1) : (opcao - 1);
        }
        // Tick inicial: renderiza uma vez para o jogador ver imediatamente.
        renderizar(indice);
        while (true)
        {
            // Polling com animação: dorme 80ms, chama o animar, repete até uma tecla
            // aparecer. Limitei a 80ms para que a animação pareça fluida (12.5 fps)
            // sem consumir CPU excessiva.
            ConsoleKey tecla;
            while (true)
            {
                if (Console.KeyAvailable)
                {
                    tecla = Console.ReadKey(intercept: true).Key;
                    break;
                }
                Thread.Sleep(80);
                animar?.Invoke(indice);
                renderizar(indice);
            }
            if ((uint)(tecla - 37) <= 1u || tecla == ConsoleKey.A || tecla == ConsoleKey.W)
            {
                indice = (indice - 1 + quantidade) % quantidade;
                continue;
            }
            if ((uint)(tecla - 39) <= 1u || tecla == ConsoleKey.D || tecla == ConsoleKey.S)
            {
                indice = (indice + 1) % quantidade;
                continue;
            }
            if (tecla == ConsoleKey.Enter || tecla == ConsoleKey.Spacebar)
            {
                return indice;
            }
            if (permitirVoltar && tecla == ConsoleKey.Escape)
            {
                break;
            }
            AvisarEntradaInvalida();
        }
        return -1;
    }

    public int LerOpcao(int minimo, int maximo)
    {
        while (true)
        {
            int? valor = Console.IsInputRedirected ? LerOpcaoRedirecionada() : LerOpcaoPorTecla();

            if (valor >= minimo && valor <= maximo)
            {
                // Sem eco da tecla: qualquer escrita fora do quadro desloca as linhas
                // seguintes e desalinha a tela inteira.
                return valor.Value;
            }

            AvisarEntradaInvalida();
        }
    }

    public string LerTexto(string valorPadrao)
    {
        if (!Console.IsOutputRedirected)
        {
            Console.CursorVisible = true;
        }
        string? texto = Console.ReadLine();
        if (!Console.IsOutputRedirected)
        {
            Console.CursorVisible = false;
        }
        return string.IsNullOrWhiteSpace(texto) ? valorPadrao : texto.Trim().TrimStart('\ufeff');
    }

    public void Aguardar()
    {
        if (!Console.IsInputRedirected)
        {
            Console.ReadKey(intercept: true);
        }
    }

    private static int? LerOpcaoPorTecla()
    {
        char caractere = Console.ReadKey(intercept: true).KeyChar;
        return char.IsDigit(caractere) ? new int?(caractere - 48) : ((int?)null);
    }

    private static ConsoleKey LerTeclaResponsiva(Action? renderizarAoRedimensionar)
    {
        int larguraAnterior = Console.WindowWidth;
        int alturaAnterior = Console.WindowHeight;
        int leiturasEstaveis = 0;
        while (!Console.KeyAvailable)
        {
            Thread.Sleep(35);
            int larguraAtual = Console.WindowWidth;
            int alturaAtual = Console.WindowHeight;
            if (larguraAtual == larguraAnterior && alturaAtual == alturaAnterior)
            {
                leiturasEstaveis++;
                continue;
            }
            larguraAnterior = larguraAtual;
            alturaAnterior = alturaAtual;
            leiturasEstaveis = 0;
            while (leiturasEstaveis < 2 && !Console.KeyAvailable)
            {
                Thread.Sleep(35);
                int larguraConfirmada = Console.WindowWidth;
                int alturaConfirmada = Console.WindowHeight;
                if (larguraConfirmada == larguraAnterior && alturaConfirmada == alturaAnterior)
                {
                    leiturasEstaveis++;
                    continue;
                }
                larguraAnterior = larguraConfirmada;
                alturaAnterior = alturaConfirmada;
                leiturasEstaveis = 0;
            }
            renderizarAoRedimensionar?.Invoke();
        }
        return Console.ReadKey(intercept: true).Key;
    }

    private static int? LerOpcaoRedirecionada()
    {
        string? linha = Console.ReadLine();
        int valor;
        return int.TryParse(linha, out valor) ? valor : 0;
    }

    private static ConsoleKey LerTeclaRedirecionada()
    {
        string? linha = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(linha))
        {
            return ConsoleKey.NoName;
        }
        char c = char.ToUpperInvariant(linha.Trim()[0]);
        ConsoleKey result = c switch
        {
            'W' => ConsoleKey.W, 
            'A' => ConsoleKey.A, 
            'S' => ConsoleKey.S, 
            'D' => ConsoleKey.D, 
            'B' => ConsoleKey.B, 
            _ => ConsoleKey.NoName, 
        };
        return result;
    }

    private static void AvisarEntradaInvalida()
    {
        if (OperatingSystem.IsWindows())
        {
            Console.Beep(180, 30);
        }
        else
        {
            Console.Write('\a');
        }
    }
}

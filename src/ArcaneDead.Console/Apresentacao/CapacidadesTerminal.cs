using System;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Detecta uma única vez o que o terminal de destino consegue renderizar e devolve a
/// mesma resposta em todo o ciclo de vida do processo. Faz a detecção na primeira
/// chamada e cachear é o que evita reabrir o <c>Console</c> em cada quadro: as
/// checagens dependem de variáveis de ambiente que não mudam durante a execução.
/// </summary>
internal static class CapacidadesTerminal
{
    private static readonly Lazy<Capacidades> _lazy = new(Detectar);

    public static Capacidades Atual => _lazy.Value;

    /// <summary>
    /// Tenta forçar um perfil específico via variável de ambiente
    /// <c>ARCANE_DEAD_TERMINAL</c>. Aceita: <c>truecolor</c>, <c>16colors</c> e
    /// <c>ascii</c>. Útil para testar manualmente os três caminhos no mesmo terminal.
    /// </summary>
    public static Capacidades Detectar()
    {
        string? forçado = Environment.GetEnvironmentVariable("ARCANE_DEAD_TERMINAL");
        if (!string.IsNullOrWhiteSpace(forçado))
        {
            return forçado.Trim().ToLowerInvariant() switch
            {
                "truecolor" or "24bit" => Capacidades.TrueColor,
                "16colors" or "16" => Capacidades.DezesseisCores,
                "ascii" or "plain" => Capacidades.Ascii,
                _ => _lazy.Value,
            };
        }
        return DetectarAutomatico();
    }

    private static Capacidades DetectarAutomatico()
    {
        if (Console.IsOutputRedirected)
        {
            // Saída redirecionada (pipe, arquivo): sempre quebra as cores ANSI, então
            // vamos para o caminho mais conservador. Os testes ainda recebem os
            // caracteres Unicode, mas o código ANSI seria sujeira no texto.
            return Capacidades.DezesseisCores;
        }

        bool unicodeCompleto = ConsegueUnicodeCompleto();
        bool trueColor = ConsegueTrueColor();

        if (!unicodeCompleto && !trueColor)
        {
            return Capacidades.Ascii;
        }

        return trueColor ? Capacidades.TrueColor : Capacidades.DezesseisCores;
    }

    private static bool ConsegueTrueColor()
    {
        // COLORTERM é o sinal informalmente padronizado (GNOME Terminal, Kitty,
        // Windows Terminal, etc.) para "aceito sequências RGB diretas".
        string? colorTerm = Environment.GetEnvironmentVariable("COLORTERM");
        if (!string.IsNullOrEmpty(colorTerm))
        {
            string v = colorTerm.ToLowerInvariant();
            if (v == "truecolor" || v == "24bit" || v == "24-bit")
            {
                return true;
            }
        }

        // Windows Terminal expõe WT_SESSION. Ele sempre suporta TrueColor desde a
        // primeira versão estável, então basta a variável existir.
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WT_SESSION")))
        {
            return true;
        }

        // TERM_PROGRAM com valor "WezTerm" também é TrueColor. Outros terminais
        // modernos (iTerm2, Alacritty) já teriam setado COLORTERM acima.
        string? termProgram = Environment.GetEnvironmentVariable("TERM_PROGRAM");
        if (!string.IsNullOrEmpty(termProgram))
        {
            string v = termProgram.ToLowerInvariant();
            if (v == "iterm.app" || v == "wezterm" || v == "alacritty")
            {
                return true;
            }
        }

        // Fallback conservador: TERM contendo "256color" não garante TrueColor; só
        // assume se houver "direct" ou "truecolor" no TERM, o que é raro mas existe.
        string? term = Environment.GetEnvironmentVariable("TERM");
        if (!string.IsNullOrEmpty(term))
        {
            string v = term.ToLowerInvariant();
            if (v.Contains("truecolor") || v.Contains("direct"))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ConsegueUnicodeCompleto()
    {
        // No Windows, a página de código do console importa: só com UTF-8 (CP 65001)
        // ou CP_UTF8 os caracteres de box-drawing (╔ ╗ ║ etc.) e símbolos arcanos
        // (✦ ◆ ☠) renderizam sem virar "?".
        if (OperatingSystem.IsWindows())
        {
            // Console.OutputEncoding é o sinal definitivo: a ApresentacaoConsole
            // força UTF-8 no PrepararTerminal, então se chegamos aqui e ainda é
            // CodePage 850/437, o jogador está em cmd.exe legado sem chcp 65001.
            return Console.OutputEncoding is { } enc &&
                (enc.CodePage == 65001 || enc.CodePage == 1200 || enc.CodePage == 1201);
        }

        // Linux/macOS: a locale já carrega UTF-8 por padrão na maioria das distros.
        string? lang = Environment.GetEnvironmentVariable("LANG");
        string? lcAll = Environment.GetEnvironmentVariable("LC_ALL");
        string locale = $"{lang}|{lcAll}";
        return locale.Contains("UTF-8", StringComparison.OrdinalIgnoreCase) ||
            locale.Contains("UTF8", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Perfil de capacidades detectadas. Ordens do mais rico ao mais simples: o jogo
/// consulta isso uma vez no início e o <see cref="TelaConsole"/> escolhe o caminho de
/// renderização a partir do enum — sem reabrir <c>Console</c> em cada quadro.
/// </summary>
internal enum Capacidades
{
    /// <summary>
    /// Terminal moderno com suporte a TrueColor 24-bit e Unicode completo. Camada
    /// mais rica: usa <see cref="CorRgb"/> e todos os glifos arcanos.
    /// </summary>
    TrueColor,

    /// <summary>
    /// cmd.exe legado (ou terminal sem TrueColor): 16 cores via <c>ConsoleColor</c>
    /// mas ainda consegue renderizar Unicode depois do <c>chcp 65001</c>.
    /// </summary>
    DezesseisCores,

    /// <summary>
    /// Fallback mínimo: ASCII puro, sem acentos, sem símbolos Unicode. Usado quando o
    /// terminal é pré-Windows 10 ou quando a página de código é CP437/850 e não pode
    /// ser trocada. Substitui todos os glifos arcanos por caracteres ASCII seguros.
    /// </summary>
    Ascii,
}

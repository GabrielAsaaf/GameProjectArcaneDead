using System;
using System.Collections.Generic;
using System.Threading;
using ArcaneDead.Enumeradores;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Sistema de efeitos sonoros retrô (estilo chiptune 8-bit) usando apenas
/// <see cref="Console.Beep(int, int)"/>. Nada de dependências externas, nada de
/// arquivos de áudio — apenas ondas quadradas em três oitavas, do jeito que um
/// NES faria.
/// </summary>
/// <remarks>
/// No Windows, <see cref="Console.Beep(int, int)"/> toca a frequência informada no
/// alto-falante do sistema. Em Linux/Mac ele é tipicamente ignorado, mas é seguro
/// chamar — o método retorna imediatamente. Por isso todo efeito também é
/// protegido por <see cref="OperatingSystem.IsWindows"/> para não atrasar a
/// renderização em outras plataformas.
/// </remarks>
internal static class SistemaSom
{
    /// <summary>
    /// Habilita/desabilita globalmente todos os efeitos. Útil para quando o jogador
    /// liga o jogo num servidor sem áudio ou simplesmente prefere silêncio. O env
    /// <c>ARCANE_DEAD_SOM=0</c> desliga na inicialização.
    /// </summary>
    public static bool Ativo { get; private set; } = CarregarAtivoInicial();

    private static bool CarregarAtivoInicial()
    {
        string? env = Environment.GetEnvironmentVariable("ARCANE_DEAD_SOM");
        return env == null || env != "0";
    }

    public static void Silenciar() => Ativo = false;
    public static void Ativar() => Ativo = true;

    private static void Tocar(int frequencia, int duracaoMs)
    {
        if (!Ativo || !OperatingSystem.IsWindows())
        {
            return;
        }
        try
        {
            Console.Beep(frequencia, duracaoMs);
        }
        catch
        {
            // Beep pode falhar em sessões sem áudio (servidor, terminal remoto);
            // engolimos silenciosamente — o jogo continua sem som.
        }
    }

    /// <summary>Toca uma sequência de notas (frequência, duração em ms).</summary>
    private static void TocarNotas(IEnumerable<(int Hz, int Ms)> notas)
    {
        if (!Ativo || !OperatingSystem.IsWindows())
        {
            return;
        }
        foreach ((int hz, int ms) in notas)
        {
            Tocar(hz, ms);
        }
    }

    // ─── Efeitos de UI / navegação ──────────────────────────────────────────────

    /// <summary>Som curto de navegação por item de menu (estilo cursor).</summary>
    public static void Navegar() => Tocar(440, 25);

    /// <summary>Som de confirmação (Enter) — dois tons ascendentes.</summary>
    public static void Confirmar()
    {
        TocarNotas([(523, 40), (659, 50)]);
    }

    /// <summary>Som de "voltar" (Esc) — dois tons descendentes.</summary>
    public static void Voltar()
    {
        TocarNotas([(523, 30), (392, 50)]);
    }

    /// <summary>Som de erro / entrada inválida (já usado em LeitorConsole).</summary>
    public static void Erro() => Tocar(180, 30);

    // ─── Efeitos de combate ─────────────────────────────────────────────────────

    /// <summary>
    /// Som de ataque básico: onda curta grave (110 Hz, 90 ms) com ruído simulado
    /// por um pulo rápido para 70 Hz. Combina com o "swing" do projétil animado.
    /// </summary>
    public static void Ataque()
    {
        TocarNotas([(180, 40), (110, 70)]);
    }

    /// <summary>
    /// Som de magia: arpejo ascendente de três notas na oitava média, terminando
    /// num sustenido. Dá a sensação de "conjurando" — a magia começa antes do dano.
    /// </summary>
    public static void Magia()
    {
        TocarNotas([(392, 35), (523, 35), (659, 35), (784, 70)]);
    }

    /// <summary>
    /// Som de acerto: impacto seco e curto (160 Hz, 50 ms) seguido de um
    /// "decaimento" (130 Hz, 40 ms). Combina com o flash visual do impacto.
    /// </summary>
    public static void Impacto()
    {
        TocarNotas([(220, 35), (160, 50), (130, 40)]);
    }

    /// <summary>
    /// Som de dano sofrido pelo jogador: dois pulsos descendentes,inhos —
    /// imediatos, "machuca". Mais curto que o de Impacto para não cansar em
    /// sequências de ataques inimigos.
    /// </summary>
    public static void Dano()
    {
        TocarNotas([(130, 50), (98, 80)]);
    }

    /// <summary>
    /// Som de golpe crítico: arpejo brilhante de quatro notas com harmonia
    /// paralela — soa "vitorioso" e chama atenção para o número amarelo flutuante.
    /// </summary>
    public static void Critico()
    {
        TocarNotas([(659, 35), (784, 35), (988, 35), (1175, 80)]);
    }

    /// <summary>Som de defesa / bloqueio: grave sustentado e curto.</summary>
    public static void Defesa()
    {
        Tocar(196, 90);
    }

    /// <summary>Som de fuga: arpejo descendente "sumindo" — três notas para baixo.</summary>
    public static void Fuga()
    {
        TocarNotas([(523, 60), (392, 60), (294, 100)]);
    }

    // ─── Efeitos de item / status ───────────────────────────────────────────────

    /// <summary>Som de poção: dois tons curtos "glug-glug" — claros e médios.</summary>
    public static void Item()
    {
        TocarNotas([(659, 40), (880, 60)]);
    }

    /// <summary>Som de erro de mana/recursos: tom grave contínuo.</summary>
    public static void Falha()
    {
        Tocar(98, 120);
    }

    /// <summary>
    /// Som de level up / vitória em combate: arpejo major ascendente (C-E-G-C).
    /// Pequena pausa entre as notas para soar triunfal, não corrido.
    /// </summary>
    public static void Vitoria()
    {
        TocarNotas([
            (523, 90), (0, 30),
            (659, 90), (0, 30),
            (784, 90), (0, 30),
            (1047, 220),
        ]);
    }

    /// <summary>
    /// Som de derrota: arpejo minor descendente (C-A-F-D), lento, cada nota
    /// mais longa que a anterior para dar peso à queda.
    /// </summary>
    public static void Derrota()
    {
        TocarNotas([
            (523, 140), (0, 40),
            (440, 140), (0, 40),
            (349, 180), (0, 40),
            (262, 320),
        ]);
    }

    // ─── Efeitos de tela / transição ────────────────────────────────────────────

    /// <summary>
    /// Tick curto da barra de carregamento. Mesma nota do <see cref="Navegar"/>
    /// mas com 15 ms para que 25 ticks durante o carregamento não fiquem maçantes.
    /// </summary>
    public static void CarregandoTick()
    {
        Tocar(440, 12);
    }

    /// <summary>
    /// Som de "fenda se abrindo" (transição entre seleção e arena):
    /// sweep de 200 Hz a 800 Hz em quatro passos.
    /// </summary>
    public static void Transicao()
    {
        TocarNotas([(200, 35), (350, 35), (550, 35), (800, 60)]);
    }

    /// <summary>
    /// Som de seleção de mago: três notas correspondentes ao elemento escolhido,
    /// cada uma tocada duas vezes para criar um "eco" arcano.
    /// </summary>
    public static void ConvocarMago(Elemento elemento)
    {
        // Cada elemento tem uma "assinatura sonora" diferente para reforçar a
        // identidade: Fogo é mais agudo e picante, Gelo mais frio e médio,
        // Pestilência mais grave e dissonante.
        var assinatura = elemento switch
        {
            Elemento.Fogo => new[] { (523, 50), (659, 50), (784, 80) },
            Elemento.Gelo => new[] { (440, 50), (523, 50), (659, 80) },
            _ => new[] { (330, 60), (392, 60), (294, 100) },
        };
        TocarNotas(assinatura);
    }
}

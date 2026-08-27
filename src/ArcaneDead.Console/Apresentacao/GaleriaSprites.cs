using System;
using System.Collections.Generic;
using ArcaneDead.Entidades;
using ArcaneDead.Mapas;

namespace ArcaneDead.Apresentacao;

internal static class GaleriaSprites
{
    public static IReadOnlyList<string> Logo { get; } = Criar(" █████╗ ██████╗  ██████╗ █████╗ ███╗   ██╗███████╗\n██╔══██╗██╔══██╗██╔════╝██╔══██╗████╗  ██║██╔════╝\n███████║██████╔╝██║     ███████║██╔██╗ ██║█████╗\n██╔══██║██╔══██╗██║     ██╔══██║██║╚██╗██║██╔══╝\n██║  ██║██║  ██║╚██████╗██║  ██║██║ ╚████║███████╗\n╚═╝  ╚═╝╚═╝  ╚═╝ ╚═════╝╚═╝  ╚═╝╚═╝  ╚═══╝╚══════╝\n\n         ██████╗ ███████╗ █████╗ ██████╗\n         ██╔══██╗██╔════╝██╔══██╗██╔══██╗\n         ██║  ██║█████╗  ███████║██║  ██║\n         ██║  ██║██╔══╝  ██╔══██║██║  ██║\n         ██████╔╝███████╗██║  ██║██████╔╝\n         ╚═════╝ ╚══════╝╚═╝  ╚═╝╚═════╝");

    public static IReadOnlyList<string> Portal { get; } = Criar("                 .       *\n            *        .       .\n              .-─────────-.\n          .-\u00b4  ◇  ·  ◇    `-.\n        .\u00b4  ·    ╱│╲    ·    `.\n       /   ◇   ╱  │  ╲    ◇    \\\n      │  ·    ╱───✦───╲      ·  │\n      │      ╲    │    ╱  ◇      │\n      │  ◇    ╲   │   ╱        · │\n       \\    ·  ╲  │  ╱    ◇     /\n        `.      ╲ │ ╱         .\u00b4\n          `-.  ·  ◇   ·   .-\u00b4\n              `-───────-\u00b4");

    /// <summary>
    /// Segundo frame do portal para animação: os ◇ viram ◆ (preenchidos) e o
    /// ✦ central vira ✹ — sugere uma "pulsação" arcana. Os pontos se movem
    /// ligeiramente para dar vida sem alterar a silhueta.
    /// </summary>
    public static IReadOnlyList<string> PortalPulso { get; } = Criar("            *       .        *\n         .       *        .\n              .-─────────-.\n          .-\u00b4  ◆  ·  ◆    `-.\n        .\u00b4  ·    ╱│╲    ·    `.\n       /   ◆   ╱  │  ╲    ◆    \\\n      │  ·    ╱───✹───╲      ·  │\n      │      ╲    │    ╱  ◆      │\n      │  ◆    ╲   │   ╱        · │\n       \\    ·  ╲  │  ╱    ◆     /\n        `.      ╲ │ ╱         .\u00b4\n          `-.  ·  ◆   ·   .-\u00b4\n              `-───────-\u00b4");

    /// <summary>
    /// Terceiro frame do portal: tudo brilhando forte. Usado só no pico de cada
    /// pulso — combina com Portal e PortalPulso num ciclo de 3 tempos.
    /// </summary>
    public static IReadOnlyList<string> PortalBrilho { get; } = Criar("         *    .    *       .\n      .        *     .    *\n              .-─────────-.\n          .-\u00b4  ✦  ·  ✦    `-.\n        .\u00b4  ·    ╱│╲    ·    `.\n       /   ✦   ╱  │  ╲    ✦    \\\n      │  ·    ╱───✹───╲      ·  │\n      │      ╲    │    ╱  ✦      │\n      │  ✦    ╲   │   ╱        · │\n       \\    ·  ╲  │  ╱    ✦     /\n        `.      ╲ │ ╱         .\u00b4\n          `-.  ·  ✦   ·   .-\u00b4\n              `-───────-\u00b4");

    private static IReadOnlyList<string> Ignis { get; } = Criar("           (  )   (   )\n        (   )  /\\  (   )\n          .-\u00b4/^^\\`-.\n      ___/  /_  _\\  \\___\n     /__   │ ◉  ◉ │   __\\\n        \\  │  △   │  /\n     .───\\_╲ ︶  ╱_/───.\n    /  ╱╱  ╔════╗  ╲╲  \\\n   /__/ │╲ ║ ◆  ║ ╱│ \\__\\\n      ╲═╬══╬════╬══╬═╱\n        │  ║╱╲╱╲║  │\n       ╱│  ║  │ ║  │╲\n      ╱_│__║__│_║__│_╲\n         ╱_╱  ╲_╲\n        ╱_/    \\_╲");

    private static IReadOnlyList<string> Nivor { get; } = Criar("            ╱╲  ◆  ╱╲\n         ╱╲│ ╲╱ ╲╱ │╱╲\n        ╱  ╲  ╱╲  ╱  ╲\n       ╱____╲╱__╲╱____╲\n      /    │ ◉  ◉ │    \\\n     /_____│  ◇   │_____\\\n        ╲  ╲ ︶  ╱  ╱\n     .───╲__╚══╝__╱───.\n    ╱  ╱╱  ╔════╗  ╲╲  ╲\n   ╱__╱ │╲ ║ ❄  ║ ╱│ ╲__╲\n      ╲═╬══╬════╬══╬═╱\n        │  ║╲╱╲╱║  │\n       ╱│  ║  │ ║  │╲\n      ╱_│__║__│_║__│_╲\n         ╱_╱  ╲_╲");

    private static IReadOnlyList<string> Mortis { get; } = Criar("             _..-.._\n          .\u00b4  ╱\\    `.\n        .\u00b4___╱  ╲_____`.\n       /   ╱  ◉  ◉    \\\n      /___│      ────► │\n          │    ╲_╱     │\n       .──╲___________╱──.\n      ╱ ╱╱   ╔════╗   ╲╲ ╲\n     ╱_╱ │╲  ║ ☠  ║  ╱│ ╲_╲\n         ╬═══╬════╬═══╬\n         │   ║╲╱╲╱║   │\n        ╱│   ║  │ ║   │╲\n       ╱_│___║__│_║___│_╲\n          ╱_╱    ╲_╲\n         ╱_/      \\_╲");

    private static IReadOnlyList<string> Zumbi { get; } = Criar("          .-────────-.\n        .\u00b4 _      _   `.\n       /  (x)    (x)    \\\n      │       __         │\n      │   .-\u00b4__`-.       │\n       ╲  ╲_||||_/   _  ╱\n     ___╲___||||_____/ \\___\n    /  _/  ╔════╗   _     \\\n   /  / │  ║ ×  ║  │ \\     \\\n  /__/  ╬══╬════╬══╬  \\_____\\\n        │  ║╲  ╱║  │\n       ╱│  ║ ╲╱ ║  │╲\n     _╱ │__║____║__│ ╲_\n        ╱_╱      ╲_╲");

    private static IReadOnlyList<string> Corredor { get; } = Criar("              .────.\n            .\u00b4 x  x `.\n       ____│   ▵    │____\n   ___╱    ╲  ═══  ╱    ╲___\n  ╱    ___╱ ╚════╝ ╲___      ╲\n ╱____╱   ╔════════╗   ╲______╲\n          ║  ╱╲╱╲  ║\n     ═════╬══╬══╬══╬═════\n          ║  ╲╱╲╱  ║\n         ╱║    │   ║╲\n      __╱ ║____│___║ ╲__\n     ╱___╱          ╲___╲");

    private static IReadOnlyList<string> Necromante { get; } = Criar("               ╱\\\n            __╱  ╲__\n         .\u00b4  ╱☠╲   `.\n        ╱___╱___╲____╲\n        │   ●   ●    │\n        │     ▵      │      ╭─◆\n        ╲   ═════   ╱      ╱  │\n      .──╲_________╱──.   ╱   │\n     ╱  ╱ ╔═══════╗ ╲ ╲ ╱    │\n    ╱__╱  ║  ☠ ☠  ║  ╲_╳     │\n         ═╬═══════╬═   ╲     │\n          ║ ╲╱ ╲╱ ║     ╲    │\n         ╱║   │   ║╲     ╲___│\n        ╱_║___│___║_╲\n          ╱_╱   ╲_╲");

    private static IReadOnlyList<string> Chefe { get; } = Criar("          ╱╲       ◆       ╱╲\n     ╱╲  ╲ ╲_____/ ╱  ╱╲\n    ╱  ╲__╲  ╱╲  ╱__╱  ╲\n   ╱________╲╱__╲╱________╲\n  ╱      ●    ╲╱    ●      ╲\n │              ▵             │\n │        ╔════════╗          │\n  ╲_______╚╦╦╦╦╦╦╝_________╱\n  ╱   ╱╱  ╔════════╗  ╲╲    ╲\n ╱___╱ ╬══╬  ☠  ☠  ╬══╬ ╲____╲\n      ║  ║╲╱╲╱╲╱║  ║\n    ╔═╩══╩════════╩══╩═╗\n    ║   ╱╲  ╱╲  ╱╲    ║\n    ║__╱  ╲╱  ╲╱  ╲___║\n       ╱__╱    ╲__╲");

    private static IReadOnlyList<string> Cemiterio { get; } = Criar("      .        ☾          .                  .\n .         .        ✦             .\n        ╭────╮              ╭────────╮\n    ────┤ RIP├────      ────┤  R I P ├────\n        ╰─┬──╯              ╰───┬────╯\n    ______│______________________│________\n _╱  _╱╲_    _╱╲_    _╱╲_    _╱╲_      ╲_\n   ╱    ╲  ╱    ╲  ╱    ╲  ╱    ╲\n ═══════════════════════════════════════════\n      névoa • túmulos • portais profanos");

    private static IReadOnlyList<string> Vila { get; } = Criar("      ✦              ╱╲             ✦\n  ___╱╲___      ____╱  ╲____      ___╱╲___\n ╱  ╱  ╲  ╲    ╱   ╳    ╳   ╲    ╱ ╱  ╲  ╲\n│__│ ▒▒ │__│  │____  ◆  ____│  │_│ ▒▒ │_│\n  ╱│____│╲       ╱│_____│╲       ╱│____│╲\n ╱        ╲     ╱    ╱╲   ╲     ╱        ╲\n──────╱╲───────────╱  ╲──────────╱╲──────\n     ╱◆ ╲          ╲__/         ╱ ◆╲\n═══════════════════════════════════════════\n     ruínas • cristais • fogo arcano");

    private static IReadOnlyList<string> Fortaleza { get; } = Criar("  ║╲       ╱║       ╔════╗       ║╲       ╱║\n  ║ ╲_____╱ ║   ╔═══╣ ☠  ╠═══╗   ║ ╲_____╱ ║\n  ║  │▓▓▓│  ║   ║▓▓▓╚═╦══╝▓▓▓║   ║  │▓▓▓│  ║\n  ╠══╪═══╪══╣   ╠═════╬═════╣   ╠══╪═══╪══╣\n  ║  │   │  ║___║     ║     ║___║  │   │  ║\n  ║  │   │  ║   ║    ╱ ╲    ║   ║  │   │  ║\n__╩__│___│__╩___╩___╱___╲___╩___╩__│___│__╩__\n  ~~~~~~~~     ~~~~~~   ~~~~~~     ~~~~~~~~\n═══════════════════════════════════════════════\n       lava • torres • altares demoníacos");

    public static IReadOnlyList<string> ObterMago(Mago mago)
    {
        string nome = mago.Nome;
        IReadOnlyList<string> result = ((nome == "Ignis") ? Ignis : ((!(nome == "Nivor")) ? Mortis : Nivor));
        return result;
    }

    public static IReadOnlyList<string> ObterInimigo(Inimigo inimigo)
    {
        if (inimigo.EhChefe)
        {
            return Chefe;
        }
        if (inimigo.Nome.Contains("Necromante", StringComparison.OrdinalIgnoreCase))
        {
            return Necromante;
        }
        if (inimigo.Nome.Contains("Corredor", StringComparison.OrdinalIgnoreCase))
        {
            return Corredor;
        }
        return Zumbi;
    }

    public static IReadOnlyList<string> ObterCenario(MapaJogo? mapa)
    {
        string? text = mapa?.Id;
        IReadOnlyList<string> result = ((text == "vila") ? Vila : ((!(text == "fortaleza")) ? Cemiterio : Fortaleza));
        return result;
    }

    private static string[] Criar(string arte)
    {
        return arte.Replace("\r", string.Empty).Split('\n');
    }
}

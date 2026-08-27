using System;
using ArcaneDead.Game;

namespace ArcaneDead;

internal static class Program
{
    private static void Main(string[] args)
    {
        try
        {
            Jogo jogo = new Jogo(args);
            jogo.Iniciar();
        }
        catch (Exception ex)
        {
            Console.WriteLine("O jogo foi encerrado por um erro: " + ex.Message);
        }
        finally
        {
            if (!Console.IsOutputRedirected)
            {
                Console.CursorVisible = true;
            }
            Console.ResetColor();
        }
    }
}

namespace ArcaneDead.Grafico;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using CatalogoImagens imagens = new();
        Application.Run(new TelaCarregamento(imagens));
    }
}

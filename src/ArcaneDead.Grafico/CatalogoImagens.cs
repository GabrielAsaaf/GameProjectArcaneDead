using ArcaneDead.Entidades;
using ArcaneDead.Mapas;

namespace ArcaneDead.Grafico;

/// <summary>
/// Carrega, mantém em cache e libera os recursos gráficos, fornecendo um fundo
/// substituto e um aviso quando algum arquivo não pode ser aberto.
/// </summary>
internal sealed class CatalogoImagens : IDisposable
{
    private readonly Dictionary<string, Image> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _avisos = [];
    private readonly string _diretorio = Path.Combine(AppContext.BaseDirectory, "assets", "gui");

    public Image Carregamento => ObterArquivo(Path.Combine("telas", "carregamento-login.png"));
    public Image Lobby => ObterArquivo(Path.Combine("telas", "lobby.png"));
    public Image Conclusao => ObterArquivo(Path.Combine("telas", "jornada-concluida.png"));

    public Image ObterRetrato(Mago mago)
    {
        string arquivo = mago.Nome switch
        {
            "Ignis" => Path.Combine("retratos", "retrato-ignis-v1.png"),
            "Nivor" or "Glacius" => Path.Combine("retratos", "retrato-glacius-v1.png"),
            "Mortis" => Path.Combine("retratos", "retrato-mortis-v1.png"),
            _ => Path.Combine("telas", "carregamento-login.png")
        };
        return ObterArquivo(arquivo);
    }

    public Image ObterMapa(MapaJogo mapa)
    {
        string arquivo = mapa.Id switch
        {
            "cemiterio" => Path.Combine("mapas", "mapa-cemiterio-hd.png"),
            "vila" => Path.Combine("mapas", "mapa-vila-hd.png"),
            "fortaleza" => Path.Combine("mapas", "mapa-fortaleza-hd.png"),
            _ => Path.Combine("telas", "lobby.png")
        };
        return ObterArquivo(arquivo);
    }

    public IReadOnlyList<string> ConsumirAvisos()
    {
        string[] copia = [.. _avisos];
        _avisos.Clear();
        return copia;
    }

    public void Dispose()
    {
        foreach (Image imagem in _cache.Values.Distinct())
        {
            imagem.Dispose();
        }

        _cache.Clear();
    }

    private Image ObterArquivo(string nome)
    {
        if (_cache.TryGetValue(nome, out Image? pronta))
        {
            return pronta;
        }

        string caminho = Path.Combine(_diretorio, nome);
        try
        {
            byte[] dados = File.ReadAllBytes(caminho);
            using MemoryStream fluxo = new(dados);
            using Image temporaria = Image.FromStream(fluxo);
            Bitmap copia = new(temporaria);
            _cache[nome] = copia;
            return copia;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _avisos.Add($"Não foi possível carregar '{nome}'. Um fundo padrão foi aplicado.");
            Image padrao = CriarFundoPadrao(nome);
            _cache[nome] = padrao;
            return padrao;
        }
    }

    private static Image CriarFundoPadrao(string nome)
    {
        Bitmap imagem = new(1600, 900);
        using Graphics desenho = Graphics.FromImage(imagem);
        using System.Drawing.Drawing2D.LinearGradientBrush fundo = new(
            new Rectangle(0, 0, imagem.Width, imagem.Height),
            Color.FromArgb(16, 7, 29),
            Color.FromArgb(55, 18, 77),
            45f);
        desenho.FillRectangle(fundo, 0, 0, imagem.Width, imagem.Height);
        using Font fonte = new("Georgia", 34f, FontStyle.Bold);
        using Brush texto = new SolidBrush(Color.FromArgb(220, 220, 190, 240));
        desenho.DrawString("ARCANE DEAD", fonte, texto, 70, 70);
        desenho.DrawString($"Recurso ausente: {nome}", new Font("Segoe UI", 18f), texto, 74, 135);
        return imagem;
    }
}

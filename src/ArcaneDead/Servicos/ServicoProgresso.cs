using System.Text.Json;

namespace ArcaneDead.Servicos;

public sealed class ServicoProgresso
{
    private readonly string _caminhoArquivo;
    private readonly JsonSerializerOptions _opcoes = new() { WriteIndented = true };

    public ServicoProgresso()
        : this(Path.Combine(AppContext.BaseDirectory, "dados", "progresso.json"))
    {
    }

    public ServicoProgresso(string caminhoArquivo)
    {
        _caminhoArquivo = caminhoArquivo;
    }

    public string UltimoAviso { get; private set; } = string.Empty;

    public ProgressoJogador Carregar()
    {
        UltimoAviso = string.Empty;

        if (!File.Exists(_caminhoArquivo))
        {
            UltimoAviso = "Nenhum salvamento encontrado. Um novo perfil foi criado.";
            return new ProgressoJogador();
        }

        try
        {
            string json = File.ReadAllText(_caminhoArquivo);
            return JsonSerializer.Deserialize<ProgressoJogador>(json, _opcoes) ??
                new ProgressoJogador();
        }
        catch (JsonException)
        {
            UltimoAviso = "O salvamento estava corrompido e foi ignorado com segurança.";
            return new ProgressoJogador();
        }
        catch (IOException)
        {
            UltimoAviso = "O salvamento não pôde ser lido; a sessão continuará sem progresso anterior.";
            return new ProgressoJogador();
        }
    }

    public bool Salvar(ProgressoJogador progresso)
    {
        try
        {
            string? pasta = Path.GetDirectoryName(_caminhoArquivo);

            if (!string.IsNullOrWhiteSpace(pasta))
            {
                Directory.CreateDirectory(pasta);
            }

            File.WriteAllText(
                _caminhoArquivo,
                JsonSerializer.Serialize(progresso, _opcoes));
            return true;
        }
        catch (IOException)
        {
            UltimoAviso = "Não foi possível salvar o progresso desta sessão.";
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            UltimoAviso = "A pasta de salvamento não permite gravação.";
            return false;
        }
    }
}

using ArcaneDead.Enumeradores;
using ArcaneDead.Mapas;

namespace ArcaneDead.Regras;

/// <summary>
/// Mantém o mapa lógico de exploração, incluindo terreno, colisões, posição do
/// jogador e sequência de encontros, sem conhecer como o mapa será desenhado.
/// </summary>
public sealed class MapaExploracao
{
    private const int LarguraPadrao = 160;
    private const int AlturaPadrao = 41;
    private readonly char[,] _terreno;
    private readonly bool[,] _bloqueios;
    private readonly List<PosicaoMapa> _encontros;
    private readonly HashSet<int> _encontrosConcluidos = [];
    private int _encontroAtivo;

    public MapaExploracao(MapaJogo mapa, int quantidadeEncontros)
    {
        Mapa = mapa;
        Largura = LarguraPadrao;
        Altura = AlturaPadrao;
        _terreno = new char[Altura, Largura];
        _bloqueios = new bool[Altura, Largura];
        _encontros = CriarEncontros(quantidadeEncontros);
        PosicaoJogador = new PosicaoMapa(6, Altura / 2);
        GerarTerreno();
        AbrirRotasGarantidas();
    }

    public MapaJogo Mapa { get; }
    public int Largura { get; }
    public int Altura { get; }
    public PosicaoMapa PosicaoJogador { get; private set; }
    public PosicaoMapa EncontroAtivo => _encontros[_encontroAtivo];
    public IReadOnlyList<PosicaoMapa> Encontros => _encontros.AsReadOnly();
    public int EncontrosConcluidos => _encontrosConcluidos.Count;
    public int DistanciaAteEncontro =>
        Math.Abs(PosicaoJogador.X - EncontroAtivo.X) +
        Math.Abs(PosicaoJogador.Y - EncontroAtivo.Y);

    public void AtivarEncontro(int indice)
    {
        _encontroAtivo = Math.Clamp(indice, 0, _encontros.Count - 1);
    }

    public ResultadoMovimento Mover(ComandoExploracao comando)
    {
        (int deslocamentoX, int deslocamentoY) = comando switch
        {
            ComandoExploracao.Cima => (0, -1),
            ComandoExploracao.Baixo => (0, 1),
            ComandoExploracao.Esquerda => (-1, 0),
            ComandoExploracao.Direita => (1, 0),
            _ => (0, 0)
        };

        if (deslocamentoX == 0 && deslocamentoY == 0)
        {
            return new ResultadoMovimento(false, EstaNoEncontro(), "A fenda pulsa ao longe.");
        }

        PosicaoMapa destino = PosicaoJogador.Mover(deslocamentoX, deslocamentoY);

        if (EstaBloqueado(destino.X, destino.Y))
        {
            return new ResultadoMovimento(
                false,
                false,
                MensagemDeBloqueio());
        }

        PosicaoJogador = destino;
        bool encontrou = EstaNoEncontro();
        return new ResultadoMovimento(
            true,
            encontrou,
            encontrou
                ? "A presença hostil emergiu diante do mago."
                : "O mago avança pelas ruínas.");
    }

    public void ConcluirEncontro()
    {
        _encontrosConcluidos.Add(_encontroAtivo);
    }

    public bool EstaNoEncontro()
    {
        return PosicaoJogador == EncontroAtivo;
    }

    public bool EhEncontroAtivo(int x, int y)
    {
        return EncontroAtivo == new PosicaoMapa(x, y);
    }

    public bool EhEncontroConcluido(int x, int y)
    {
        PosicaoMapa posicao = new(x, y);
        return _encontrosConcluidos.Any(indice => _encontros[indice] == posicao);
    }

    public bool EhEncontroFuturo(int x, int y)
    {
        PosicaoMapa posicao = new(x, y);
        int indice = _encontros.IndexOf(posicao);
        return indice > _encontroAtivo && !_encontrosConcluidos.Contains(indice);
    }

    public char ObterTerreno(int x, int y)
    {
        return x < 0 || y < 0 || x >= Largura || y >= Altura
            ? ' '
            : _terreno[y, x];
    }

    public bool EstaBloqueado(int x, int y)
    {
        return x < 0 || y < 0 || x >= Largura || y >= Altura || _bloqueios[y, x];
    }

    private void GerarTerreno()
    {
        char piso = SimboloPiso();

        for (int y = 0; y < Altura; y++)
        {
            for (int x = 0; x < Largura; x++)
            {
                bool borda = x == 0 || y == 0 || x == Largura - 1 || y == Altura - 1;
                _terreno[y, x] = borda ? '▓' : piso;
                _bloqueios[y, x] = borda;
            }
        }

        int semente = Mapa.Id.Aggregate(17, (atual, caractere) => (atual * 31) + caractere);

        for (int bloco = 0; bloco < 38; bloco++)
        {
            int x = 7 + Math.Abs((semente + (bloco * 19)) % (Largura - 14));
            int y = 3 + Math.Abs(((semente / 7) + (bloco * 11)) % (Altura - 7));
            int largura = 2 + (bloco % 5);
            int altura = 1 + (bloco % 3);
            AdicionarObstaculo(x, y, largura, altura);
        }

        AdicionarDetalhesPassaveis();
    }

    private void AdicionarObstaculo(int x, int y, int largura, int altura)
    {
        char simbolo = SimboloObstaculo();

        for (int linha = 0; linha < altura; linha++)
        {
            for (int coluna = 0; coluna < largura; coluna++)
            {
                int destinoX = x + coluna;
                int destinoY = y + linha;

                if (destinoX <= 1 || destinoY <= 1 ||
                    destinoX >= Largura - 2 || destinoY >= Altura - 2)
                {
                    continue;
                }

                _terreno[destinoY, destinoX] = simbolo;
                _bloqueios[destinoY, destinoX] = true;
            }
        }
    }

    private void AdicionarDetalhesPassaveis()
    {
        char detalhe = Mapa.Id switch
        {
            "cemiterio" => '†',
            "vila" => '◆',
            _ => '≈'
        };

        for (int indice = 0; indice < 79; indice++)
        {
            int x = 3 + ((indice * 29) % (Largura - 6));
            int y = 2 + ((indice * 13) % (Altura - 4));

            if (!_bloqueios[y, x])
            {
                _terreno[y, x] = detalhe;
            }
        }
    }

    private void AbrirRotasGarantidas()
    {
        PosicaoMapa origem = PosicaoJogador;
        AbrirArea(origem.X, origem.Y, 2);

        foreach (PosicaoMapa encontro in _encontros)
        {
            AbrirLinhaHorizontal(origem.X, encontro.X, origem.Y);
            AbrirLinhaVertical(origem.Y, encontro.Y, encontro.X);
            AbrirArea(encontro.X, encontro.Y, 2);
            origem = encontro;
        }
    }

    private void AbrirLinhaHorizontal(int inicio, int fim, int y)
    {
        for (int x = Math.Min(inicio, fim); x <= Math.Max(inicio, fim); x++)
        {
            AbrirArea(x, y, 1);
        }
    }

    private void AbrirLinhaVertical(int inicio, int fim, int x)
    {
        for (int y = Math.Min(inicio, fim); y <= Math.Max(inicio, fim); y++)
        {
            AbrirArea(x, y, 1);
        }
    }

    private void AbrirArea(int centroX, int centroY, int raio)
    {
        for (int y = centroY - raio; y <= centroY + raio; y++)
        {
            for (int x = centroX - raio; x <= centroX + raio; x++)
            {
                if (x <= 0 || y <= 0 || x >= Largura - 1 || y >= Altura - 1)
                {
                    continue;
                }

                _terreno[y, x] = SimboloPiso();
                _bloqueios[y, x] = false;
            }
        }
    }

    private List<PosicaoMapa> CriarEncontros(int quantidade)
    {
        PosicaoMapa[] posicoes =
        [
            new PosicaoMapa(31, 9),
            new PosicaoMapa(71, 31),
            new PosicaoMapa(112, 8),
            new PosicaoMapa(151, 29)
        ];
        int total = Math.Clamp(quantidade, 1, posicoes.Length);
        return posicoes.Take(total).ToList();
    }

    private char SimboloPiso()
    {
        return Mapa.Id switch
        {
            "cemiterio" => '·',
            "vila" => '░',
            _ => '▒'
        };
    }

    private char SimboloObstaculo()
    {
        return Mapa.Id switch
        {
            "cemiterio" => '╬',
            "vila" => '▓',
            _ => '▲'
        };
    }

    private string MensagemDeBloqueio()
    {
        return Mapa.Id switch
        {
            "cemiterio" => "Uma lápide profanada bloqueia a passagem.",
            "vila" => "Os escombros impedem o avanço por este caminho.",
            _ => "A muralha e a lava tornam essa rota impossível."
        };
    }
}

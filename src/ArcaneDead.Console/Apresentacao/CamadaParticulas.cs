using System;
using System.Collections.Generic;
using ArcaneDead.Enumeradores;

namespace ArcaneDead.Apresentacao;

/// <summary>
/// Sistema de partículas atmosféricas para dar "vida" ao fundo das telas. Mantém
/// um conjunto de partículas que se movem sozinhas e podem ser redesenhadas a cada
/// quadro sem precisar recriar o estado.
/// </summary>
/// <remarks>
/// Cinco tipos cobrem o que a campanha precisa:
/// <list type="bullet">
/// <item><c>Fagulhas</c>: sobem verticalmente, brilham e apagam (fogo).</item>
/// <item><c>Flocos</c>: caem lentamente, derivam horizontal (gelo).</item>
/// <item><c>Esporos</c>: sobem em zigue-zague, lentos (pestilência).</item>
/// <item><c>Centelhas</c>: surgem em ponto fixo, pulsam, somem (arcano).</item>
/// <item><c>Cinzas</c>: caem na diagonal com pequenas pausas (ruína).</item>
/// </list>
/// </remarks>
internal sealed class CamadaParticulas
{
    private readonly Random _rng;
    private readonly List<Particula> _particulas = new();
    private readonly int _maximo;
    private readonly Elemento _elemento;
    private readonly TipoParticula _tipo;
    private int _larguraMundo;
    private int _alturaMundo;

    public CamadaParticulas(Elemento elemento, TipoParticula tipo, int larguraMundo, int alturaMundo, int maximo = 40, Random? rng = null)
    {
        _elemento = elemento;
        _tipo = tipo;
        _larguraMundo = Math.Max(20, larguraMundo);
        _alturaMundo = Math.Max(10, alturaMundo);
        _maximo = Math.Max(4, maximo);
        _rng = rng ?? new Random();
        for (int i = 0; i < _maximo; i++)
        {
            _particulas.Add(CriarParticulaAleatoria(larguraCompleta: true));
        }
    }

    /// <summary>
    /// Atualiza o tamanho do mundo — chame quando o terminal é redimensionado.
    /// As partículas fora dos novos limites são simplesmente levadas de volta na
    /// próxima atualização.
    /// </summary>
    public void Redimensionar(int larguraMundo, int alturaMundo)
    {
        _larguraMundo = Math.Max(20, larguraMundo);
        _alturaMundo = Math.Max(10, alturaMundo);
    }

    /// <summary>Avança um quadro e devolve a lista de partículas visíveis agora.</summary>
    public IReadOnlyList<Particula> Atualizar()
    {
        for (int i = 0; i < _particulas.Count; i++)
        {
            Particula p = _particulas[i];
            p = Avancar(p);
            if (ForaDosLimites(p) || p.Vida >= p.VidaMaxima)
            {
                p = CriarParticulaAleatoria(larguraCompleta: false);
            }
            _particulas[i] = p;
        }
        return _particulas;
    }

    /// <summary>
    /// Desenha as partículas no <paramref name="tela"/>. Filtra as que cairiam fora
    /// da região (x,y) → (x+largura, y+altura) — qualquer partícula fora disso é
    /// pulada para não poluir áreas vizinhas.
    /// </summary>
    /// <param name="fundo">
    /// Cor de fundo da área onde as partículas serão desenhadas. Sem isso, cada
    /// partícula carrega o fundo "default" do terminal, que apagaria o gradiente ou
    /// a textura que estiver por baixo. Passar a cor certa é o que preserva o
    /// plano de fundo.
    /// </param>
    public void Desenhar(TelaConsole tela, int x, int y, int largura, int altura, CorRgb fundo)
    {
        (CorRgb nucleo, CorRgb halo, CorRgb fosca) = PaletaRetro.CoresDaParticula(_elemento);
        IReadOnlyList<Particula> atuais = Atualizar();
        foreach (Particula p in atuais)
        {
            int px = x + (int)p.X;
            int py = y + (int)p.Y;
            if (px < x || px >= x + largura || py < y || py >= y + altura)
            {
                continue;
            }
            double progresso = p.VidaMaxima <= 0 ? 1 : (double)p.Vida / p.VidaMaxima;
            // Ciclo de vida: nasce "fosca", brilha como "halo" no meio, vira "núcleo"
            // brilhante no pico, e some. Em cmd.exe sem TrueColor a Console.Beep mais
            // próxima ainda dá contraste suficiente para que o efeito seja legível.
            CorRgb cor;
            char glifo;
            if (progresso < 0.20)
            {
                cor = fosca;
                glifo = p.GlifoFosco;
            }
            else if (progresso < 0.70)
            {
                cor = halo;
                glifo = p.GlifoHalo;
            }
            else
            {
                cor = nucleo;
                glifo = p.GlifoNucleo;
            }
            tela.Caractere(px, py, glifo, cor, fundo);
        }
    }

    private Particula Avancar(Particula p)
    {
        p.Vida++;
        // Cinemática diferente por tipo: cada um tem um "feel" próprio.
        switch (p.Tipo)
        {
            case TipoParticula.Fagulhas:
                // Sobe vertical, leve oscilação horizontal, perde velocidade no fim.
                p.Y -= p.VelocidadeY * (1 - p.Vida * 0.5 / Math.Max(1, p.VidaMaxima));
                p.X += Math.Sin(p.Vida * 0.4) * 0.3;
                break;
            case TipoParticula.Flocos:
                // Cai lento, deriva sinusoidal (neve).
                p.Y += p.VelocidadeY;
                p.X += Math.Sin(p.Vida * 0.2 + p.Fase) * 0.4;
                break;
            case TipoParticula.Esporos:
                // Sobe em zigue-zague, lento (bolha de gás).
                p.Y -= p.VelocidadeY * 0.6;
                p.X += Math.Cos(p.Vida * 0.3 + p.Fase) * 0.5;
                break;
            case TipoParticula.Centelhas:
                // Pulsante: fica parada mas oscila brilho (vida acelera).
                p.Vida += (int)(p.VelocidadeY * 0.4);
                break;
            case TipoParticula.Cinzas:
                // Cai na diagonal, com pausas periódicas.
                if (p.Vida % 3 != 0)
                {
                    p.Y += p.VelocidadeY;
                    p.X += p.VelocidadeX;
                }
                break;
        }
        return p;
    }

    private bool ForaDosLimites(Particula p)
    {
        double x = p.X, y = p.Y;
        return x < -2 || x > _larguraMundo + 2 || y < -2 || y > _alturaMundo + 2;
    }

    private Particula CriarParticulaAleatoria(bool larguraCompleta)
    {
        // larguraCompleta=true: usada na inicialização, partículas aparecem em toda
        // a tela. =false: usada em respawn, partículas nascem na borda de origem do
        // seu movimento (em baixo para as que sobem, em cima para as que descem).
        return _tipo switch
        {
            TipoParticula.Fagulhas => new Particula
            {
                Tipo = _tipo,
                X = larguraCompleta ? _rng.NextDouble() * _larguraMundo : _rng.NextDouble() * _larguraMundo,
                Y = larguraCompleta ? _rng.NextDouble() * _alturaMundo : _alturaMundo - 1,
                VelocidadeY = 0.3 + _rng.NextDouble() * 0.4,
                VelocidadeX = 0,
                Fase = _rng.NextDouble() * Math.PI * 2,
                Vida = 0,
                VidaMaxima = 30 + _rng.Next(20),
                GlifoNucleo = '✦',
                GlifoHalo = '·',
                GlifoFosco = '.',
            },
            TipoParticula.Flocos => new Particula
            {
                Tipo = _tipo,
                X = larguraCompleta ? _rng.NextDouble() * _larguraMundo : _rng.NextDouble() * _larguraMundo,
                Y = larguraCompleta ? _rng.NextDouble() * _alturaMundo : 0,
                VelocidadeY = 0.15 + _rng.NextDouble() * 0.25,
                VelocidadeX = 0,
                Fase = _rng.NextDouble() * Math.PI * 2,
                Vida = 0,
                VidaMaxima = 80 + _rng.Next(40),
                GlifoNucleo = '❄',
                GlifoHalo = '◆',
                GlifoFosco = '·',
            },
            TipoParticula.Esporos => new Particula
            {
                Tipo = _tipo,
                X = larguraCompleta ? _rng.NextDouble() * _larguraMundo : _rng.NextDouble() * _larguraMundo,
                Y = larguraCompleta ? _rng.NextDouble() * _alturaMundo : _alturaMundo - 1,
                VelocidadeY = 0.2 + _rng.NextDouble() * 0.3,
                VelocidadeX = 0,
                Fase = _rng.NextDouble() * Math.PI * 2,
                Vida = 0,
                VidaMaxima = 50 + _rng.Next(30),
                GlifoNucleo = '◉',
                GlifoHalo = '○',
                GlifoFosco = '·',
            },
            TipoParticula.Centelhas => new Particula
            {
                Tipo = _tipo,
                X = _rng.NextDouble() * _larguraMundo,
                Y = _rng.NextDouble() * _alturaMundo,
                VelocidadeY = 0.5 + _rng.NextDouble() * 0.5,
                VelocidadeX = 0,
                Fase = _rng.NextDouble() * Math.PI * 2,
                Vida = 0,
                VidaMaxima = 18 + _rng.Next(14),
                GlifoNucleo = '✹',
                GlifoHalo = '✦',
                GlifoFosco = '·',
            },
            _ => new Particula
            {
                // Cinzas (default)
                Tipo = _tipo,
                X = larguraCompleta ? _rng.NextDouble() * _larguraMundo : _rng.NextDouble() * _larguraMundo,
                Y = larguraCompleta ? _rng.NextDouble() * _alturaMundo : 0,
                VelocidadeY = 0.2 + _rng.NextDouble() * 0.3,
                VelocidadeX = (_rng.NextDouble() - 0.5) * 0.5,
                Fase = _rng.NextDouble() * Math.PI * 2,
                Vida = 0,
                VidaMaxima = 60 + _rng.Next(30),
                GlifoNucleo = '▓',
                GlifoHalo = '▒',
                GlifoFosco = '░',
            },
        };
    }
}

internal enum TipoParticula
{
    Fagulhas,
    Flocos,
    Esporos,
    Centelhas,
    Cinzas,
}

internal struct Particula
{
    public TipoParticula Tipo;
    public double X;
    public double Y;
    public double VelocidadeX;
    public double VelocidadeY;
    public double Fase;
    public int Vida;
    public int VidaMaxima;
    public char GlifoNucleo;
    public char GlifoHalo;
    public char GlifoFosco;
}

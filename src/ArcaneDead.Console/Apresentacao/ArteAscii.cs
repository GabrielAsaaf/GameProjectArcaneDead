using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ArcaneDead.Game;

public class ArteAscii
{
    private const string EscalaDensidade = " .:-=+*#%@";

    private readonly string[] _linhas;

    private readonly int _largura;

    private ArteAscii(string[] linhas)
    {
        _linhas = Normalizar(linhas);
        _largura = ((_linhas.Length != 0) ? _linhas.Max((string linha) => linha.Length) : 0);
    }

    public static ArteAscii Carregar(string caminho)
    {
        return File.Exists(caminho) ? new ArteAscii(File.ReadAllLines(caminho)) : new ArteAscii(Array.Empty<string>());
    }

    public IReadOnlyList<string> Redimensionar(int larguraMaxima, int alturaMaxima)
    {
        if (_largura == 0 || _linhas.Length == 0)
        {
            return Array.Empty<string>();
        }
        double escala = Math.Min((double)larguraMaxima / (double)_largura, (double)alturaMaxima / (double)_linhas.Length);
        int larguraDestino = Math.Max(1, (int)Math.Floor((double)_largura * escala));
        int alturaDestino = Math.Max(1, (int)Math.Floor((double)_linhas.Length * escala));
        string[] resultado = new string[alturaDestino];
        for (int y = 0; y < alturaDestino; y++)
        {
            char[] linha = new char[larguraDestino];
            for (int x = 0; x < larguraDestino; x++)
            {
                linha[x] = CalcularCaractere(x, y, larguraDestino, alturaDestino);
            }
            resultado[y] = new string(linha);
        }
        return resultado;
    }

    private char CalcularCaractere(int destinoX, int destinoY, int larguraDestino, int alturaDestino)
    {
        int inicioX = destinoX * _largura / larguraDestino;
        int fimX = Math.Max(inicioX + 1, (destinoX + 1) * _largura / larguraDestino);
        int inicioY = destinoY * _linhas.Length / alturaDestino;
        int fimY = Math.Max(inicioY + 1, (destinoY + 1) * _linhas.Length / alturaDestino);
        int densidadeTotal = 0;
        int amostras = 0;
        for (int y = inicioY; y < Math.Min(fimY, _linhas.Length); y++)
        {
            for (int x = inicioX; x < Math.Min(fimX, _largura); x++)
            {
                char caractere = ((x < _linhas[y].Length) ? _linhas[y][x] : ' ');
                densidadeTotal += ObterDensidade(caractere);
                amostras++;
            }
        }
        int densidadeMedia = ((amostras != 0) ? (densidadeTotal / amostras) : 0);
        return EscalaDensidade[Math.Clamp(densidadeMedia, 0, EscalaDensidade.Length - 1)];
    }

    private static int ObterDensidade(char caractere)
    {
        int indice = EscalaDensidade.IndexOf(caractere);
        if (indice >= 0)
        {
            return indice;
        }
        int result;
        switch (caractere)
        {
        case ',':
        case '_':
        case '`':
            result = 1;
            break;
        case ';':
            result = 2;
            break;
        case 'O':
        case 'o':
            result = 5;
            break;
        default:
            result = 6;
            break;
        }
        return result;
    }

    private static string[] Normalizar(string[] linhas)
    {
        int primeiraLinha = Array.FindIndex(linhas, (string linha) => !string.IsNullOrWhiteSpace(linha));
        int ultimaLinha = Array.FindLastIndex(linhas, (string linha) => !string.IsNullOrWhiteSpace(linha));
        if (primeiraLinha < 0 || ultimaLinha < primeiraLinha)
        {
            return Array.Empty<string>();
        }
        string[] conteudo = linhas[primeiraLinha..(ultimaLinha + 1)];
        int primeiraColuna = conteudo.Where((string linha) => !string.IsNullOrWhiteSpace(linha)).Min((string linha) => linha.TakeWhile(char.IsWhiteSpace).Count());
        int ultimaColuna = conteudo.Max(delegate(string linha)
        {
            int num = linha.Length - 1;
            while (num >= 0 && char.IsWhiteSpace(linha[num]))
            {
                num--;
            }
            return num;
        });
        return conteudo.Select(delegate(string linha)
        {
            string text = linha.PadRight(ultimaColuna + 1);
            int num = primeiraColuna;
            return text.Substring(num, ultimaColuna + 1 - num);
        }).ToArray();
    }
}

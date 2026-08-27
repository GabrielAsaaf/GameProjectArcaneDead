using ArcaneDead.Entidades;
using ArcaneDead.Regras;

namespace ArcaneDead.Interfaces;

public interface IControladorTurno
{
    Personagem Personagem { get; }

    /// <summary>
    /// Critério de desempate da iniciativa: quando dois participantes têm a mesma
    /// velocidade, age primeiro quem tiver a maior prioridade. Existe para que a
    /// ordem em caso de empate seja uma regra declarada, e não o resultado
    /// acidental da ordenação. É polimórfico de propósito: o motor não pergunta
    /// "que tipo de controlador é este?".
    /// </summary>
    int PrioridadeDesempate { get; }

    ResultadoAcao ExecutarTurno(ContextoTurno contexto);
}

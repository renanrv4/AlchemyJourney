using System.Collections.Generic;

// "Azar acumulado" dos drops raros: se um drop com Guarantee After Miss falhar,
// o próximo do mesmo reagente sai garantido. Vale para a partida inteira
// (o GameManager zera no começo de cada partida).
public static class DropPity
{
    private static readonly Dictionary<ReagentType, int> misses = new Dictionary<ReagentType, int>();

    public static void ResetRun()
    {
        misses.Clear();
    }

    // já falhou desde o último drop deste reagente?
    public static bool IsOwed(ReagentType type)
    {
        return misses.TryGetValue(type, out int count) && count > 0;
    }

    public static void Record(ReagentType type, bool dropped)
    {
        misses.TryGetValue(type, out int count);
        misses[type] = dropped ? 0 : count + 1;
    }
}

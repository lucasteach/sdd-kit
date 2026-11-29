namespace Sdd;

/// <summary>
/// Utilitaires d'analyse Markdown partagés entre Lint et SpecModel.
/// </summary>
public static class Md
{
    /// <summary>Retourne l'indice du premier titre correspondant, en ignorant les blocs de code.</summary>
    public static int FirstHeader(string[] lines, bool[] fences, string header)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (!fences[i] && lines[i].StartsWith(header, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Retourne l'indice du premier titre correspondant (sans masque de blocs de code).</summary>
    public static int FirstHeader(IReadOnlyList<string> lines, string header)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].StartsWith(header, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Première section trouvée parmi plusieurs titres acceptés (FR/EN).</summary>
    public static int FirstHeaderAny(string[] lines, bool[] fences, params string[] headers)
    {
        foreach (string h in headers)
        {
            int i = FirstHeader(lines, fences, h);
            if (i >= 0)
            {
                return i;
            }
        }

        return -1;
    }
}

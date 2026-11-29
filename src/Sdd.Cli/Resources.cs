using System.Reflection;

namespace Sdd;

/// <summary>
/// Chargeur centralisé des ressources embarquées (remplace la duplication Program/Brief).
/// Accès thread-safe avec mise en cache paresseuse.
/// </summary>
public static class Resources
{
    private static readonly Lazy<Dictionary<string, string>> _cache =
        new(LoadAll, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Charge une ressource embarquée par son suffixe (ex. « DOCTRINE.en.md »).</summary>
    public static string Get(string suffix)
    {
        return _cache.Value.TryGetValue(suffix, out string? value)
            ? value
            : throw new InvalidOperationException($"ressource embarquée introuvable : {suffix}");
    }

    /// <summary>Indique si une ressource embarquée existe.</summary>
    public static bool Exists(string suffix) => _cache.Value.ContainsKey(suffix);

    private static Dictionary<string, string> LoadAll()
    {
        Assembly asm = typeof(Resources).Assembly;
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (string name in asm.GetManifestResourceNames())
        {
            // Noms de la forme « Sdd.resources.DOCTRINE.en.md » : le suffixe suit « Sdd.resources. »
            const string prefix = "Sdd.resources.";
            if (!name.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            string suffix = name[prefix.Length..];
            using Stream stream = asm.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            string text = reader.ReadToEnd().Replace("\r\n", "\n");
            dict[suffix] = text;
        }

        return dict;
    }
}

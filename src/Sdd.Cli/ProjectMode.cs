namespace Sdd;

/// <summary>
/// Mode méthodologique du projet, déclaré dans <c>sdd.toml</c> :
/// <c>[projet] mode = "classic" | "agile"</c>.
/// Défaut <c>classic</c> pour rétrocompatibilité totale avec les projets v1.x.
/// </summary>
public static class ProjectMode
{
    public const string Default = "classic";
    public static readonly string[] Supported = { "classic", "agile" };

    public static bool IsSupported(string? mode) =>
        mode is not null && Supported.Contains(mode.ToLowerInvariant(), StringComparer.Ordinal);

    /// <summary>Normalise un mode : toute valeur absente ou inconnue retombe sur <c>classic</c>.</summary>
    public static string Normalize(string? mode) =>
        IsSupported(mode) ? mode!.ToLowerInvariant() : Default;

    public static bool IsAgile(string? mode) => Normalize(mode) == "agile";

    /// <summary>Liste lisible pour les messages d'usage (ex. « classic|agile »).</summary>
    public static string Describe() => string.Join("|", Supported);
}

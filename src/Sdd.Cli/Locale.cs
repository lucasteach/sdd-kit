namespace Sdd;

/// <summary>
/// Locale de projet, déclarée dans <c>sdd.toml</c> : <c>[projet] lang = "fr" | "en" | "es"</c>.
/// Défaut <c>en</c> : le marché public est international et les artefacts sont
/// générés dans la langue du projet.
/// </summary>
public static class Locale
{
    public const string Default = "en";
    public static readonly string[] Supported = { "fr", "en", "es" };

    public static bool IsSupported(string? lang) =>
        lang is not null && Supported.Contains(lang.ToLowerInvariant(), StringComparer.Ordinal);

    /// <summary>Normalise une locale : toute valeur absente ou inconnue retombe sur le défaut.</summary>
    public static string Normalize(string? lang) =>
        IsSupported(lang) ? lang!.ToLowerInvariant() : Default;

    /// <summary>Liste lisible pour les messages d'usage (ex. « fr|en|es »).</summary>
    public static string Describe() => string.Join("|", Supported);

    /// <summary>Retourne true si la locale demandée est le français (normalise au passage).</summary>
    public static bool IsFrench(string? lang) => Normalize(lang) == "fr";

    /// <summary>Retourne true si la locale demandée est l'espagnol (normalise au passage).</summary>
    public static bool IsSpanish(string? lang) => Normalize(lang) == "es";

    /// <summary>
    /// Langue d'affichage du dashboard/UI : suit la langue déclarée dans <c>sdd.toml</c>,
    /// ou <c>fr</c> si le champ <c>lang</c> est absent (rétrocompatibilité Annexe A pré-v1.1).
    /// </summary>
    public static string DisplayLang(string? declaredLang) =>
        string.IsNullOrWhiteSpace(declaredLang) ? "fr" : Normalize(declaredLang);
}

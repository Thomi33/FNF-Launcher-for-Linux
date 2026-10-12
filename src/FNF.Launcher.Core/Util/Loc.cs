using System.Globalization;

namespace FNF.Launcher.Util;

/// <summary>
/// Localización mínima es/en, sin dependencias externas: tablas clave→texto
/// (UI y Core). El idioma se fija al arrancar (App, según el ajuste guardado o
/// el locale del sistema) y se puede cambiar en Ajustes.
/// </summary>
public static partial class Loc
{
    private const string Fallback = "es";
    private static string _lang = Fallback;

    public static string Lang => _lang;

    public static IReadOnlyList<string> Available => ["es", "en"];

    public static void SetLanguage(string? lang)
    {
        if (lang is null) return;
        var normalized = lang.Trim().ToLowerInvariant();
        if (Available.Contains(normalized)) _lang = normalized;
    }

    /// <summary>
    /// Idioma efectivo a partir del ajuste: "es"/"en" explícito, y "system"
    /// usa el locale del usuario (es* → es, resto → en).
    /// </summary>
    public static string ResolveEffective(string? setting)
    {
        if (setting is "es" or "en") return setting;
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? "es" : "en";
    }

    /// <summary>Traduce la clave; {0}, {1}… se formatean con args.</summary>
    public static string L(string key, params object?[] args)
    {
        var value = TryUi(key) ?? TryCore(key) ?? key;
        return args.Length == 0 ? value : string.Format(CultureInfo.InvariantCulture, value, args);
    }

    /// <summary>Tabla combinada (UI + Core) del idioma, para tests y depuración.</summary>
    public static IReadOnlyDictionary<string, string> GetTable(string lang)
    {
        var merged = new Dictionary<string, string>();
        foreach (var pair in UiTable(lang)) merged[pair.Key] = pair.Value;
        foreach (var pair in CoreTable(lang)) merged[pair.Key] = pair.Value;
        return merged;
    }

    private static string? TryUi(string key) => Find(UiTable(_lang), key);
    private static string? TryCore(string key) => Find(CoreTable(_lang), key);

    private static string? Find(IReadOnlyDictionary<string, string> table, string key)
        => table.TryGetValue(key, out var value) ? value : null;

    private static IReadOnlyDictionary<string, string> UiTable(string lang)
        => lang == "en" ? LocEnUi.Table : LocEsUi.Table;

    private static IReadOnlyDictionary<string, string> CoreTable(string lang)
        => lang == "en" ? LocEnCore.Table : LocEsCore.Table;
}

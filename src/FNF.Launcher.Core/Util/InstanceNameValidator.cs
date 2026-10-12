namespace FNF.Launcher.Util;

/// <summary>
/// Validación de nombres de instancia. Bloquea path traversal ("../"), rutas absolutas
/// y caracteres inválidos — el launcher original interpolaba el nombre en rutas sin
/// validar (riesgo R5 de la auditoría).
/// </summary>
public static class InstanceName
{
    public const int MaxLength = 64;

    private static readonly char[] InvalidCharacters =
    [
        .. Path.GetInvalidFileNameChars(),
        '/', '\\', ':', '*', '?', '"', '<', '>', '|'
    ];

    public static bool IsValid(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        var value = name!.Trim();
        if (value.Length != name.Length) return false;
        if (value.Length is < 1 or > MaxLength) return false;
        if (value is "." or "..") return false;
        if (value.EndsWith('.')) return false;
        return !value.Any(c => InvalidCharacters.Contains(c) || char.IsControl(c));
    }

    public static string ValidateOrThrow(string? name, string parameterName = "name")
    {
        if (!IsValid(name))
            throw new ArgumentException(
                $"Nombre de instancia inválido: '{name}'. Usa entre 1 y {MaxLength} caracteres; evita separadores de ruta, puntos finales y espacios al inicio/fin.",
                parameterName);
        return name!;
    }
}

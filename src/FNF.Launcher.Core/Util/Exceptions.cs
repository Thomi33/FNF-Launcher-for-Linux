namespace FNF.Launcher;

/// <summary>Error consultando el origen de un engine (API de GitHub, repo movido, etc.).</summary>
public sealed class EngineSourceException(string message) : Exception(message);

/// <summary>No se pudo elegir un asset descargable de una release.</summary>
public sealed class AssetSelectionException(string message) : Exception(message);

/// <summary>Fallo de red durante la descarga.</summary>
public sealed class DownloadException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>Fallo extrayendo un archivo comprimido.</summary>
public sealed class ExtractionException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>El sha256 del archivo descargado no coincide con el publicado por GitHub.</summary>
public sealed class ChecksumMismatchException(string message) : Exception(message);

/// <summary>Fallo instalando / gestionando una instancia.</summary>
public sealed class InstallException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>Fallo lanzando un engine.</summary>
public sealed class EngineLaunchException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>Archivo de engine custom malformado.</summary>
public sealed class CustomEngineException(string message) : Exception(message);

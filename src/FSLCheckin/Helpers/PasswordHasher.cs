namespace FSLCheckin.Helpers;

/// <summary>
/// Alles rund um das Admin-Passwort: Hash erzeugen, prüfen und Regeln für neue Passwörter.
/// Gespeichert wird nie das Passwort selbst, sondern nur der bcrypt-Hash.
/// </summary>
public static class PasswordHasher
{
    /// <summary>Schlüssel in der Tabelle Einstellungen, unter dem der Hash liegt.</summary>
    public const string EinstellungsSchluessel = "admin_passwort_hash";

    /// <summary>Mindestlänge für neue Passwörter.</summary>
    public const int MinLaenge = 8;

    /// <summary>Erzeugt den bcrypt-Hash (dauert bewusst eine Zehntelsekunde oder länger).</summary>
    public static string Hash(string passwort)
    {
        return BCrypt.Net.BCrypt.HashPassword(passwort);
    }

    /// <summary>Prüft ein eingegebenes Passwort gegen den gespeicherten Hash.</summary>
    public static bool Verify(string passwort, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(passwort, hash);
        }
        catch (Exception)
        {
            // Beschädigter Hash: kein Zugang, aber auch kein Absturz
            return false;
        }
    }

    /// <summary>
    /// Prüft ein neues Passwort. Rückgabe: null = in Ordnung, sonst eine verständliche Meldung.
    /// </summary>
    public static string? PruefeNeuesPasswort(string? neu, string? wiederholung)
    {
        if (string.IsNullOrWhiteSpace(neu) || neu.Length < MinLaenge)
            return $"⚠️ Das Passwort muss mindestens {MinLaenge} Zeichen lang sein.";

        if (neu.Equals("admin123", StringComparison.OrdinalIgnoreCase))
            return "⚠️ Dieses Passwort ist allgemein bekannt. Bitte ein anderes wählen.";

        if (neu != wiederholung)
            return "⚠️ Die beiden Eingaben stimmen nicht überein.";

        return null;
    }
}
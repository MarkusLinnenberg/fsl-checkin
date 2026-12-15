namespace FSLCheckin.Models;

/// <summary>
/// Ein Eintrag im Audit-Log.
/// </summary>
public class Protokolleintrag
{
    public int Id { get; set; }
    public string Zeitstempel { get; set; } = string.Empty;
    public string Aktion { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? PersonTyp { get; set; }
    public int? PersonId { get; set; }
}
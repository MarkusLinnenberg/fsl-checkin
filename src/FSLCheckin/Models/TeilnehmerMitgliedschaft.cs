namespace FSLCheckin.Models;

/// <summary>
/// Ordnet einem Teilnehmer eine Sportart-Mitgliedschaft zu.
/// </summary>
public class TeilnehmerMitgliedschaft
{
    public int Id { get; set; }
    public int TeilnehmerId { get; set; }
    public string Sportart { get; set; } = string.Empty;
    public string? GueltigAb { get; set; }
    public string? GueltigBis { get; set; }
}
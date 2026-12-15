namespace FSLCheckin.Models;

/// <summary>
/// Eine einzelne Trainingseinheit (konkretes Training an einem Tag).
/// </summary>
public class Trainingseinheit
{
    public int Id { get; set; }
    public int KursId { get; set; }
    public string Datum { get; set; } = string.Empty;
    public string StartUhrzeit { get; set; } = string.Empty;
    public string? EndeUhrzeit { get; set; }
    public string? Notiz { get; set; }
    public string? KursBezeichnung { get; set; }
}
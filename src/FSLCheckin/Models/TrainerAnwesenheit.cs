namespace FSLCheckin.Models;

/// <summary>
/// Dokumentiert welcher Trainer bei einer Einheit als Kursleiter anwesend war.
/// </summary>
public class TrainerAnwesenheit
{
    public int Id { get; set; }
    public int TrainingseinheitId { get; set; }
    public int TrainerId { get; set; }
    public string CheckinUhrzeit { get; set; } = string.Empty;
    public string? TrainerName { get; set; }
}
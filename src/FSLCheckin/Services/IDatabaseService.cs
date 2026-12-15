using FSLCheckin.Models;

namespace FSLCheckin.Services;

public interface IDatabaseService
{
    // Trainer
    Task<Trainer?> GetTrainerByBarcodeAsync(string barcode);
    Task<Trainer?> GetTrainerByIdAsync(int id);
    Task<IEnumerable<Trainer>> GetAlleTrainerAsync(bool nurAktive = true);
    Task<int> TrainerAnlegenAsync(Trainer trainer);
    Task TrainerAktualisierenAsync(Trainer trainer);

    // Teilnehmer
    Task<Teilnehmer?> GetTeilnehmerByBarcodeAsync(string barcode);
    Task<Teilnehmer?> GetTeilnehmerByIdAsync(int id);
    Task<IEnumerable<Teilnehmer>> GetAlleTeilnehmerAsync(bool nurAktive = true);
    Task<IEnumerable<Teilnehmer>> SucheTeilnehmerAsync(string suchbegriff);
    Task<int> TeilnehmerAnlegenAsync(Teilnehmer teilnehmer);
    Task TeilnehmerAktualisierenAsync(Teilnehmer teilnehmer);
    Task SchnupperAnzahlErhoehenAsync(int teilnehmerId);
    Task<int> GetOderErstelleTeilnehmerIdFuerTrainerAsync(Trainer trainer);

    // Kurse
    Task<IEnumerable<Kurs>> GetAlleKurseAsync(bool nurAktive = true);
    Task<Kurs?> GetKursByIdAsync(int id);
    Task<int> KursAnlegenAsync(Kurs kurs);
    Task KursAktualisierenAsync(Kurs kurs);

    // Trainingseinheiten
    Task<EinheitStartErgebnis> TrainingseinheitStartenOderFortsetzenAsync(int kursId, int trainerId, int maxTrainer);
    Task TrainingseinheitBeendenAsync(int einheitId);
    Task<Trainingseinheit?> GetTrainingseinheitByIdAsync(int id);

    // Anwesenheit
    Task<bool> IstTeilnehmerBereitsEingechecktAsync(int einheitId, int teilnehmerId);
    Task<bool> IstTrainerBereitsZugeordnetAsync(int einheitId, int trainerId);
    Task TeilnehmerEincheckenAsync(int einheitId, int teilnehmerId, bool istTrainerAlsTeilnehmer = false, bool? hatZusatzbeitrag = null);
    Task TrainerHinzufuegenAsync(int einheitId, int trainerId);
    Task<IEnumerable<TeilnehmerAnwesenheit>> GetTeilnehmerAnwesenheitAsync(int einheitId);
    Task<IEnumerable<TrainerAnwesenheit>> GetTrainerAnwesenheitAsync(int einheitId);
    Task<int> GetTeilnehmerAnzahlAsync(int einheitId);

    // Mitgliedschaft
    Task<bool> HatMitgliedschaftAsync(int teilnehmerId, string sportart);

    // Einstellungen
    Task<string?> GetEinstellungAsync(string schluessel);
    Task SetEinstellungAsync(string schluessel, string wert);

    // Protokoll
    Task ProtokollierenAsync(string aktion, string? details = null, string? personTyp = null, int? personId = null);

    // === STATISTIK ===
    Task<IEnumerable<TrainerEinheitEintrag>> GetTrainerEinheitenAsync(string vonDatum, string bisDatum, int? trainerId = null, int? kursId = null);
    Task<IEnumerable<TeilnehmerBesuchEintrag>> GetTeilnehmerBesucheAsync(string vonDatum, string bisDatum, int? kursId = null, int? teilnehmerId = null);
    Task<IEnumerable<KursAuslastungEintrag>> GetKursAuslastungAsync(string vonDatum, string bisDatum);
}
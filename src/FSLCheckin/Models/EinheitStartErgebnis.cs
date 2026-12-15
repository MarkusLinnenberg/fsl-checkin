namespace FSLCheckin.Models;

/// <summary>Wie eine Einheit beim Klick auf "Kurs starten" zustande kam.</summary>
public enum EinheitStartArt
{
    /// <summary>Für heute wurde eine neue Einheit angelegt.</summary>
    Neu,

    /// <summary>Es gab heute schon eine laufende Einheit, es wird dort weitergemacht.</summary>
    Fortgesetzt,

    /// <summary>Die Einheit war schon beendet und wurde wieder geöffnet.</summary>
    WiedergeoeffnetNachEnde,

    /// <summary>Die Einheit existiert, aber die maximale Trainerzahl ist schon erreicht.</summary>
    TrainerLimitErreicht
}

/// <summary>Ergebnis von "Kurs starten": die Einheit und wie sie zustande kam.</summary>
public record EinheitStartErgebnis(EinheitStartArt Art, Trainingseinheit Einheit);
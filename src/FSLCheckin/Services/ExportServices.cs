using System.Globalization;
using CsvHelper;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FSLCheckin.Services;

/// <summary>
/// Implementiert CSV- und PDF-Export.
/// </summary>
public class ExportService : IExportService
{
    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task ExportCsvAsync<T>(IEnumerable<T> daten, string dateipfad)
    {
        return Task.Run(() =>
        {
            using var writer = new StreamWriter(dateipfad, false, System.Text.Encoding.UTF8);
            using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
            csv.WriteRecords(daten);
        });
    }

    public Task ExportTrainerStundenPdfAsync(IEnumerable<TrainerEinheitEintrag> daten, string dateipfad, string zeitraum, string? trainerFilter = null)
    {
        return Task.Run(() =>
        {
            var liste = daten.ToList();
            string titel = trainerFilter != null
                ? $"Trainer-Stunden: {trainerFilter}"
                : "Trainer-Stunden (alle Trainer)";

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);

                    page.Header().Column(col =>
                    {
                        col.Item().Text("FSL-Checkin – Freizeit-Sportverein Lehen e.V.")
                            .FontSize(10).FontColor(Colors.Grey.Medium);
                        col.Item().Text(titel).FontSize(16).Bold();
                        col.Item().Text($"Zeitraum: {zeitraum}").FontSize(11).FontColor(Colors.Grey.Darken1);
                        col.Item().Text($"Anzahl Einheiten: {liste.Count}").FontSize(11);
                        col.Item().PaddingBottom(10);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(30);  // #
                            columns.RelativeColumn(3);   // Trainer
                            columns.RelativeColumn(3);   // Kurs
                            columns.RelativeColumn(2);   // Datum
                            columns.RelativeColumn(1);   // Uhrzeit
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("#").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Trainer").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Kurs").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Datum").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Uhrzeit").Bold().FontSize(10);
                        });

                        int nr = 1;
                        foreach (var eintrag in liste)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text((nr++).ToString()).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.TrainerName).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Kurs).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Datum).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Uhrzeit).FontSize(9);
                        }
                    });

                    page.Footer().AlignCenter()
                        .Text($"Erstellt am {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf(dateipfad);
        });
    }

    public Task ExportTeilnehmerAnwesenheitPdfAsync(IEnumerable<TeilnehmerBesuchEintrag> daten, string dateipfad, string zeitraum, string? kursFilter = null)
    {
        return Task.Run(() =>
        {
            var liste = daten.ToList();
            string titel = kursFilter != null
                ? $"Teilnehmer-Anwesenheit: {kursFilter}"
                : "Teilnehmer-Anwesenheit (alle Kurse)";

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);

                    page.Header().Column(col =>
                    {
                        col.Item().Text("FSL-Checkin – Freizeit-Sportverein Lehen e.V.")
                            .FontSize(10).FontColor(Colors.Grey.Medium);
                        col.Item().Text(titel).FontSize(16).Bold();
                        col.Item().Text($"Zeitraum: {zeitraum}").FontSize(11).FontColor(Colors.Grey.Darken1);
                        col.Item().Text($"Anzahl Einträge: {liste.Count}").FontSize(11);
                        col.Item().PaddingBottom(10);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(30);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("#").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Teilnehmer").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Kurs").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Datum").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Uhrzeit").Bold().FontSize(10);
                        });

                        int nr = 1;
                        foreach (var eintrag in liste)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text((nr++).ToString()).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.TeilnehmerName).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Kurs).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Datum).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Uhrzeit).FontSize(9);
                        }
                    });

                    page.Footer().AlignCenter()
                        .Text($"Erstellt am {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf(dateipfad);
        });
    }

    public Task ExportKursAuslastungPdfAsync(IEnumerable<KursAuslastungEintrag> daten, string dateipfad, string zeitraum)
    {
        return Task.Run(() =>
        {
            var liste = daten.ToList();

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);

                    page.Header().Column(col =>
                    {
                        col.Item().Text("FSL-Checkin – Freizeit-Sportverein Lehen e.V.")
                            .FontSize(10).FontColor(Colors.Grey.Medium);
                        col.Item().Text("Kurs-Auslastung").FontSize(16).Bold();
                        col.Item().Text($"Zeitraum: {zeitraum}").FontSize(11).FontColor(Colors.Grey.Darken1);
                        col.Item().PaddingBottom(10);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Kurs").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Einheiten").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Ø TN").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Min").Bold().FontSize(10);
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Max").Bold().FontSize(10);
                        });

                        foreach (var eintrag in liste)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.Kurs).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.AnzahlEinheiten.ToString()).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.DurchschnittTeilnehmer.ToString("F1")).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.MinTeilnehmer.ToString()).FontSize(9);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(eintrag.MaxTeilnehmer.ToString()).FontSize(9);
                        }
                    });

                    page.Footer().AlignCenter()
                        .Text($"Erstellt am {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf(dateipfad);
        });
    }
}
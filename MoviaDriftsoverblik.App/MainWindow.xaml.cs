
using System;
using System.Linq;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Angiver hvilket projekt hovedvinduet tilhører.
namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // MainWindow er programmets hovedvindue.
    // Klassen håndterer brugerens handlinger
    // og viser resultaterne fra CSV-importen.
    public partial class MainWindow : Window
    {
        // CONSTRUCTOR:
        // Opretter hovedvinduet og indlæser XAML.
        public MainWindow()
        {
            InitializeComponent();
        }

        // METODE (EVENT HANDLER):
        // Kaldes når medarbejderen klikker
        // på knappen "Vælg CSV-fil".
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter dialogvinduet til filvalg.
            OpenFileDialog dialog = new OpenFileDialog
            {
                // EGENSKAB:
                // Viser CSV-filer som standard.
                Filter = "CSV-filer (*.csv)|*.csv",

                // EGENSKAB:
                // Angiver overskriften i dialogvinduet.
                Title = "Vælg en eller flere CSV-filer",

                // EGENSKAB (BOOL):
                // Tillader at medarbejderen vælger
                // flere CSV-filer på én gang.
                Multiselect = true,

                // EGENSKAB (BOOL):
                // Kontrollerer at filerne findes.
                CheckFileExists = true
            };

            // BETINGELSE:
            // Hvis medarbejderen annullerer filvalget,
            // afsluttes metoden uden at importere.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // TRY/CATCH:
            // Forsøger at importere alle valgte filer
            // og håndterer eventuelle fejl.
            try
            {
                // OBJEKT:
                // Opretter vores masseimportservice.
                CsvMasseImportService importService = new();

                // METODEKALD:
                // Sender alle valgte CSV-filer
                // til den eksisterende service.
                // Resultatet returneres først,
                // når alle filer er behandlet.
                var alleBusbesoeg = importService.LaesFiler(
                    dialog.FileNames);

                // LINQ:
                // Grupperer alle busbesøg efter driftsdato
                // og sorterer datoerne kronologisk.
                var dage = alleBusbesoeg
                    .GroupBy(b => b.Driftsdato)
                    .OrderBy(g => g.Key)
                    .ToList();

                // VARIABEL (INT):
                // Beregner det samlede antal busbesøg.
                int antalBusser = alleBusbesoeg.Count;

                // LINQ:
                // Beregner de samlede opholdsminutter.
                int antalMinutter = alleBusbesoeg
                    .Sum(b => b.Opholdsminutter);

                // LINQ:
                // Tæller de udgangstider, som programmet
                // selv har beregnet.
                int beregnedeUdgange = alleBusbesoeg
                    .Count(b => b.ErUdgangstidBeregnet);

                // OBJEKT:
                // StringBuilder samler teksten,
                // som skal vises i hovedvinduet.
                StringBuilder resultat = new();

                // OUTPUT:
                // Viser status for CSV-importen.
                resultat.AppendLine("CSV-IMPORT GENNEMFØRT");
                resultat.AppendLine();

                // OUTPUT:
                // Viser hvor mange CSV-filer
                // medarbejderen har valgt.
                resultat.AppendLine(
                    $"Antal CSV-filer: {dialog.FileNames.Length}");

                // OUTPUT:
                // Viser antallet af forskellige driftsdatoer.
                resultat.AppendLine(
                    $"Antal driftsdage: {dage.Count}");

                // OUTPUT:
                // Viser antal Success-registreringer.
                resultat.AppendLine(
                    $"Success-registreringer: {antalBusser}");

                // OUTPUT:
                // Viser de samlede opholdsminutter.
                resultat.AppendLine(
                    $"Opholdsminutter: {antalMinutter}");

                // OUTPUT:
                // Viser automatisk beregnede udgangstider.
                resultat.AppendLine(
                    $"Beregnede udgangstider: {beregnedeUdgange}");

                // OUTPUT:
                // Tilføjer en tom linje og overskriften
                // til den daglige statistik.
                resultat.AppendLine();
                resultat.AppendLine("RESULTATER PR. DAG");
                resultat.AppendLine();

                // LØKKE (FOREACH):
                // Gennemgår ALLE importerede driftsdatoer.
                // Der er ingen begrænsning på otte dage.
                foreach (var dag in dage)
                {
                    // LINQ:
                    // Beregner hvor mange busbesøg
                    // der findes på den aktuelle dato.
                    int dagensBusser = dag.Count();

                    // LINQ:
                    // Beregner det samlede antal
                    // opholdsminutter for dagen.
                    int dagensMinutter = dag
                        .Sum(b => b.Opholdsminutter);

                    // OUTPUT:
                    // Viser dagens dato, antal busser
                    // og samlede opholdsminutter.
                    resultat.AppendLine(
                        $"{dag.Key:dd-MM-yyyy}: " +
                        $"{dagensBusser} busser, " +
                        $"{dagensMinutter} minutter");
                }

                // OUTPUT:
                // Viser den samlede statistik og
                // samtlige datoer i hovedvinduet.
                // ScrollViewer i XAML giver mulighed
                // for at rulle gennem hele oversigten.
                FilStatus.Text = resultat.ToString();
            }
            catch (Exception fejl)
            {
                // FEJLHÅNDTERING:
                // Hvis en fil ikke kan behandles,
                // vises en fejl for den samlede import.
                FilStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    "En eller flere filer kunne ikke behandles." +
                    Environment.NewLine +
                    fejl.Message;
            }
        }
    }
}

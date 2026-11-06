
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Fortæller, hvilket projekt vinduet tilhører.
namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // MainWindow er programmets hovedvindue.
    public partial class MainWindow : Window
    {
        // CONSTRUCTOR:
        // Starter og indlæser brugergrænsefladen.
        public MainWindow()
        {
            InitializeComponent();
        }

        // METODE (EVENT HANDLER):
        // Udføres, når medarbejderen klikker
        // på knappen "Vælg CSV-fil".
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter vinduet til valg af CSV-filer.
            OpenFileDialog dialog = new OpenFileDialog
            {
                // EGENSKAB:
                // Viser kun CSV-filer som standard.
                Filter = "CSV-filer (*.csv)|*.csv",

                // EGENSKAB:
                // Teksten øverst i filvælgeren.
                Title = "Vælg en eller flere CSV-filer",

                // EGENSKAB (BOOL):
                // Tillader valg af flere filer samtidig.
                Multiselect = true,

                // EGENSKAB (BOOL):
                // Kontrollér at filerne eksisterer.
                CheckFileExists = true
            };

            // BETINGELSE:
            // Stopper hvis medarbejderen trykker Annuller.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // ARRAY:
            // Indeholder alle valgte filplaceringer.
            string[] valgteFiler = dialog.FileNames;

            // TRY/CATCH:
            // Håndterer fejl under den samlede import.
            try
            {
                // OBJEKT:
                // Opretter vores CSV-importservice.
                CsvImportService importService =
                    new CsvImportService();

                // LISTE:
                // Her samles alle busbesøg fra filerne.
                List<Busbesoeg> alleBusbesoeg =
                    new List<Busbesoeg>();

                // LØKKE (FOREACH):
                // Gennemgår hver valgt CSV-fil.
                foreach (string filsti in valgteFiler)
                {
                    // METODEKALD:
                    // Læser alle Success-registreringer
                    // fra den aktuelle CSV-fil.
                    List<Busbesoeg> busserFraFil =
                        importService.LaesCsv(filsti);

                    // METODE:
                    // Tilføjer filens busbesøg til
                    // den samlede liste.
                    alleBusbesoeg.AddRange(busserFraFil);
                }

                // LINQ:
                // Grupperer alle busbesøg efter
                // driftsdato uanset hvilken fil,
                // registreringen kommer fra.
                var dage = alleBusbesoeg
                    .GroupBy(b => b.Driftsdato)
                    .OrderBy(g => g.Key)
                    .ToList();

                // BEREGNING:
                // Beregner antallet af busbesøg.
                int antalBusser = alleBusbesoeg.Count;

                // LINQ:
                // Beregner de samlede opholdsminutter.
                int antalMinutter = alleBusbesoeg
                    .Sum(b => b.Opholdsminutter);

                // LINQ:
                // Tæller hvor mange udgangstider
                // programmet selv har beregnet.
                int beregnedeUdgange = alleBusbesoeg
                    .Count(b => b.ErUdgangstidBeregnet);

                // OBJEKT:
                // Opbygger teksten med importresultatet.
                StringBuilder resultat = new StringBuilder();

                // OUTPUT:
                // Viser samlet statistik for importen.
                resultat.AppendLine("CSV-IMPORT GENNEMFØRT");
                resultat.AppendLine();

                resultat.AppendLine(
                    $"Antal CSV-filer: {valgteFiler.Length}");

                resultat.AppendLine(
                    $"Antal driftsdage: {dage.Count}");

                resultat.AppendLine(
                    $"Success-registreringer: {antalBusser}");

                resultat.AppendLine(
                    $"Opholdsminutter: {antalMinutter}");

                resultat.AppendLine(
                    $"Beregnede udgangstider: {beregnedeUdgange}");

                resultat.AppendLine();
                resultat.AppendLine("RESULTATER PR. DAG");

                // LØKKE (FOREACH):
                // Viser de første 8 driftsdatoer,
                // så resultatet passer bedre i vinduet.
                foreach (var dag in dage.Take(8))
                {
                    // LINQ:
                    // Beregner dagens opholdsminutter.
                    int dagensMinutter = dag
                        .Sum(b => b.Opholdsminutter);

                    // OUTPUT:
                    // Viser dato, busser og minutter.
                    resultat.AppendLine(
                        $"{dag.Key:dd-MM-yyyy}: " +
                        $"{dag.Count()} busser, " +
                        $"{dagensMinutter} minutter");
                }

                // BETINGELSE:
                // Viser hvor mange datoer der ikke
                // er plads til i den korte oversigt.
                if (dage.Count > 8)
                {
                    resultat.AppendLine(
                        $"... og {dage.Count - 8} øvrige driftsdage.");
                }

                // OUTPUT:
                // Viser resultatet i WPF-vinduet,
                // først når ALLE filer er læst korrekt.
                FilStatus.Text = resultat.ToString();
            }
            catch (Exception fejl)
            {
                // FEJLHÅNDTERING:
                // Hvis én fil fejler, afvises hele
                // den samlede import.
                // Ingen resultater bliver gemt.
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

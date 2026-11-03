
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Samler vores WPF-klasser.
namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // Programmets hovedvindue.
    public partial class MainWindow : Window
    {
        // KONSTRUKTØR:
        // Indlæser vinduets design fra XAML.
        public MainWindow()
        {
            InitializeComponent();
        }

        // EVENTHANDLER:
        // Kører, når medarbejderen klikker på CSV-knappen.
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter en filvælger.
            OpenFileDialog dialog = new OpenFileDialog();

            // EGENSKAB:
            // Overskrift på filvælgeren.
            dialog.Title = "Vælg Visit Records CSV";

            // EGENSKAB:
            // Viser CSV-filer.
            dialog.Filter = "CSV-filer (*.csv)|*.csv";

            // BETINGELSE:
            // Stopper, hvis medarbejderen annullerer.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // TRY/CATCH:
            // Håndterer fejl ved CSV-behandlingen.
            try
            {
                // OBJEKT:
                // Opretter vores CSV-importservice.
                CsvImportService importService =
                    new CsvImportService();

                // LISTE:
                // Læser CSV-filen og modtager
                // alle Success-registreringer som objekter.
                List<Busbesoeg> busser =
                    importService.LaesCsv(dialog.FileName);

                // BEREGNING / LINQ:
                // Tæller antallet af busbesøg.
                int antalBusser = busser.Count;

                // BEREGNING / LINQ:
                // Lægger alle opholdsminutter sammen.
                int samledeMinutter =
                    busser.Sum(b => b.Opholdsminutter);

                // BEREGNING / LINQ:
                // Tæller beregnede udgangstider.
                int beregnedeUdgangstider =
                    busser.Count(
                        b => b.ErUdgangstidBeregnet);

                // VARIABEL:
                // Henter filens navn uden mappestien.
                string filnavn =
                    Path.GetFileName(dialog.FileName);

                // VARIABEL:
                // Opretter en tekst med resultatet.
                string resultat =
                    $"Fil: {filnavn}\n" +
                    $"Success: {antalBusser}\n" +
                    $"Opholdsminutter: {samledeMinutter}\n" +
                    $"Beregnet udgangstid: " +
                    $"{beregnedeUdgangstider}\n\n";

                // LINQ:
                // Grupperer busbesøg efter driftsdato
                // og sorterer datoerne kronologisk.
                var dage = busser
                    .GroupBy(b => b.Driftsdato)
                    .OrderBy(g => g.Key);

                // LØKKE:
                // Viser busantal og minutter pr. driftsdag.
                foreach (var dag in dage)
                {
                    // BEREGNING:
                    // Lægger minutterne sammen for dagen.
                    int dagensMinutter =
                        dag.Sum(b => b.Opholdsminutter);

                    // TEKST:
                    // Tilføjer dagens resultater.
                    resultat +=
                        $"{dag.Key:dd-MM-yyyy}: " +
                        $"{dag.Count()} busser, " +
                        $"{dagensMinutter} minutter\n";
                }

                // EGENSKAB:
                // Viser resultatet i vores WPF-vindue.
                FilStatus.Text = resultat;
            }
            catch (Exception fejl)
            {
                // FEJLHÅNDTERING:
                // Ingen delvise resultater vises,
                // hvis CSV-filen ikke kan behandles.
                FilStatus.Text =
                    "CSV-filen kunne ikke behandles.\n" +
                    $"Fejl: {fejl.Message}";
            }
        }
    }
}

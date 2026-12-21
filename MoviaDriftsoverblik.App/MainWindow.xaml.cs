using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App
{
    // Hovedvinduet til MTC Driftsoverblik.
    public partial class MainWindow : Window
    {
        private readonly CsvKildearkivService _kildearkiv = new();

        private readonly CultureInfo _danskFormat =
            CultureInfo.GetCultureInfo("da-DK");

        public MainWindow()
        {
            InitializeComponent();
            OpdaterOversigt();

            // Genindlæser arkiverede filer ved opstart.
            Loaded += MainWindow_SQLLoaded;
        }

        // Håndterer valg og import af CSV-filer.
        private void VaelgCsv_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "CSV-filer (*.csv)|*.csv",
                Title = "Vælg en eller flere CSV-filer",
                Multiselect = true,
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                // Registrerer antallet af filer og busbesøg før import.
                int antalFilerFoer = _kildearkiv.HentFiler().Count;

                int antalBusbesoegFoer =
                    _kildearkiv.HentAktiveUnikkeBusbesoeg().Count;

                int nyeSuccessRaekker =
                    _kildearkiv.ImporterFiler(dialog.FileNames);

                // Beregner ændringerne efter importen.
                int antalNyeFiler =
                    _kildearkiv.HentFiler().Count - antalFilerFoer;

                int antalBusbesoegNu =
                    _kildearkiv.HentAktiveUnikkeBusbesoeg().Count;

                int antalTilkomne =
                    antalBusbesoegNu - antalBusbesoegFoer;

                OpdaterOversigt();

                // Viser resultatet af CSV-importen.
                StringBuilder status = new();

                status.AppendLine("CSV-IMPORT GENNEMFØRT");

                status.AppendLine(
                    $"Valgte CSV-filer: {dialog.FileNames.Length}");

                status.AppendLine(
                    $"Nye arkiverede filer: {antalNyeFiler}");

                status.AppendLine(
                    $"Nye originale Success-rækker: " +
                    $"{nyeSuccessRaekker.ToString("N0", _danskFormat)}");

                status.AppendLine(
                    $"Aktive unikke busbesøg: " +
                    $"{antalBusbesoegNu.ToString("N0", _danskFormat)}");

                if (antalTilkomne > 0)
                {
                    status.AppendLine(
                        $"Tilkomne/genaktiverede busbesøg: " +
                        $"{antalTilkomne.ToString("N0", _danskFormat)}");
                }

                if (antalNyeFiler == 0 && antalTilkomne == 0)
                {
                    status.AppendLine("Ingen ændringer i registret.");
                }

                ImportStatus.Text = status.ToString();
            }
            catch (Exception fejl)
            {
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // Opdaterer detaljerne, når brugeren vælger en anden driftsdato.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            OpdaterDetaljer();
        }

        // Åbner detaljeoversigten for den valgte driftsdato.
        private void VisBusbesoeg_Click(object sender, RoutedEventArgs e)
        {
            if (DriftsdatoValg.SelectedItem is not DateTime)
            {
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            OpdaterDetaljer();
            DetaljerTab.IsSelected = true;
        }

        // Viser busbesøg og nøgletal for den valgte driftsdato.
        private void OpdaterDetaljer()
        {
            if (DriftsdatoValg.SelectedItem is not DateTime valgtDato)
            {
                BusbesoegTabel.ItemsSource = null;

                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // Sorterer dagens busbesøg efter indgangstid og operatør.
            var dagensBusbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg()
                .Where(b => b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            int antalOriginaleSuccess = _kildearkiv
                .HentAktiveOriginaleSuccess()
                .Count(b => b.Driftsdato.Date == valgtDato.Date);

            int dagensMinutter =
                dagensBusbesoeg.Sum(b => b.Opholdsminutter);

            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Success: {antalOriginaleSuccess}  |  " +
                $"Busbesøg: {dagensBusbesoeg.Count}  |  " +
                $"Minutter: {dagensMinutter.ToString("N0", _danskFormat)}";

            BusbesoegTabel.ItemsSource = dagensBusbesoeg;
        }

        // Fjerner en driftsdato fra den aktive oversigt.
        private void SletDriftsdato_Click(object sender, RoutedEventArgs e)
        {
            if (DriftsdatoValg.SelectedItem is not DateTime valgtDato)
            {
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // Brugeren skal bekræfte fjernelsen.
            MessageBoxResult svar = MessageBox.Show(
                $"Vil du fjerne {valgtDato:dd-MM-yyyy} " +
                "fra den aktive driftsoversigt?" +
                Environment.NewLine +
                Environment.NewLine +
                "De originale CSV-filer bevares i kildearkivet.",
                "Bekræft fjernelse",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            int antalFjernede =
                _kildearkiv.SletDriftsdato(valgtDato);

            OpdaterOversigt();

            ImportStatus.Text =
                "DRIFTSDATO FJERNET" +
                Environment.NewLine +
                $"Dato: {valgtDato:dd-MM-yyyy}" +
                Environment.NewLine +
                $"Fjernede busbesøg: {antalFjernede}" +
                Environment.NewLine +
                "Originale CSV-data er bevaret.";
        }

        // Opdaterer driftsoversigten, detaljerne og graferne.
        private void OpdaterOversigt()
        {
            var busbesoeg = _kildearkiv.HentAktiveUnikkeBusbesoeg();

            // Henter aktive driftsdatoer i kronologisk rækkefølge.
            var datoer = busbesoeg
                .Select(b => b.Driftsdato.Date)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            DateTime? tidligereValgtDato =
                DriftsdatoValg.SelectedItem is DateTime dato
                    ? dato
                    : null;

            DriftsdatoValg.ItemsSource = datoer;

            // Bevarer den valgte dato, hvis den stadig er aktiv.
            if (tidligereValgtDato.HasValue &&
                datoer.Contains(tidligereValgtDato.Value))
            {
                DriftsdatoValg.SelectedItem = tidligereValgtDato.Value;
            }
            else
            {
                DriftsdatoValg.SelectedItem =
                    datoer.Count > 0 ? datoer[0] : null;
            }

            OpdaterDetaljer();
            OpdaterGrafer();

            if (busbesoeg.Count == 0)
            {
                FilStatus.Text = "Ingen aktive busbesøg.";
                return;
            }

            // Beregner nøgletal for den aktive driftsoversigt.
            int antalDage = datoer.Count;

            int originaleSuccess =
                _kildearkiv.HentAktiveOriginaleSuccess().Count;

            int unikkeBusbesoeg = busbesoeg.Count;

            int opholdsminutter =
                busbesoeg.Sum(b => b.Opholdsminutter);

            int beregnedeUdgange =
                busbesoeg.Count(b => b.ErUdgangstidBeregnet);

            // Samler nøgletallene til visning i hovedvinduet.
            StringBuilder resultat = new();

            resultat.AppendLine("DRIFTSOVERBLIK");
            resultat.AppendLine();

            resultat.AppendLine(
                $"Driftsdage: {antalDage}");

            resultat.AppendLine(
                $"Originale Success: " +
                $"{originaleSuccess.ToString("N0", _danskFormat)}");

            resultat.AppendLine(
                $"Unikke busbesøg: " +
                $"{unikkeBusbesoeg.ToString("N0", _danskFormat)}");

            resultat.AppendLine(
                $"Opholdsminutter: " +
                $"{opholdsminutter.ToString("N0", _danskFormat)}");

            resultat.AppendLine(
                $"Beregnede udgangstider: {beregnedeUdgange}");

            FilStatus.Text = resultat.ToString();
        }
    }
}
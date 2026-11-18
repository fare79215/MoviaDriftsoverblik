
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
    // Hovedvinduet i vores WPF-applikation.
    public partial class MainWindow : Window
    {
        // Opbevarer CSV-filer og registreringer.
        private readonly CsvKildearkivService
            _kildearkiv = new();

        // Dansk formatering af tal.
        private readonly CultureInfo _danskFormat =
            CultureInfo.GetCultureInfo("da-DK");

        // CONSTRUCTOR
        // Udføres når hovedvinduet oprettes.
        public MainWindow()
        {
            // Initialiserer brugergrænsefladen.
            InitializeComponent();

            // Opdaterer vores driftsoverblik.
            OpdaterOversigt();

            // MIDLERTIDIG SQL-TEST
            // Tester forbindelsen til SQL Server.
            try
            {
                SqlForbindelseService sqlService = new();

                string databasenavn =
                    sqlService.HentAktivDatabase();

                MessageBox.Show(
                    $"Forbindelse oprettet til: {databasenavn}",
                    "SQL Server",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception fejl)
            {
                MessageBox.Show(
                    $"SQL-forbindelsen fejlede:\n{fejl.Message}",
                    "SQL Server",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // EVENT HANDLER
        // Udføres når brugeren vælger CSV-filer.
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Åbner en dialog til valg af CSV-filer.
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "CSV-filer (*.csv)|*.csv",
                Title = "Vælg en eller flere CSV-filer",
                Multiselect = true,
                CheckFileExists = true
            };

            // Stopper hvis brugeren annullerer.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                // Antal filer før import.
                int antalFilerFoer =
                    _kildearkiv.HentFiler().Count;

                // Antal aktive busbesøg før import.
                int antalBusbesoegFoer =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // Importerer filerne.
                int nyeSuccessRaekker =
                    _kildearkiv.ImporterFiler(
                        dialog.FileNames);

                // Finder antal nye arkiverede filer.
                int antalNyeFiler =
                    _kildearkiv.HentFiler().Count
                    - antalFilerFoer;

                // Finder antal aktive busbesøg.
                int antalBusbesoegNu =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // Finder tilkomne eller genaktiverede besøg.
                int antalTilkomne =
                    antalBusbesoegNu
                    - antalBusbesoegFoer;

                // Opdaterer brugergrænsefladen.
                OpdaterOversigt();

                // Opbygger importstatus.
                StringBuilder status = new();

                status.AppendLine(
                    "CSV-IMPORT GENNEMFØRT");

                status.AppendLine(
                    $"Valgte CSV-filer: " +
                    $"{dialog.FileNames.Length}");

                status.AppendLine(
                    $"Nye arkiverede filer: " +
                    $"{antalNyeFiler}");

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

                if (antalNyeFiler == 0 &&
                    antalTilkomne == 0)
                {
                    status.AppendLine(
                        "Ingen ændringer i registret.");
                }

                // Viser importresultatet.
                ImportStatus.Text =
                    status.ToString();
            }
            catch (Exception fejl)
            {
                // Viser en eventuel importfejl.
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // EVENT HANDLER
        // Udføres når den valgte dato ændres.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            OpdaterDetaljer();
        }

        // EVENT HANDLER
        // Udføres når brugeren vælger Vis busbesøg.
        private void VisBusbesoeg_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Kontrollerer at en dato er valgt.
            if (DriftsdatoValg.SelectedItem
                is not DateTime)
            {
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // Opdaterer detaljeoversigten.
            OpdaterDetaljer();

            // Skifter til detaljefanen.
            DetaljerTab.IsSelected = true;
        }

        // METODE
        // Viser busbesøg for den valgte dato.
        private void OpdaterDetaljer()
        {
            // Ingen dato valgt.
            if (DriftsdatoValg.SelectedItem
                is not DateTime valgtDato)
            {
                BusbesoegTabel.ItemsSource = null;

                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // Henter busbesøg for driftsdatoen.
            // Driftsdato følger bussens indgangstid.
            var dagensBusbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg()
                .Where(b =>
                    b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            // Antal originale Success-registreringer.
            int antalOriginaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count(b =>
                        b.Driftsdato.Date == valgtDato.Date);

            // Samlede opholdsminutter for dagen.
            int dagensMinutter = dagensBusbesoeg
                .Sum(b => b.Opholdsminutter);

            // Viser dagens nøgletal.
            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Success: {antalOriginaleSuccess}  |  " +
                $"Busbesøg: {dagensBusbesoeg.Count}  |  " +
                $"Minutter: {dagensMinutter.ToString("N0", _danskFormat)}";

            // Binder listen til DataGrid.
            BusbesoegTabel.ItemsSource =
                dagensBusbesoeg;
        }

        // EVENT HANDLER
        // Fjerner en dato fra den aktive oversigt.
        // Originale filer og registreringer bevares.
        private void SletDriftsdato_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Kontrollerer at en dato er valgt.
            if (DriftsdatoValg.SelectedItem
                is not DateTime valgtDato)
            {
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // Beder brugeren bekræfte.
            MessageBoxResult svar = MessageBox.Show(
                $"Vil du fjerne {valgtDato:dd-MM-yyyy} " +
                "fra den aktive driftsoversigt?" +
                Environment.NewLine +
                Environment.NewLine +
                "De originale CSV-filer bevares " +
                "i kildearkivet.",
                "Bekræft fjernelse",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            // Stopper hvis brugeren vælger Nej.
            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // Fjerner datoen fra den aktive oversigt.
            int antalFjernede =
                _kildearkiv.SletDriftsdato(
                    valgtDato);

            // Opdaterer brugergrænsefladen.
            OpdaterOversigt();

            // Viser resultatet.
            ImportStatus.Text =
                "DRIFTSDATO FJERNET" +
                Environment.NewLine +
                $"Dato: {valgtDato:dd-MM-yyyy}" +
                Environment.NewLine +
                $"Fjernede busbesøg: {antalFjernede}" +
                Environment.NewLine +
                "Originale CSV-data er bevaret.";
        }

        // METODE
        // Opdaterer den samlede driftsoversigt.
        private void OpdaterOversigt()
        {
            // Henter aktive busbesøg.
            var busbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg();

            // Finder og sorterer alle driftsdatoer.
            var datoer = busbesoeg
                .Select(b => b.Driftsdato.Date)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            // Husker tidligere valgt dato.
            DateTime? tidligereValgtDato =
                DriftsdatoValg.SelectedItem
                    is DateTime dato
                        ? dato
                        : null;

            // Opdaterer datovælgeren.
            DriftsdatoValg.ItemsSource = datoer;

            // Bevarer tidligere dato hvis muligt.
            if (tidligereValgtDato.HasValue &&
                datoer.Contains(
                    tidligereValgtDato.Value))
            {
                DriftsdatoValg.SelectedItem =
                    tidligereValgtDato.Value;
            }
            else
            {
                // Vælger første dato eller ingen.
                DriftsdatoValg.SelectedItem =
                    datoer.Count > 0
                        ? datoer[0]
                        : null;
            }

            // Opdaterer detaljevisningen.
            OpdaterDetaljer();

            // Ingen aktive busbesøg.
            if (busbesoeg.Count == 0)
            {
                FilStatus.Text =
                    "Ingen aktive busbesøg.";

                return;
            }

            // Antal driftsdage.
            int antalDage = datoer.Count;

            // Antal originale Success-registreringer.
            int originaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count;

            // Antal unikke busbesøg.
            int unikkeBusbesoeg = busbesoeg.Count;

            // Samlede opholdsminutter.
            int opholdsminutter = busbesoeg
                .Sum(b => b.Opholdsminutter);

            // Antal beregnede udgangstider.
            int beregnedeUdgange = busbesoeg
                .Count(b => b.ErUdgangstidBeregnet);

            // Opbygger driftsoverblikket.
            StringBuilder resultat = new();

            resultat.AppendLine(
                "DRIFTSOVERBLIK");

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
                $"Beregnede udgangstider: " +
                $"{beregnedeUdgange}");

            // Viser resultatet i WPF-vinduet.
            FilStatus.Text = resultat.ToString();
        }
    }
}

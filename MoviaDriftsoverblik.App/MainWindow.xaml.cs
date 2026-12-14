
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
        // Opbevarer originale CSV-filer og busregistreringer.
        private readonly CsvKildearkivService _kildearkiv = new();

        // Dansk formatering af tal.
        private readonly CultureInfo _danskFormat =
            CultureInfo.GetCultureInfo("da-DK");

        // Starter vinduet og SQL-genindlæsningen.
        public MainWindow()
        {
            InitializeComponent();

            // Viser en tom oversigt ved opstart.
            OpdaterOversigt();

            // Henter gemte data fra SQL, når vinduet åbnes.
            Loaded += MainWindow_SQLLoaded;
        }

        // Åbner filvælgeren og importerer CSV-filer.
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "CSV-filer (*.csv)|*.csv",
                Title = "Vælg en eller flere CSV-filer",
                Multiselect = true,
                CheckFileExists = true
            };

            // Stopper hvis filvalget annulleres.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                // Antal filer inden import.
                int antalFilerFoer =
                    _kildearkiv.HentFiler().Count;

                // Antal aktive busbesøg inden import.
                int antalBusbesoegFoer =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // Importerer de valgte CSV-filer.
                int nyeSuccessRaekker =
                    _kildearkiv.ImporterFiler(
                        dialog.FileNames);

                // Beregner antallet af nye kildefiler.
                int antalNyeFiler =
                    _kildearkiv.HentFiler().Count
                    - antalFilerFoer;

                // Antal aktive busbesøg efter import.
                int antalBusbesoegNu =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // Beregner tilkomne eller genaktiverede besøg.
                int antalTilkomne =
                    antalBusbesoegNu
                    - antalBusbesoegFoer;

                // Opdaterer oversigt, tabel og grafer.
                OpdaterOversigt();

                // Opbygger importstatus.
                StringBuilder status = new();

                status.AppendLine(
                    "CSV-IMPORT GENNEMFØRT");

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

                // Informerer hvis importen ikke ændrede noget.
                if (antalNyeFiler == 0 &&
                    antalTilkomne == 0)
                {
                    status.AppendLine(
                        "Ingen ændringer i registret.");
                }

                ImportStatus.Text = status.ToString();
            }
            catch (Exception fejl)
            {
                // Viser fejl uden at lukke WPF-programmet.
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // Opdaterer detaljer ved ændret datovalg.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            OpdaterDetaljer();
        }

        // Åbner detaljefanen for den valgte dato.
        private void VisBusbesoeg_Click(
            object sender,
            RoutedEventArgs e)
        {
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

            OpdaterDetaljer();

            // Skifter til fanen med individuelle busbesøg.
            DetaljerTab.IsSelected = true;
        }

        // Viser dagens busregistreringer i DataGrid.
        private void OpdaterDetaljer()
        {
            if (DriftsdatoValg.SelectedItem
                is not DateTime valgtDato)
            {
                BusbesoegTabel.ItemsSource = null;

                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // Finder aktive, unikke besøg for datoen.
            var dagensBusbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg()
                .Where(b =>
                    b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            // Tæller originale Success-rækker.
            int antalOriginaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count(b =>
                        b.Driftsdato.Date == valgtDato.Date);

            // Summerer minutter fra unikke busbesøg.
            int dagensMinutter = dagensBusbesoeg
                .Sum(b => b.Opholdsminutter);

            // Viser nøgletal for den valgte dato.
            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Success: {antalOriginaleSuccess}  |  " +
                $"Busbesøg: {dagensBusbesoeg.Count}  |  " +
                $"Minutter: " +
                $"{dagensMinutter.ToString("N0", _danskFormat)}";

            // Viser busregistreringerne i tabellen.
            BusbesoegTabel.ItemsSource =
                dagensBusbesoeg;
        }

        // Skjuler en driftsdato fra den aktive oversigt.
        private void SletDriftsdato_Click(
            object sender,
            RoutedEventArgs e)
        {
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

            // Brugeren skal bekræfte ændringen.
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

            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // Skjuler datoen uden at slette originaldata.
            int antalFjernede =
                _kildearkiv.SletDriftsdato(valgtDato);

            // Opdaterer også graferne.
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

        // Opdaterer hele brugergrænsefladens driftsoverblik.
        private void OpdaterOversigt()
        {
            // Henter aktive besøg uden dobbelte transaktioner.
            var busbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg();

            // Finder alle aktive driftsdatoer.
            var datoer = busbesoeg
                .Select(b => b.Driftsdato.Date)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            // Gemmer tidligere datovalg.
            DateTime? tidligereValgtDato =
                DriftsdatoValg.SelectedItem
                    is DateTime dato
                        ? dato
                        : null;

            // Opdaterer datoerne i ComboBox.
            DriftsdatoValg.ItemsSource = datoer;

            if (tidligereValgtDato.HasValue &&
                datoer.Contains(tidligereValgtDato.Value))
            {
                // Bevarer den tidligere valgte dato.
                DriftsdatoValg.SelectedItem =
                    tidligereValgtDato.Value;
            }
            else
            {
                // Vælger første dato, hvis en findes.
                DriftsdatoValg.SelectedItem =
                    datoer.Count > 0
                        ? datoer[0]
                        : null;
            }

            // Opdaterer detaljetabellen.
            OpdaterDetaljer();

            // NYT I TRIN 32.17:
            // Opdaterer begge søjlediagrammer.
            OpdaterGrafer();

            // Ingen aktive busbesøg.
            if (busbesoeg.Count == 0)
            {
                FilStatus.Text =
                    "Ingen aktive busbesøg.";

                return;
            }

            // Antal aktive driftsdatoer.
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
                $"Beregnede udgangstider: " +
                $"{beregnedeUdgange}");

            // Viser tallene i den samlede oversigt.
            FilStatus.Text = resultat.ToString();
        }
    }
}

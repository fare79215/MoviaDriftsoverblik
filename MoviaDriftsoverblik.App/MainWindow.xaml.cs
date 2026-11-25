
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Services;

// Namespace angiver, hvilket projekt klassen tilhører.
namespace MoviaDriftsoverblik.App
{
    // MainWindow styrer vores WPF-brugergrænseflade.
    // partial betyder, at klassen kan fordeles på flere filer.
    public partial class MainWindow : Window
    {
        // Opbevarer importerede CSV-filer og Success-registreringer
        // i programmets hukommelse.
        private readonly CsvKildearkivService
            _kildearkiv = new();

        // Bruges til at vise tal i dansk format.
        // Eksempel: 1504 vises som 1.504.
        private readonly CultureInfo _danskFormat =
            CultureInfo.GetCultureInfo("da-DK");

        // CONSTRUCTOR:
        // Kaldes automatisk, når MainWindow oprettes.
        public MainWindow()
        {
            // Initialiserer kontrollerne fra MainWindow.xaml.
            InitializeComponent();

            // Viser den eksisterende driftsoversigt.
            OpdaterOversigt();

            // NYT I TRIN 32.16:
            // Når vinduet er indlæst, henter vi gemte data
            // automatisk fra SQL Server.
            Loaded += MainWindow_SQLLoaded;
        }

        // EVENT HANDLER:
        // Udføres når brugeren klikker på "Vælg CSV-filer".
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Åbner Windows-dialogen til valg af CSV-filer.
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
                // Registrerer antallet af arkiverede filer
                // inden den nye import.
                int antalFilerFoer =
                    _kildearkiv.HentFiler().Count;

                // Registrerer antal aktive unikke busbesøg
                // før importen.
                int antalBusbesoegFoer =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // Importerer de valgte CSV-filer.
                // Servicen bevarer originale Success-rækker
                // og filernes originale indhold.
                int nyeSuccessRaekker =
                    _kildearkiv.ImporterFiler(
                        dialog.FileNames);

                // Beregner antallet af nye arkiverede filer.
                int antalNyeFiler =
                    _kildearkiv.HentFiler().Count
                    - antalFilerFoer;

                // Henter antal aktive unikke busbesøg.
                int antalBusbesoegNu =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // Finder hvor mange busbesøg der er
                // tilkommet eller genaktiveret.
                int antalTilkomne =
                    antalBusbesoegNu
                    - antalBusbesoegFoer;

                // Opdaterer brugergrænsefladen.
                OpdaterOversigt();

                // Opbygger en statusbesked.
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

                // Viser tilkomne eller genaktiverede besøg.
                if (antalTilkomne > 0)
                {
                    status.AppendLine(
                        $"Tilkomne/genaktiverede busbesøg: " +
                        $"{antalTilkomne.ToString("N0", _danskFormat)}");
                }

                // Viser besked hvis importen ikke ændrede arkivet.
                if (antalNyeFiler == 0 &&
                    antalTilkomne == 0)
                {
                    status.AppendLine(
                        "Ingen ændringer i registret.");
                }

                // Viser status i WPF.
                ImportStatus.Text =
                    status.ToString();
            }
            catch (Exception fejl)
            {
                // Viser fejl uden at lukke programmet.
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // EVENT HANDLER:
        // Kaldes når brugeren vælger en anden driftsdato.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            // Viser oplysninger for den nye dato.
            OpdaterDetaljer();
        }

        // EVENT HANDLER:
        // Udføres når brugeren klikker på "Vis busbesøg".
        private void VisBusbesoeg_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Kontrollerer at en gyldig dato er valgt.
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

            // Opdaterer busbesøgene for datoen.
            OpdaterDetaljer();

            // Åbner fanen "Busbesøg pr. dato".
            DetaljerTab.IsSelected = true;
        }

        // METODE:
        // Viser busbesøg for den valgte driftsdato.
        private void OpdaterDetaljer()
        {
            // Kontrollerer at en dato er valgt.
            if (DriftsdatoValg.SelectedItem
                is not DateTime valgtDato)
            {
                // Rydder tabellen hvis ingen dato er valgt.
                BusbesoegTabel.ItemsSource = null;

                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // LINQ:
            // Finder aktive unikke busbesøg,
            // der hører til den valgte driftsdato.
            //
            // Driftsdatoen bestemmes af indgangstiden.
            var dagensBusbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg()
                .Where(b =>
                    b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            // Tæller de originale Success-registreringer.
            int antalOriginaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count(b =>
                        b.Driftsdato.Date == valgtDato.Date);

            // Summerer dagens opholdsminutter
            // fra de unikke busbesøg.
            int dagensMinutter = dagensBusbesoeg
                .Sum(b => b.Opholdsminutter);

            // Viser dagens nøgletal.
            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Success: {antalOriginaleSuccess}  |  " +
                $"Busbesøg: {dagensBusbesoeg.Count}  |  " +
                $"Minutter: {dagensMinutter.ToString("N0", _danskFormat)}";

            // Data Binding:
            // Viser listen i WPF's DataGrid.
            BusbesoegTabel.ItemsSource =
                dagensBusbesoeg;
        }

        // EVENT HANDLER:
        // Udføres når brugeren klikker på "Slet valgt dato".
        //
        // Kun den aktive visning påvirkes.
        // Originale CSV-filer og Success-rækker bevares.
        private void SletDriftsdato_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Kontrollerer om en driftsdato er valgt.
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

            // Beder brugeren om bekræftelse.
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

            // Afbryder hvis brugeren vælger Nej.
            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // Fjerner datoen fra den aktive visning.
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

        // METODE:
        // Opdaterer den samlede driftsoversigt.
        //
        // Vi viser:
        // - Antal driftsdage
        // - Originale Success-rækker
        // - Unikke busbesøg
        // - Opholdsminutter
        // - Beregnede udgangstider
        private void OpdaterOversigt()
        {
            // Henter alle aktive unikke busbesøg.
            var busbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg();

            // Finder alle aktive driftsdatoer
            // og sorterer dem kronologisk.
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

            // Opdaterer listen i datovælgeren.
            DriftsdatoValg.ItemsSource = datoer;

            // Bevarer tidligere dato, hvis den stadig findes.
            if (tidligereValgtDato.HasValue &&
                datoer.Contains(
                    tidligereValgtDato.Value))
            {
                DriftsdatoValg.SelectedItem =
                    tidligereValgtDato.Value;
            }
            else
            {
                // Vælger første dato eller ingen dato.
                DriftsdatoValg.SelectedItem =
                    datoer.Count > 0
                        ? datoer[0]
                        : null;
            }

            // Opdaterer busbesøgstabellen.
            OpdaterDetaljer();

            // Hvis ingen aktive busbesøg findes,
            // vises en kort besked.
            if (busbesoeg.Count == 0)
            {
                FilStatus.Text =
                    "Ingen aktive busbesøg.";

                return;
            }

            // Antal aktive driftsdatoer.
            int antalDage = datoer.Count;

            // Antal originale Success-registreringer
            // på aktive driftsdatoer.
            int originaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count;

            // Antal aktive unikke busbesøg.
            int unikkeBusbesoeg = busbesoeg.Count;

            // Samlede opholdsminutter fra de unikke busbesøg.
            int opholdsminutter = busbesoeg
                .Sum(b => b.Opholdsminutter);

            // Tæller busbesøg hvor udgangstiden er beregnet.
            int beregnedeUdgange = busbesoeg
                .Count(b => b.ErUdgangstidBeregnet);

            // Opbygger tekst til den samlede oversigt.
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

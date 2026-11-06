
using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Angiver projektets namespace.
namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // MainWindow håndterer brugergrænsefladen.
    //
    // Klassen viser både samlet statistik
    // og detaljerede busregistreringer.
    public partial class MainWindow : Window
    {
        // PRIVAT FELT:
        // Gemmer importerede busbesøg i hukommelsen,
        // så vi kan hente detaljer, kontrollere dubletter
        // og slette importerede datoer.
        private readonly DriftsdagRegisterService
            _driftsdagRegister = new();

        // CONSTRUCTOR:
        // Initialiserer hovedvinduet.
        public MainWindow()
        {
            // METODE:
            // Indlæser vores XAML-brugergrænseflade.
            InitializeComponent();

            // METODEKALD:
            // Viser en tom oversigt ved opstart.
            OpdaterOversigt();
        }

        // EVENT HANDLER:
        // Kaldes når brugeren klikker på
        // knappen til CSV-import.
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter dialogen til valg af CSV-filer.
            OpenFileDialog dialog = new OpenFileDialog
            {
                // FILTER:
                // Viser CSV-filer i dialogvinduet.
                Filter = "CSV-filer (*.csv)|*.csv",

                // TEKST:
                // Viser filvælgerens overskrift.
                Title = "Vælg en eller flere CSV-filer",

                // BOOL:
                // Tillader valg af flere filer.
                Multiselect = true,

                // BOOL:
                // Kontrollerer at filerne eksisterer.
                CheckFileExists = true
            };

            // BETINGELSE:
            // Afbryder hvis brugeren ikke vælger filer.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // TRY/CATCH:
            // Håndterer fejl under CSV-importen.
            try
            {
                // OBJEKT:
                // Opretter vores eksisterende importservice.
                CsvMasseImportService importService = new();

                // METODEKALD:
                // Læser alle valgte CSV-filer og
                // returnerer gyldige busbesøg.
                var nyeBusbesoeg = importService.LaesFiler(
                    dialog.FileNames);

                // METODEKALD:
                // Gemmer busbesøgene i vores register.
                // Registret udfører den eksisterende
                // dubletkontrol.
                _driftsdagRegister.ImporterBusbesoeg(
                    nyeBusbesoeg);

                // METODEKALD:
                // Opdaterer både statistik og detaljeliste.
                OpdaterOversigt();

                // OUTPUT:
                // Viser en besked om gennemført import.
                ImportStatus.Text =
                    "CSV-IMPORT GENNEMFØRT" +
                    Environment.NewLine +
                    $"CSV-filer valgt: {dialog.FileNames.Length}" +
                    Environment.NewLine +
                    $"Nye busbesøg: {nyeBusbesoeg.Count}";
            }
            catch (Exception fejl)
            {
                // FEJLHÅNDTERING:
                // Viser fejl uden at overskrive
                // allerede importerede busbesøg.
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // NY EVENT HANDLER:
        // Kaldes når brugeren vælger en anden
        // driftsdato i ComboBox.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            // METODEKALD:
            // Opdaterer listen over busregistreringer
            // til den valgte dato.
            OpdaterDetaljer();
        }

        // NY EVENT HANDLER:
        // Kaldes når brugeren klikker
        // på knappen "Vis busbesøg".
        private void VisBusbesoeg_Click(
            object sender,
            RoutedEventArgs e)
        {
            // BETINGELSE:
            // Kontrollerer at en dato er valgt.
            if (DriftsdatoValg.SelectedItem is not DateTime)
            {
                // MESSAGEBOX:
                // Beder brugeren vælge en dato.
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // METODEKALD:
            // Opdaterer busbesøgene for datoen.
            OpdaterDetaljer();

            // EGENSKAB:
            // Skifter automatisk til detaljefanen.
            DetaljerTab.IsSelected = true;
        }

        // NY METODE:
        // Finder og viser alle busbesøg
        // fra den aktuelt valgte dato.
        private void OpdaterDetaljer()
        {
            // BETINGELSE:
            // Kontrollerer at en dato er valgt.
            if (DriftsdatoValg.SelectedItem is not DateTime valgtDato)
            {
                // DATAGRID:
                // Fjerner tidligere registreringer,
                // hvis ingen dato er valgt.
                BusbesoegTabel.ItemsSource = null;

                // OUTPUT:
                // Viser en vejledning til brugeren.
                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // METODEKALD:
            // Henter de importerede busbesøg
            // fra vores eksisterende register.
            var alleBusbesoeg =
                _driftsdagRegister.HentAlle();

            // LINQ:
            // Where filtrerer registreringerne
            // efter den valgte kalenderdato.
            //
            // OrderBy sorterer efter indgangstid.
            // ThenBy sorterer efter operatør,
            // hvis flere busser har samme tidspunkt.
            // ToList opretter listen til DataGrid.
            var busbesoegForDato = alleBusbesoeg
                .Where(b => b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            // LINQ:
            // Beregner de samlede opholdsminutter
            // for den valgte dato.
            int dagensMinutter = busbesoegForDato
                .Sum(b => b.Opholdsminutter);

            // OUTPUT:
            // Viser dato, busantal og minutter.
            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Busbesøg: {busbesoegForDato.Count}  |  " +
                $"Opholdsminutter: {dagensMinutter}";

            // DATABINDING:
            // Kobler listen af Busbesoeg-objekter
            // direkte til tabellen i vores XAML.
            //
            // DataGrid opretter én række pr. objekt.
            BusbesoegTabel.ItemsSource = busbesoegForDato;
        }

        // EVENT HANDLER:
        // Sletter busbesøg fra den valgte dato
        // efter brugerens bekræftelse.
        private void SletDriftsdato_Click(
            object sender,
            RoutedEventArgs e)
        {
            // BETINGELSE:
            // Kontrollerer om der er valgt en dato.
            if (DriftsdatoValg.SelectedItem is not DateTime valgtDato)
            {
                MessageBox.Show(
                    "Vælg en driftsdato, som skal slettes.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // MESSAGEBOX:
            // Beder brugeren bekræfte sletningen.
            MessageBoxResult svar = MessageBox.Show(
                $"Vil du slette alle busbesøg fra " +
                $"{valgtDato:dd-MM-yyyy}?" +
                Environment.NewLine +
                Environment.NewLine +
                "Denne handling fjerner alle " +
                "registreringer for den valgte dato.",
                "Bekræft sletning",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            // BETINGELSE:
            // Stopper hvis brugeren ikke vælger Ja.
            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // METODEKALD:
            // Sletter registreringerne fra registret.
            int antalSlettede =
                _driftsdagRegister.SletDriftsdato(valgtDato);

            // METODEKALD:
            // Opdaterer både statistik, datovælger
            // og detaljerede busregistreringer.
            OpdaterOversigt();

            // OUTPUT:
            // Viser resultatet af sletningen.
            ImportStatus.Text =
                "DRIFTSDATO SLETTET" +
                Environment.NewLine +
                $"Dato: {valgtDato:dd-MM-yyyy}" +
                Environment.NewLine +
                $"Slettede busbesøg: {antalSlettede}";
        }

        // METODE:
        // Opdaterer den samlede statistik,
        // datovælgeren og den detaljerede liste.
        private void OpdaterOversigt()
        {
            // METODEKALD:
            // Henter alle importerede busbesøg.
            var alleBusbesoeg =
                _driftsdagRegister.HentAlle();

            // LINQ:
            // Grupperer busbesøg efter dato
            // og sorterer datoerne kronologisk.
            var dage = alleBusbesoeg
                .GroupBy(b => b.Driftsdato.Date)
                .OrderBy(g => g.Key)
                .ToList();

            // LINQ:
            // Opretter en liste over alle datoer.
            var datoer = dage
                .Select(d => d.Key)
                .ToList();

            // VARIABEL:
            // Husker brugerens tidligere valgte dato,
            // hvis den stadig findes efter opdateringen.
            DateTime? tidligereValgtDato =
                DriftsdatoValg.SelectedItem is DateTime dato
                    ? dato
                    : null;

            // COMBOBOX:
            // Opdaterer listen med importerede datoer.
            DriftsdatoValg.ItemsSource = datoer;

            // BETINGELSE:
            // Vælger en dato, hvis der findes registreringer.
            if (datoer.Count > 0)
            {
                // BETINGELSE:
                // Bevarer den tidligere dato, hvis
                // den stadig er i listen.
                if (tidligereValgtDato.HasValue &&
                    datoer.Contains(tidligereValgtDato.Value))
                {
                    DriftsdatoValg.SelectedItem =
                        tidligereValgtDato.Value;
                }
                else
                {
                    // Vælger den første dato automatisk.
                    DriftsdatoValg.SelectedItem = datoer[0];
                }
            }
            else
            {
                // Fjerner datovalget, hvis registret er tomt.
                DriftsdatoValg.SelectedItem = null;
            }

            // METODEKALD:
            // Opdaterer også de detaljerede busbesøg.
            OpdaterDetaljer();

            // BETINGELSE:
            // Stopper hvis der ikke er nogen data.
            if (alleBusbesoeg.Count == 0)
            {
                FilStatus.Text =
                    "Ingen importerede driftsdatoer.";

                return;
            }

            // VARIABEL:
            // Beregner samlet antal busbesøg.
            int antalBusser = alleBusbesoeg.Count;

            // LINQ:
            // Beregner samlede opholdsminutter.
            int antalMinutter = alleBusbesoeg
                .Sum(b => b.Opholdsminutter);

            // LINQ:
            // Tæller automatisk beregnede udgangstider.
            int beregnedeUdgange = alleBusbesoeg
                .Count(b => b.ErUdgangstidBeregnet);

            // OBJEKT:
            // Samler statistikken som tekst.
            StringBuilder resultat = new();

            // OUTPUT:
            // Viser den samlede statistik.
            resultat.AppendLine("SAMLET DRIFTSOVERBLIK");
            resultat.AppendLine();

            resultat.AppendLine(
                $"Antal driftsdage: {dage.Count}");

            resultat.AppendLine(
                $"Success-registreringer: {antalBusser}");

            resultat.AppendLine(
                $"Opholdsminutter: {antalMinutter}");

            resultat.AppendLine(
                $"Beregnede udgangstider: {beregnedeUdgange}");

            // OUTPUT:
            // Overskrift til den daglige statistik.
            resultat.AppendLine();
            resultat.AppendLine("RESULTATER PR. DAG");
            resultat.AppendLine();

            // FOREACH:
            // Gennemgår alle de importerede datoer.
            foreach (var dag in dage)
            {
                // LINQ:
                // Tæller dagens busbesøg.
                int dagensBusser = dag.Count();

                // LINQ:
                // Beregner dagens opholdsminutter.
                int dagensMinutter = dag
                    .Sum(b => b.Opholdsminutter);

                // OUTPUT:
                // Viser statistik for den aktuelle dato.
                resultat.AppendLine(
                    $"{dag.Key:dd-MM-yyyy}: " +
                    $"{dagensBusser} busser, " +
                    $"{dagensMinutter} minutter");
            }

            // OUTPUT:
            // Viser alle resultater i den første fane.
            FilStatus.Text = resultat.ToString();
        }
    }
}

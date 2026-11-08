
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Angiver hvilket projekt hovedvinduet tilhører.
namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // MainWindow styrer programmets brugergrænseflade.
    //
    // Klassen har følgende opgaver:
    // 1. Importere originale CSV-filer.
    // 2. Vise et enkelt driftsoverblik.
    // 3. Vise busbesøg for en bestemt dato.
    // 4. Fjerne en dato fra den aktive oversigt.
    // 5. Genaktivere datoer ved genimport.
    //
    // Alle originale Success-registreringer
    // bevares i vores kildearkivservice.
    public partial class MainWindow : Window
    {
        // PRIVAT FELT:
        // Gemmer vores kildearkivservice.
        //
        // Servicen opbevarer:
        // - Originale CSV-filer.
        // - Alle Success-registreringer.
        // - Unikke busbesøg.
        // - Aktive og skjulte driftsdatoer.
        //
        // Oplysningerne ligger foreløbig
        // kun i programmets hukommelse.
        private readonly CsvKildearkivService
            _kildearkiv = new();

        // PRIVAT FELT:
        // Anvendes til dansk talformatering.
        //
        // Eksempel:
        // 4151 bliver vist som 4.151.
        private readonly CultureInfo _danskFormat =
            CultureInfo.GetCultureInfo("da-DK");

        // CONSTRUCTOR:
        // Kaldes når hovedvinduet oprettes.
        public MainWindow()
        {
            // METODE:
            // Initialiserer brugergrænsefladen
            // fra MainWindow.xaml.
            InitializeComponent();

            // METODE:
            // Viser den samlede oversigt
            // ved programmets opstart.
            OpdaterOversigt();
        }

        // EVENT HANDLER:
        // Udføres når medarbejderen klikker
        // på knappen "Vælg CSV-filer".
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter dialogen til filvalg.
            OpenFileDialog dialog = new OpenFileDialog
            {
                // FILTER:
                // Tillader valg af CSV-filer.
                Filter = "CSV-filer (*.csv)|*.csv",

                // TEKST:
                // Overskrift i filvælgeren.
                Title = "Vælg en eller flere CSV-filer",

                // BOOL:
                // Tillader valg af flere filer
                // i samme import.
                Multiselect = true,

                // BOOL:
                // Kontrollerer at filerne eksisterer.
                CheckFileExists = true
            };

            // BETINGELSE:
            // Hvis medarbejderen annullerer,
            // afslutter vi metoden.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // TRY/CATCH:
            // Håndterer fejl under importen.
            try
            {
                // VARIABEL:
                // Registrerer antal arkiverede filer,
                // inden vi starter importen.
                int antalFilerFoer =
                    _kildearkiv.HentFiler().Count;

                // VARIABEL:
                // Registrerer antal aktive busbesøg,
                // inden importen starter.
                int antalBusbesoegFoer =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // METODE:
                // Sender alle valgte filer
                // til vores kildearkivservice.
                //
                // Servicen læser Success-rækkerne
                // og bevarer originalfilerne.
                //
                // Identiske filer arkiveres
                // ikke flere gange.
                int nyeSuccessRaekker =
                    _kildearkiv.ImporterFiler(
                        dialog.FileNames);

                // BEREGNING:
                // Finder antal nye arkiverede filer.
                int antalNyeFiler =
                    _kildearkiv.HentFiler().Count
                    - antalFilerFoer;

                // VARIABEL:
                // Finder antal aktive, unikke busbesøg
                // efter importen.
                int antalBusbesoegNu =
                    _kildearkiv
                        .HentAktiveUnikkeBusbesoeg()
                        .Count;

                // BEREGNING:
                // Finder antallet af tilkomne
                // eller genaktiverede busbesøg.
                int antalTilkomne =
                    antalBusbesoegNu
                    - antalBusbesoegFoer;

                // METODE:
                // Opdaterer driftsoverblikket,
                // datovælgeren og detaljelisten.
                OpdaterOversigt();

                // STRINGBUILDER:
                // Opbygger en kort importstatus.
                StringBuilder status = new();

                // OUTPUT:
                // Fortæller at importen
                // er gennemført uden fejl.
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

                // BETINGELSE:
                // Viser hvor mange busbesøg
                // der er tilkommet eller genaktiveret.
                if (antalTilkomne > 0)
                {
                    status.AppendLine(
                        $"Tilkomne/genaktiverede busbesøg: " +
                        $"{antalTilkomne.ToString("N0", _danskFormat)}");
                }

                // BETINGELSE:
                // Hvis der ikke er nye filer
                // eller aktive busbesøg.
                if (antalNyeFiler == 0 &&
                    antalTilkomne == 0)
                {
                    status.AppendLine(
                        "Ingen ændringer i registret.");
                }

                // OUTPUT:
                // Viser resultatet i brugerfladen.
                ImportStatus.Text =
                    status.ToString();
            }
            catch (Exception fejl)
            {
                // FEJLHÅNDTERING:
                // Viser årsagen hvis importen fejler.
                //
                // Eksisterende arkiverede data
                // skal ikke påvirkes.
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // EVENT HANDLER:
        // Kaldes når medarbejderen vælger
        // en anden driftsdato i ComboBox.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            // METODE:
            // Opdaterer detaljevisningen
            // til den valgte dato.
            OpdaterDetaljer();
        }

        // EVENT HANDLER:
        // Udføres når medarbejderen klikker
        // på "Vis busbesøg".
        private void VisBusbesoeg_Click(
            object sender,
            RoutedEventArgs e)
        {
            // BETINGELSE:
            // Kontrollerer om en dato er valgt.
            if (DriftsdatoValg.SelectedItem
                is not DateTime)
            {
                // MESSAGEBOX:
                // Informerer medarbejderen.
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // METODE:
            // Opdaterer detaljelisten.
            OpdaterDetaljer();

            // EGENSKAB:
            // Skifter automatisk til fanen
            // "Busbesøg pr. dato".
            DetaljerTab.IsSelected = true;
        }

        // METODE:
        // Finder og viser de aktive busbesøg
        // for den valgte driftsdato.
        private void OpdaterDetaljer()
        {
            // BETINGELSE:
            // Kontrollerer om der er valgt
            // en gyldig dato.
            if (DriftsdatoValg.SelectedItem
                is not DateTime valgtDato)
            {
                // DATAGRID:
                // Fjerner eventuelle tidligere
                // viste busregistreringer.
                BusbesoegTabel.ItemsSource = null;

                // OUTPUT:
                // Viser en kort besked.
                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // LINQ:
            // Henter aktive, unikke busbesøg
            // for den valgte driftsdato.
            //
            // Driftsdatoen bestemmes af
            // bussens indgangstid.
            //
            // Sorterer efter indgangstid
            // og derefter operatørkode.
            var dagensBusbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg()
                .Where(b =>
                    b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            // LINQ:
            // Tæller originale Success-rækker
            // for den valgte driftsdato.
            int antalOriginaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count(b =>
                        b.Driftsdato.Date == valgtDato.Date);

            // LINQ:
            // Beregner dagens opholdsminutter
            // for de unikke busbesøg.
            int dagensMinutter = dagensBusbesoeg
                .Sum(b => b.Opholdsminutter);

            // OUTPUT:
            // Viser en kort status over dagen.
            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Success: {antalOriginaleSuccess}  |  " +
                $"Busbesøg: {dagensBusbesoeg.Count}  |  " +
                $"Minutter: {dagensMinutter.ToString("N0", _danskFormat)}";

            // DATABINDING:
            // Kobler listen direkte til DataGrid.
            //
            // DataGrid viser én række
            // pr. unikt busbesøg.
            BusbesoegTabel.ItemsSource =
                dagensBusbesoeg;
        }

        // EVENT HANDLER:
        // Udføres når medarbejderen klikker
        // på "Slet valgt dato".
        //
        // VIGTIGT:
        // Vi skjuler kun datoen
        // fra den aktive oversigt.
        //
        // De originale Success-registreringer
        // og CSV-filer bevares i kildearkivet.
        private void SletDriftsdato_Click(
            object sender,
            RoutedEventArgs e)
        {
            // BETINGELSE:
            // Kontrollerer om der er valgt
            // en driftsdato.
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

            // MESSAGEBOX:
            // Beder medarbejderen bekræfte
            // fjernelsen af den valgte dato.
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

            // BETINGELSE:
            // Stopper hvis medarbejderen
            // vælger Nej.
            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // METODE:
            // Fjerner driftsdatoen
            // fra den aktive oversigt.
            int antalFjernede =
                _kildearkiv.SletDriftsdato(
                    valgtDato);

            // METODE:
            // Opdaterer brugergrænsefladen.
            OpdaterOversigt();

            // OUTPUT:
            // Viser en kort bekræftelse.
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
        // Opdaterer vores samlede driftsoverblik.
        //
        // Vi viser kun de vigtigste nøgletal:
        // - Driftsdage.
        // - Originale Success-rækker.
        // - Unikke busbesøg.
        // - Opholdsminutter.
        // - Beregnede udgangstider.
        //
        // Lange tekstoversigter og tekniske
        // kildearkivoplysninger vises ikke.
        private void OpdaterOversigt()
        {
            // LISTE:
            // Henter alle aktive, unikke busbesøg.
            var busbesoeg = _kildearkiv
                .HentAktiveUnikkeBusbesoeg();

            // LINQ:
            // Finder alle aktive driftsdatoer
            // og sorterer dem kronologisk.
            var datoer = busbesoeg
                .Select(b => b.Driftsdato.Date)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            // DATETIME:
            // Husker den tidligere valgte dato.
            DateTime? tidligereValgtDato =
                DriftsdatoValg.SelectedItem
                    is DateTime dato
                        ? dato
                        : null;

            // COMBOBOX:
            // Opdaterer listen over driftsdatoer.
            DriftsdatoValg.ItemsSource = datoer;

            // BETINGELSE:
            // Bevarer tidligere valgte dato,
            // hvis den stadig findes.
            if (tidligereValgtDato.HasValue &&
                datoer.Contains(
                    tidligereValgtDato.Value))
            {
                DriftsdatoValg.SelectedItem =
                    tidligereValgtDato.Value;
            }
            else
            {
                // COMBOBOX:
                // Vælger første dato hvis muligt.
                //
                // Ellers fjernes datovalget.
                DriftsdatoValg.SelectedItem =
                    datoer.Count > 0
                        ? datoer[0]
                        : null;
            }

            // METODE:
            // Opdaterer tabellen med busbesøg.
            OpdaterDetaljer();

            // BETINGELSE:
            // Hvis der ikke findes aktive
            // busbesøg, viser vi kun en
            // kort informationsbesked.
            if (busbesoeg.Count == 0)
            {
                FilStatus.Text =
                    "Ingen aktive busbesøg.";

                return;
            }

            // VARIABEL:
            // Antal aktive driftsdatoer.
            int antalDage = datoer.Count;

            // LINQ:
            // Tæller alle originale Success-rækker
            // på de aktive driftsdatoer.
            //
            // Gentagne transaktioner bevares
            // i denne optælling.
            int originaleSuccess =
                _kildearkiv
                    .HentAktiveOriginaleSuccess()
                    .Count;

            // VARIABEL:
            // Antal aktive, unikke busbesøg.
            int unikkeBusbesoeg = busbesoeg.Count;

            // LINQ:
            // Beregner samlede opholdsminutter
            // ud fra unikke busbesøg.
            //
            // Dermed undgår vi dobbeltoptælling
            // af samme transaktion.
            int opholdsminutter = busbesoeg
                .Sum(b => b.Opholdsminutter);

            // LINQ:
            // Tæller de busbesøg hvor
            // udgangstiden er blevet beregnet.
            //
            // Beregning foretages i CsvImportService,
            // hvis den originale udgangstid mangler.
            int beregnedeUdgange = busbesoeg
                .Count(b => b.ErUdgangstidBeregnet);

            // STRINGBUILDER:
            // Opbygger vores enkle driftsoverblik.
            StringBuilder resultat = new();

            // OUTPUT:
            // Viser en kort overskrift.
            resultat.AppendLine(
                "DRIFTSOVERBLIK");

            resultat.AppendLine();

            // OUTPUT:
            // Antal driftsdage.
            resultat.AppendLine(
                $"Driftsdage: {antalDage}");

            // OUTPUT:
            // Antal originale Success-rækker.
            resultat.AppendLine(
                $"Originale Success: " +
                $"{originaleSuccess.ToString("N0", _danskFormat)}");

            // OUTPUT:
            // Antal unikke busbesøg.
            resultat.AppendLine(
                $"Unikke busbesøg: " +
                $"{unikkeBusbesoeg.ToString("N0", _danskFormat)}");

            // OUTPUT:
            // Samlede opholdsminutter.
            resultat.AppendLine(
                $"Opholdsminutter: " +
                $"{opholdsminutter.ToString("N0", _danskFormat)}");

            // OUTPUT:
            // Antal beregnede udgangstider.
            resultat.AppendLine(
                $"Beregnede udgangstider: " +
                $"{beregnedeUdgange}");

            // OUTPUT:
            // Viser resultatet i den første fane.
            FilStatus.Text = resultat.ToString();
        }
    }
}

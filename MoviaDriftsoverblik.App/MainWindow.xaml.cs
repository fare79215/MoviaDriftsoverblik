
using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Angiver hvilket projekt vores hovedvindue tilhører.
namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // MainWindow er programmets hovedvindue.
    //
    // Klassen håndterer:
    // 1. Import af CSV-filer.
    // 2. Visning af samlet importoversigt.
    // 3. Visning af detaljerede busbesøg.
    // 4. Valg og sletning af driftsdatoer.
    // 5. Beskeder om import og dubletter.
    public partial class MainWindow : Window
    {
        // PRIVAT FELT:
        // Opretter vores registerservice.
        //
        // Servicen gemmer de importerede busbesøg
        // og kontrollerer dubletter via TransaktionsId.
        //
        // readonly betyder, at selve referencefeltet
        // ikke kan udskiftes efter initialisering.
        private readonly DriftsdagRegisterService
            _driftsdagRegister = new();

        // CONSTRUCTOR:
        // Kaldes automatisk når hovedvinduet oprettes.
        public MainWindow()
        {
            // METODE:
            // Indlæser brugergrænsefladen fra MainWindow.xaml.
            InitializeComponent();

            // METODEKALD:
            // Viser en tom oversigt ved programstart.
            OpdaterOversigt();
        }

        // EVENT HANDLER:
        // Kaldes når brugeren klikker på
        // knappen "Vælg CSV-filer".
        private void VaelgCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter et dialogvindue,
            // hvor brugeren kan vælge CSV-filer.
            OpenFileDialog dialog = new OpenFileDialog
            {
                // FILTER:
                // Tillader valg af CSV-filer.
                Filter = "CSV-filer (*.csv)|*.csv",

                // EGENSKAB:
                // Viser dialogvinduets overskrift.
                Title = "Vælg en eller flere CSV-filer",

                // BOOL:
                // Tillader at vælge flere CSV-filer
                // i samme import.
                Multiselect = true,

                // BOOL:
                // Kontrollerer at filerne eksisterer.
                CheckFileExists = true
            };

            // BETINGELSE:
            // Hvis brugeren annullerer filvalget,
            // afsluttes metoden uden at importere.
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // TRY/CATCH:
            // Håndterer importen og eventuelle fejl.
            try
            {
                // OBJEKT:
                // Opretter vores eksisterende
                // CsvMasseImportService.
                CsvMasseImportService importService = new();

                // METODEKALD:
                // Læser alle valgte CSV-filer.
                //
                // CsvImportService validerer hver fil,
                // mens CsvMasseImportService samler
                // registreringerne i én liste.
                var nyeBusbesoeg = importService.LaesFiler(
                    dialog.FileNames);

                // METODEKALD:
                // Sender registreringerne til vores register.
                //
                // DriftsdagRegisterService undersøger,
                // om TransaktionsId allerede findes.
                //
                // Metoden returnerer antallet af
                // busbesøg, der faktisk blev tilføjet.
                int antalNye =
                    _driftsdagRegister.ImporterBusbesoeg(
                        nyeBusbesoeg);

                // VARIABEL (INT):
                // Beregner antallet af dubletter.
                //
                // Vi trækker antallet af reelt nye
                // busbesøg fra antallet af indlæste
                // Success-registreringer.
                int antalDubletter =
                    nyeBusbesoeg.Count - antalNye;

                // METODEKALD:
                // Opdaterer samlet oversigt,
                // datovælger og detaljeret liste.
                OpdaterOversigt();

                // BETINGELSE:
                // Hvis ingen nye busbesøg blev tilføjet,
                // vises en anden overskrift.
                string overskrift = antalNye == 0
                    ? "INGEN NYE BUSBESØG"
                    : "CSV-IMPORT GENNEMFØRT";

                // OUTPUT:
                // Viser resultatet af CSV-importen.
                //
                // N0 formaterer tal med
                // tusindtalsseparator.
                //
                // Eksempel:
                // Indlæste registreringer: 4.151
                // Frasorterede dubletter: 10
                // Importerede busbesøg: 4.141
                ImportStatus.Text =
                    overskrift +
                    Environment.NewLine +
                    $"CSV-filer valgt: {dialog.FileNames.Length}" +
                    Environment.NewLine +
                    $"Indlæste registreringer: {nyeBusbesoeg.Count:N0}" +
                    Environment.NewLine +
                    $"Frasorterede dubletter: {antalDubletter:N0}" +
                    Environment.NewLine +
                    $"Importerede busbesøg: {antalNye:N0}";
            }
            catch (Exception fejl)
            {
                // FEJLHÅNDTERING:
                // Hvis der opstår en fejl,
                // vises fejlbeskeden i hovedvinduet.
                //
                // Allerede importerede busbesøg
                // bliver ikke slettet.
                ImportStatus.Text =
                    "CSV-IMPORT AFVIST" +
                    Environment.NewLine +
                    fejl.Message;
            }
        }

        // EVENT HANDLER:
        // Kaldes når brugeren vælger en anden
        // driftsdato i ComboBox.
        private void DriftsdatoValg_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            // METODEKALD:
            // Opdaterer den detaljerede liste
            // til den valgte driftsdato.
            OpdaterDetaljer();
        }

        // EVENT HANDLER:
        // Kaldes når brugeren klikker
        // på knappen "Vis busbesøg".
        private void VisBusbesoeg_Click(
            object sender,
            RoutedEventArgs e)
        {
            // BETINGELSE:
            // Kontrollerer om brugeren
            // har valgt en driftsdato.
            if (DriftsdatoValg.SelectedItem is not DateTime)
            {
                // MESSAGEBOX:
                // Informerer brugeren om,
                // at en dato skal vælges.
                MessageBox.Show(
                    "Vælg først en driftsdato.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // RETURN:
                // Afslutter metoden.
                return;
            }

            // METODEKALD:
            // Henter alle busbesøg for den valgte dato.
            OpdaterDetaljer();

            // EGENSKAB:
            // Skifter automatisk til fanen,
            // der indeholder detaljeregistreringerne.
            DetaljerTab.IsSelected = true;
        }

        // METODE:
        // Opdaterer den detaljerede oversigt
        // over busbesøg for en bestemt dato.
        private void OpdaterDetaljer()
        {
            // BETINGELSE:
            // Kontrollerer at en dato er valgt.
            //
            // Pattern matching bruges til
            // at hente den valgte DateTime.
            if (DriftsdatoValg.SelectedItem is not DateTime valgtDato)
            {
                // DATAGRID:
                // Fjerner tidligere viste registreringer.
                BusbesoegTabel.ItemsSource = null;

                // OUTPUT:
                // Viser en vejledning til brugeren.
                DetaljerStatus.Text =
                    "Vælg en driftsdato for at se busbesøg.";

                return;
            }

            // METODEKALD:
            // Henter alle importerede busbesøg
            // fra DriftsdagRegisterService.
            var alleBusbesoeg =
                _driftsdagRegister.HentAlle();

            // LINQ:
            // Where filtrerer efter driftsdato.
            //
            // Driftsdato beregnes i Busbesoeg
            // ud fra Indgangstid.Date.
            //
            // OrderBy sorterer efter indgangstid.
            // ThenBy sorterer derefter efter operatør.
            // ToList opretter resultatlisten.
            var busbesoegForDato = alleBusbesoeg
                .Where(b => b.Driftsdato.Date == valgtDato.Date)
                .OrderBy(b => b.Indgangstid)
                .ThenBy(b => b.OperatoerKode)
                .ToList();

            // LINQ:
            // Beregner de samlede opholdsminutter
            // for den valgte driftsdato.
            int dagensMinutter = busbesoegForDato
                .Sum(b => b.Opholdsminutter);

            // OUTPUT:
            // Viser dato, antal busbesøg
            // og samlede opholdsminutter.
            DetaljerStatus.Text =
                $"Dato: {valgtDato:dd-MM-yyyy}  |  " +
                $"Busbesøg: {busbesoegForDato.Count}  |  " +
                $"Opholdsminutter: {dagensMinutter}";

            // DATABINDING:
            // Kobler listen af Busbesoeg-objekter
            // til DataGrid i MainWindow.xaml.
            //
            // Der oprettes én række pr. busbesøg.
            BusbesoegTabel.ItemsSource = busbesoegForDato;
        }

        // EVENT HANDLER:
        // Kaldes når brugeren klikker
        // på knappen "Slet valgt dato".
        private void SletDriftsdato_Click(
            object sender,
            RoutedEventArgs e)
        {
            // BETINGELSE:
            // Kontrollerer om en driftsdato er valgt.
            if (DriftsdatoValg.SelectedItem is not DateTime valgtDato)
            {
                // MESSAGEBOX:
                // Viser besked hvis ingen dato er valgt.
                MessageBox.Show(
                    "Vælg en driftsdato, som skal slettes.",
                    "Ingen dato valgt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // MESSAGEBOX:
            // Beder brugeren bekræfte sletningen.
            //
            // Brugeren kan vælge Ja eller Nej.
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
            // Hvis brugeren vælger Nej,
            // sker der ingen sletning.
            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // METODEKALD:
            // Sletter alle registreringer,
            // hvor Driftsdato svarer til valgtDato.
            //
            // Driftsdato kommer fra indgangstiden.
            //
            // Returnerer antallet af slettede busbesøg.
            int antalSlettede =
                _driftsdagRegister.SletDriftsdato(valgtDato);

            // METODEKALD:
            // Opdaterer den samlede oversigt
            // og den detaljerede liste.
            OpdaterOversigt();

            // OUTPUT:
            // Informerer brugeren om sletningen.
            ImportStatus.Text =
                "DRIFTSDATO SLETTET" +
                Environment.NewLine +
                $"Dato: {valgtDato:dd-MM-yyyy}" +
                Environment.NewLine +
                $"Slettede busbesøg: {antalSlettede}";
        }

        // METODE:
        // Opdaterer den samlede importoversigt,
        // driftsdatoerne og detaljeregistreringerne.
        //
        // Kaldes:
        // 1. Når programmet starter.
        // 2. Efter en CSV-import.
        // 3. Efter sletning af en driftsdato.
        private void OpdaterOversigt()
        {
            // METODEKALD:
            // Henter alle importerede busbesøg.
            var alleBusbesoeg =
                _driftsdagRegister.HentAlle();

            // LINQ:
            // GroupBy grupperer busbesøg
            // efter deres driftsdato.
            //
            // OrderBy sorterer datoerne kronologisk.
            // ToList gemmer grupperne i en liste.
            var dage = alleBusbesoeg
                .GroupBy(b => b.Driftsdato.Date)
                .OrderBy(g => g.Key)
                .ToList();

            // LINQ:
            // Opretter en liste med alle
            // tilgængelige driftsdatoer.
            var datoer = dage
                .Select(d => d.Key)
                .ToList();

            // VARIABEL:
            // Husker hvilken dato brugeren
            // havde valgt før opdateringen.
            DateTime? tidligereValgtDato =
                DriftsdatoValg.SelectedItem is DateTime dato
                    ? dato
                    : null;

            // COMBOBOX:
            // Opdaterer listen med driftsdatoer.
            DriftsdatoValg.ItemsSource = datoer;

            // BETINGELSE:
            // Hvis der findes driftsdatoer,
            // skal en af dem vælges.
            if (datoer.Count > 0)
            {
                // BETINGELSE:
                // Bevarer den tidligere valgte dato,
                // hvis den stadig findes.
                if (tidligereValgtDato.HasValue &&
                    datoer.Contains(tidligereValgtDato.Value))
                {
                    DriftsdatoValg.SelectedItem =
                        tidligereValgtDato.Value;
                }
                else
                {
                    // EGENSKAB:
                    // Vælger den første dato i listen.
                    DriftsdatoValg.SelectedItem = datoer[0];
                }
            }
            else
            {
                // EGENSKAB:
                // Fjerner valget hvis listen er tom.
                DriftsdatoValg.SelectedItem = null;
            }

            // METODEKALD:
            // Opdaterer den detaljerede liste.
            OpdaterDetaljer();

            // BETINGELSE:
            // Hvis registret er tomt,
            // vises en besked og metoden afsluttes.
            if (alleBusbesoeg.Count == 0)
            {
                FilStatus.Text =
                    "Ingen importerede driftsdatoer.";

                return;
            }

            // VARIABEL (INT):
            // Tæller det samlede antal busbesøg.
            int antalBusser = alleBusbesoeg.Count;

            // LINQ:
            // Beregner det samlede antal
            // opholdsminutter.
            int antalMinutter = alleBusbesoeg
                .Sum(b => b.Opholdsminutter);

            // LINQ:
            // Tæller hvor mange udgangstider
            // der blev beregnet automatisk.
            int beregnedeUdgange = alleBusbesoeg
                .Count(b => b.ErUdgangstidBeregnet);

            // OBJEKT:
            // StringBuilder samler al tekst,
            // før den vises i vores WPF-vindue.
            StringBuilder resultat = new();

            // OUTPUT:
            // Viser overskriften til importoversigten.
            resultat.AppendLine("SAMLET DRIFTSOVERBLIK");
            resultat.AppendLine();

            // OUTPUT:
            // Viser hvor mange driftsdage
            // der findes i registret.
            resultat.AppendLine(
                $"Antal driftsdage: {dage.Count}");

            // OUTPUT:
            // Viser hvor mange unikke busbesøg
            // der er registreret efter dubletkontrol.
            resultat.AppendLine(
                $"Success-registreringer: {antalBusser}");

            // OUTPUT:
            // Viser de samlede opholdsminutter.
            resultat.AppendLine(
                $"Opholdsminutter: {antalMinutter}");

            // OUTPUT:
            // Viser antal automatisk
            // beregnede udgangstider.
            resultat.AppendLine(
                $"Beregnede udgangstider: {beregnedeUdgange}");

            // OUTPUT:
            // Tilføjer en overskrift
            // til den daglige oversigt.
            resultat.AppendLine();
            resultat.AppendLine("RESULTATER PR. DAG");
            resultat.AppendLine();

            // LØKKE (FOREACH):
            // Gennemgår alle importerede driftsdatoer.
            foreach (var dag in dage)
            {
                // LINQ:
                // Beregner antal busbesøg
                // for den aktuelle driftsdato.
                int dagensBusser = dag.Count();

                // LINQ:
                // Beregner de samlede opholdsminutter
                // for den aktuelle driftsdato.
                int dagensMinutter = dag
                    .Sum(b => b.Opholdsminutter);

                // OUTPUT:
                // Viser dagens dato, busser og minutter.
                resultat.AppendLine(
                    $"{dag.Key:dd-MM-yyyy}: " +
                    $"{dagensBusser} busser, " +
                    $"{dagensMinutter} minutter");
            }

            // OUTPUT:
            // Viser resultaterne i fanen
            // "Samlet oversigt".
            FilStatus.Text = resultat.ToString();
        }
    }
}

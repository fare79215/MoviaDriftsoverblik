
using System.Windows;
using Microsoft.Win32;

namespace MoviaDriftsoverblik.App
{
    // KLASSE:
    // MainWindow er vores WPF-vindue.
    // partial betyder, at klassen også har en del,
    // som WPF automatisk genererer fra XAML.
    public partial class MainWindow : Window
    {
        // KONSTRUKTØR:
        // Kaldes, når MainWindow bliver oprettet.
        public MainWindow()
        {
            // METODE:
            // Indlæser elementerne fra MainWindow.xaml.
            InitializeComponent();
        }

        // METODE / EVENTHANDLER:
        // Kaldes, når medarbejderen klikker på CSV-knappen.
        private void VaelgCsv_Click(object sender, RoutedEventArgs e)
        {
            // OBJEKT:
            // Opretter et dialogvindue til valg af fil.
            OpenFileDialog dialog = new OpenFileDialog();

            // EGENSKAB:
            // Bestemmer dialogvinduets overskrift.
            dialog.Title = "Vælg Visit Records CSV";

            // EGENSKAB:
            // Filtrerer visningen til CSV-filer.
            dialog.Filter = "CSV-filer (*.csv)|*.csv";

            // BETINGELSE:
            // Fortsætter kun, hvis brugeren har valgt en fil.
            if (dialog.ShowDialog() == true)
            {
                // VARIABEL:
                // Gemmer filnavnet uden mappens placering.
                string filnavn = System.IO.Path.GetFileName(
                    dialog.FileName
                );

                // EGENSKAB:
                // Ændrer teksten i vores WPF-vindue.
                FilStatus.Text = $"Valgt fil: {filnavn}";
            }
        }
    }
}

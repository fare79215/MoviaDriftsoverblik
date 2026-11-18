
using System.Windows;

// Navnerummet for vores WPF-applikation.
namespace MoviaDriftsoverblik.App
{
    // App-klassen styrer applikationens opstart.
    //
    // public:
    // Klassen kan bruges af andre dele af programmet.
    //
    // partial:
    // En del af klassen bliver automatisk
    // genereret af WPF ud fra App.xaml.
    //
    // : Application:
    // Klassen arver fra WPF's Application-klasse.
    public partial class App : Application
    {
        // Vi har ingen ekstra opstartslogik her.
        //
        // MainWindow indeholder i stedet
        // vores CSV-import, driftsoverblik
        // og øvrige funktioner.
    }
}

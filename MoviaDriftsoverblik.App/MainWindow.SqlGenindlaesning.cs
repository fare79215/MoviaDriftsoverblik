
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App
{
    // Håndterer indlæsning fra SQL ved WPF-opstart.
    public partial class MainWindow
    {
        private bool _sqlIndlaesningStartet;

        private async void MainWindow_SQLLoaded(
            object sender,
            RoutedEventArgs e)
        {
            // Forhindrer gentagen indlæsning.
            if (_sqlIndlaesningStartet)
                return;

            _sqlIndlaesningStartet = true;

            ImportStatus.Text =
                "Henter arkiverede CSV-filer fra SQL Server ...";

            try
            {
                // Henter SQL-data uden at blokere WPF.
                List<ArkiveretCsvFil> filer =
                    await Task.Run(() =>
                    {
                        SqlForbindelseService sql = new();

                        CsvSqlLaeseRepository repository =
                            new(sql);

                        return repository.HentAlleArkiveredeFiler();
                    });

                // Lægger data i programmets kildearkiv.
                int nyeFiler =
                    _kildearkiv.IndlaesArkiveredeFiler(filer);

                // Opdaterer WPF-oversigten.
                OpdaterOversigt();

                ImportStatus.Text =
                    $"SQL-indlæsning gennemført: {filer.Count} " +
                    $"fil(er) i databasen, {nyeFiler} nye " +
                    "fil(er) indlæst i programmet.";
            }
            catch (Exception fejl)
            {
                // Almindelig CSV-import kan fortsat benyttes.
                ImportStatus.Text =
                    "SQL-indlæsning kunne ikke gennemføres: " +
                    fejl.Message;
            }
        }
    }
}

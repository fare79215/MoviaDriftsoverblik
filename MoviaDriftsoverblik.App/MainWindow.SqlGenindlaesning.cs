using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App
{
    // Genindlæser arkiverede CSV-filer ved programmets opstart.
    public partial class MainWindow
    {
        private bool _sqlIndlaesningStartet;

        private async void MainWindow_SQLLoaded(
            object sender,
            RoutedEventArgs e)
        {
            // Forhindrer gentagen indlæsning ved opstart.
            if (_sqlIndlaesningStartet)
            {
                return;
            }

            _sqlIndlaesningStartet = true;

            ImportStatus.Text =
                "Henter arkiverede CSV-filer fra SQL Server ...";

            try
            {
                // Henter data i baggrunden, så brugergrænsefladen forbliver aktiv.
                List<ArkiveretCsvFil> filer = await Task.Run(() =>
                {
                    SqlForbindelseService sql = new();

                    CsvSqlLaeseRepository repository = new(sql);

                    return repository.HentAlleArkiveredeFiler();
                });

                // Tilføjer de arkiverede filer til programmets kildearkiv.
                int nyeFiler = _kildearkiv.IndlaesArkiveredeFiler(filer);

                OpdaterOversigt();

                ImportStatus.Text =
                    $"SQL-indlæsning gennemført: {filer.Count} " +
                    $"fil(er) i databasen, {nyeFiler} nye " +
                    "fil(er) indlæst i programmet.";
            }
            catch (Exception fejl)
            {
                // CSV-import kan fortsat benyttes ved fejl i SQL-indlæsningen.
                ImportStatus.Text =
                    "SQL-indlæsning kunne ikke gennemføres: " +
                    fejl.Message;
            }
        }
    }
}
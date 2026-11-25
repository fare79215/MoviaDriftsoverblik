
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App
{
    // Denne del af MainWindow håndterer SQL-arkivering.
    // partial betyder, at MainWindow er fordelt på flere filer.
    public partial class MainWindow
    {
        private async void GemTilSql_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Henter CSV-filerne fra vores kildearkiv.
            List<ArkiveretCsvFil> filer =
                _kildearkiv.HentFiler();

            if (filer.Count == 0)
            {
                MessageBox.Show(
                    "Importér først en eller flere CSV-filer.",
                    "Ingen filer at gemme",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            // Medarbejderen skal bekræfte lagringen.
            MessageBoxResult svar = MessageBox.Show(
                $"Vil du arkivere {filer.Count} CSV-fil(er) og deres " +
                "Success-registreringer i SQL Server?\n\n" +
                "Filer med samme indhold bliver ikke gemt to gange.",
                "Bekræft SQL-arkivering",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (svar != MessageBoxResult.Yes)
                return;

            // Forhindrer gentagne klik under arkivering.
            Button? knap = sender as Button;

            if (knap != null)
                knap.IsEnabled = false;

            int behandledeFiler = 0;

            ImportStatus.Text =
                "Gemmer CSV-arkivet i SQL Server ...";

            try
            {
                // Task.Run holder WPF-vinduet responsivt,
                // mens databasearbejdet udføres.
                await Task.Run(() =>
                {
                    SqlForbindelseService sqlForbindelse = new();

                    CsvSqlArkiveringsService arkivering = new(
                        sqlForbindelse,
                        new CsvSuccessRegistreringRepository());

                    foreach (ArkiveretCsvFil fil in filer)
                    {
                        // Gemmer fil og Success-rækker samlet.
                        arkivering.GemArkiveretFil(fil);

                        behandledeFiler++;
                    }
                });

                ImportStatus.Text =
                    $"SQL-arkivering gennemført: {behandledeFiler} " +
                    "CSV-fil(er) kontrolleret og arkiveret.";

                MessageBox.Show(
                    "SQL-arkiveringen er gennemført.",
                    "SQL Server",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception fejl)
            {
                // Tidligere gennemførte filer kan være
                // gemt, selvom en senere fil fejler.
                ImportStatus.Text =
                    $"SQL-arkivering afbrudt efter {behandledeFiler} " +
                    $"gennemførte fil(er).\n{fejl.Message}";

                MessageBox.Show(
                    "SQL-arkiveringen blev afbrudt. Tidligere " +
                    "gennemførte filer kan stadig ligge i databasen.\n\n" +
                    fejl.Message,
                    "Fejl ved SQL-arkivering",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                // Aktiverer knappen igen.
                if (knap != null)
                    knap.IsEnabled = true;
            }
        }
    }
}

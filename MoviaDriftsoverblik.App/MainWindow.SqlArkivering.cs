using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App
{
    // Håndterer arkivering af CSV-filer fra brugergrænsefladen.
    public partial class MainWindow
    {
        private async void GemTilSql_Click(
            object sender,
            RoutedEventArgs e)
        {
            List<ArkiveretCsvFil> filer = _kildearkiv.HentFiler();

            if (filer.Count == 0)
            {
                MessageBox.Show(
                    "Importér først en eller flere CSV-filer.",
                    "Ingen filer at gemme",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // Brugeren skal bekræfte arkiveringen.
            MessageBoxResult svar = MessageBox.Show(
                $"Vil du arkivere {filer.Count} CSV-fil(er) og deres " +
                "Success-registreringer i SQL Server?\n\n" +
                "Filer med samme indhold bliver ikke gemt to gange.",
                "Bekræft SQL-arkivering",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (svar != MessageBoxResult.Yes)
            {
                return;
            }

            // Forhindrer gentagne klik under arkiveringen.
            Button? knap = sender as Button;

            if (knap != null)
            {
                knap.IsEnabled = false;
            }

            int behandledeFiler = 0;

            ImportStatus.Text = "Gemmer CSV-arkivet i SQL Server ...";

            try
            {
                // Udfører databasearbejdet i baggrunden.
                await Task.Run(() =>
                {
                    SqlForbindelseService sqlForbindelse = new();

                    CsvSqlArkiveringsService arkivering = new(
                        sqlForbindelse,
                        new CsvSuccessRegistreringRepository());

                    foreach (ArkiveretCsvFil fil in filer)
                    {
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
                // Hver fil gemmes i sin egen transaktion.
                // Tidligere gennemførte filer kan derfor være gemt.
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
                // Genaktiverer knappen, også hvis arkiveringen fejler.
                if (knap != null)
                {
                    knap.IsEnabled = true;
                }
            }
        }
    }
}
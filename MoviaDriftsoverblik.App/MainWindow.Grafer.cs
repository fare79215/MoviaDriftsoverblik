using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App
{
    // Håndterer grafer og økonomioversigten i hovedvinduet.
    public partial class MainWindow
    {
        // Farver til daglige værdier og glidende gennemsnit.
        private static readonly Brush DagligFarve =
            new SolidColorBrush(Color.FromRgb(232, 175, 0));

        private static readonly Brush SnitFarve =
            new SolidColorBrush(Color.FromRgb(30, 133, 75));

        private static readonly Brush SnitMinutFarve =
            new SolidColorBrush(Color.FromRgb(35, 75, 110));

        private static readonly CultureInfo Dansk =
            CultureInfo.GetCultureInfo("da-DK");

        // Opdaterer grafer og økonomi ud fra aktive, unikke busbesøg.
        private void OpdaterGrafer()
        {
            DriftsstatistikOversigt statistik =
                DriftsStatistikService.Beregn(
                    _kildearkiv.HentAktiveUnikkeBusbesoeg());

            // Nulstiller oversigten, hvis der ikke findes aktive busbesøg.
            if (statistik.Dage.Count == 0)
            {
                GrafStatus.Text = "Ingen aktive busbesøg.";
                OekonomiKortOversigt.Text = "Ingen aktive busbesøg.";
                OekonomiStatus.Text = "Ingen registreringer fra 2026.";

                OekonomiTabel.ItemsSource = null;

                BesoegKurve.Children.Clear();
                MinutterKurve.Children.Clear();

                return;
            }

            // Viser periodens samlede driftsstatistik.
            GrafStatus.Text =
                $"{statistik.Dage.Count} driftsdage | " +
                $"{statistik.AntalBusbesoeg.ToString("N0", Dansk)} busbesøg | " +
                $"{statistik.Opholdsminutter.ToString("N0", Dansk)} minutter | " +
                $"{statistik.MinutterPrBus.ToString("N2", Dansk)} min./bus";

            // Viser den beregnede omsætning for 2026.
            string oekonomi =
                $"Busbesøg (2026): {statistik.AntalBusbesoeg2026.ToString("N0", Dansk)}\n" +
                $"Opholdsminutter (2026): {statistik.Opholdsminutter2026.ToString("N0", Dansk)}\n" +
                $"Indkørsel: {statistik.Indkoerselsbetaling2026.ToString("N2", Dansk)} kr.\n" +
                $"Minutbetaling: {statistik.Minutbetaling2026.ToString("N2", Dansk)} kr.\n" +
                $"Beregnet omsætning: {statistik.SamletOmsaetning2026.ToString("N2", Dansk)} kr.";

            OekonomiKortOversigt.Text = oekonomi;

            OekonomiStatus.Text =
                oekonomi +
                $"\nTakst 2026: {DriftsStatistikService.IndkoerselPrBus2026.ToString("N0", Dansk)} kr. pr. bus " +
                $"+ {DriftsStatistikService.PrisPrMinut2026.ToString("N0", Dansk)} kr. pr. minut. " +
                "Beløbene er beregninger før eventuelle korrektioner.";

            // Økonomitabellen viser kun driftsdatoer fra 2026.
            OekonomiTabel.ItemsSource = statistik.Dage
                .Where(d => d.Dato.Year == 2026)
                .ToList();

            // Graf over daglige busbesøg og syvdagesgennemsnit.
            TegnKurve(
                BesoegKurve,
                statistik.Dage,
                d => d.AntalBusbesoeg,
                d => d.Busbesoeg7DagesSnit,
                SnitFarve,
                false);

            // Graf over gennemsnitlige opholdsminutter pr. busbesøg.
            TegnKurve(
                MinutterKurve,
                statistik.Dage,
                d => d.MinutterPrBus,
                d => d.MinutterPrBus7DagesSnit,
                SnitMinutFarve,
                true);
        }

        // Tegner daglige værdier og glidende gennemsnit på et WPF Canvas.
        private static void TegnKurve(
            Canvas canvas,
            IReadOnlyList<DriftsdagStatistik> dage,
            Func<DriftsdagStatistik, double> dagligVaerdi,
            Func<DriftsdagStatistik, double> snitVaerdi,
            Brush snitFarve,
            bool minutterPrBus)
        {
            canvas.Children.Clear();

            // Grafens placering og dimensioner.
            const double venstre = 64;
            const double top = 18;
            const double hoejde = 185;
            const double bund = top + hoejde;

            canvas.Height = 245;
            canvas.Width = Math.Max(900, 110 + (dage.Count - 1) * 32);

            double bredde = canvas.Width - venstre - 28;

            if (dage.Count == 0)
            {
                return;
            }

            double mindste = dage.Min(
                d => Math.Min(dagligVaerdi(d), snitVaerdi(d)));

            double stoerste = dage.Max(
                d => Math.Max(dagligVaerdi(d), snitVaerdi(d)));

            // Antalsgrafen starter ved nul.
            // Minutgrafens skala tilpasses de aktuelle værdier.
            double akseMin = minutterPrBus
                ? Math.Max(0, Math.Floor(mindste - 1.5))
                : 0;

            double akseMaks = minutterPrBus
                ? Math.Ceiling(stoerste + 1.5)
                : Math.Ceiling(stoerste * 1.1 / 10.0) * 10.0;

            if (akseMaks <= akseMin)
            {
                akseMaks = akseMin + 1;
            }

            // Tegner vandrette hjælpelinjer og værdier på Y-aksen.
            for (int i = 0; i <= 4; i++)
            {
                double y = bund - hoejde * i / 4.0;

                double vaerdi =
                    akseMin + (akseMaks - akseMin) * i / 4.0;

                canvas.Children.Add(new Line
                {
                    X1 = venstre,
                    X2 = venstre + bredde,
                    Y1 = y,
                    Y2 = y,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 1
                });

                TextBlock tal = new TextBlock
                {
                    Text = minutterPrBus
                        ? vaerdi.ToString("N1", Dansk)
                        : vaerdi.ToString("N0", Dansk),

                    FontSize = 11,
                    Foreground = Brushes.DimGray,
                    Width = 53,
                    TextAlignment = TextAlignment.Right
                };

                Canvas.SetLeft(tal, 0);
                Canvas.SetTop(tal, y - 9);

                canvas.Children.Add(tal);
            }

            // Opretter punkterne til begge kurver.
            PointCollection dagligePunkter = new();
            PointCollection snitPunkter = new();

            double xAfstand = dage.Count > 1
                ? bredde / (dage.Count - 1)
                : 0;

            int visHver = Math.Max(
                1, (int)Math.Ceiling(dage.Count / 10.0));

            for (int i = 0; i < dage.Count; i++)
            {
                double x = venstre + i * xAfstand;

                double dagligY = bund -
                    (dagligVaerdi(dage[i]) - akseMin) /
                    (akseMaks - akseMin) * hoejde;

                double snitY = bund -
                    (snitVaerdi(dage[i]) - akseMin) /
                    (akseMaks - akseMin) * hoejde;

                dagligePunkter.Add(new Point(x, dagligY));
                snitPunkter.Add(new Point(x, snitY));

                // Begrænser antallet af datoer på X-aksen.
                if (i % visHver == 0 || i == dage.Count - 1)
                {
                    TextBlock dato = new TextBlock
                    {
                        Text = dage[i].Dato.ToString("dd-MM", Dansk),
                        FontSize = 11,
                        Foreground = Brushes.DimGray
                    };

                    Canvas.SetLeft(dato, x - 16);
                    Canvas.SetTop(dato, bund + 9);

                    canvas.Children.Add(dato);
                }
            }

            // Tegner kurven med daglige værdier.
            canvas.Children.Add(new Polyline
            {
                Points = dagligePunkter,
                Stroke = DagligFarve,
                StrokeThickness = 2,
                StrokeLineJoin = PenLineJoin.Round
            });

            // Tegner kurven med det glidende gennemsnit.
            canvas.Children.Add(new Polyline
            {
                Points = snitPunkter,
                Stroke = snitFarve,
                StrokeThickness = 2.8,
                StrokeLineJoin = PenLineJoin.Round
            });
        }
    }
}
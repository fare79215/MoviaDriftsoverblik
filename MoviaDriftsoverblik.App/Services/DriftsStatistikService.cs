using System;
using System.Collections.Generic;
using System.Linq;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Beregner driftsstatistik og vejledende omsætning for 2026.
    public static class DriftsStatistikService
    {
        // Gældende takster for 2026.
        public const decimal IndkoerselPrBus2026 = 80m;
        public const decimal PrisPrMinut2026 = 4m;

        // Beregner statistik på baggrund af aktive, unikke busbesøg.
        public static DriftsstatistikOversigt Beregn(
            IEnumerable<Busbesoeg> aktiveUnikkeBusbesoeg)
        {
            ArgumentNullException.ThrowIfNull(aktiveUnikkeBusbesoeg);

            List<Busbesoeg> besoeg = aktiveUnikkeBusbesoeg.ToList();

            if (besoeg.Any(b => b is null || b.Opholdsminutter < 0))
            {
                throw new ArgumentException(
                    "Busbesøg må ikke være null eller have negative opholdsminutter.",
                    nameof(aktiveUnikkeBusbesoeg));
            }

            // Grupperer busbesøg efter driftsdato.
            List<DriftsdagStatistik> dage = besoeg
                .GroupBy(b => b.Driftsdato.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DriftsdagStatistik
                {
                    Dato = g.Key,
                    AntalBusbesoeg = g.Count(),
                    Opholdsminutter = g.Sum(b => b.Opholdsminutter),
                    MinutterPrBus = g.Average(b => (double)b.Opholdsminutter)
                })
                .ToList();

            foreach (DriftsdagStatistik dag in dage)
            {
                // Medtager den aktuelle dato og de seks foregående dage.
                // Manglende og skjulte datoer indgår ikke i gennemsnittet.
                DateTime fra = dag.Dato.AddDays(-6);

                List<DriftsdagStatistik> vindue = dage
                    .Where(d => d.Dato >= fra && d.Dato <= dag.Dato)
                    .ToList();

                dag.Busbesoeg7DagesSnit =
                    vindue.Average(d => d.AntalBusbesoeg);

                // Beregner det vægtede gennemsnit af minutter pr. busbesøg.
                int syvDagesBusser = vindue.Sum(d => d.AntalBusbesoeg);

                dag.MinutterPrBus7DagesSnit = syvDagesBusser == 0
                    ? 0
                    : (double)vindue.Sum(d => d.Opholdsminutter)
                        / syvDagesBusser;

                // Omsætningen beregnes kun for driftsdatoer i 2026.
                if (dag.Dato.Year == 2026)
                {
                    dag.Indkoerselsbetaling2026 =
                        dag.AntalBusbesoeg * IndkoerselPrBus2026;

                    dag.Minutbetaling2026 =
                        dag.Opholdsminutter * PrisPrMinut2026;

                    dag.Omsaetning2026 =
                        dag.Indkoerselsbetaling2026.Value +
                        dag.Minutbetaling2026.Value;
                }
            }

            // Beregner de samlede nøgletal for perioden.
            int samletAntal = dage.Sum(d => d.AntalBusbesoeg);
            int samledeMinutter = dage.Sum(d => d.Opholdsminutter);

            List<DriftsdagStatistik> dage2026 = dage
                .Where(d => d.Dato.Year == 2026)
                .ToList();

            return new DriftsstatistikOversigt
            {
                Dage = dage,
                AntalBusbesoeg = samletAntal,
                Opholdsminutter = samledeMinutter,

                MinutterPrBus = samletAntal == 0
                    ? 0
                    : (double)samledeMinutter / samletAntal,

                AntalBusbesoeg2026 =
                    dage2026.Sum(d => d.AntalBusbesoeg),

                Opholdsminutter2026 =
                    dage2026.Sum(d => d.Opholdsminutter),

                Indkoerselsbetaling2026 =
                    dage2026.Sum(d => d.Indkoerselsbetaling2026 ?? 0m),

                Minutbetaling2026 =
                    dage2026.Sum(d => d.Minutbetaling2026 ?? 0m),

                SamletOmsaetning2026 =
                    dage2026.Sum(d => d.Omsaetning2026 ?? 0m)
            };
        }
    }
}
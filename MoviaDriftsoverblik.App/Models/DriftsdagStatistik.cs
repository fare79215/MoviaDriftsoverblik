using System;
using System.Collections.Generic;

namespace MoviaDriftsoverblik.App.Models
{
    // Statistik for en enkelt driftsdato baseret på unikke busbesøg.
    public sealed class DriftsdagStatistik
    {
        public DateTime Dato { get; set; }
        public int AntalBusbesoeg { get; set; }
        public int Opholdsminutter { get; set; }
        public double MinutterPrBus { get; set; }

        // Glidende gennemsnit over syv dage.
        public double Busbesoeg7DagesSnit { get; set; }
        public double MinutterPrBus7DagesSnit { get; set; }

        // Betaling og omsætning beregnes kun for 2026.
        public decimal? Indkoerselsbetaling2026 { get; set; }
        public decimal? Minutbetaling2026 { get; set; }
        public decimal? Omsaetning2026 { get; set; }
    }

    // Samlede nøgletal for perioden til oversigten og graferne.
    public sealed class DriftsstatistikOversigt
    {
        public List<DriftsdagStatistik> Dage { get; set; } = new();

        // Samlede driftsdata for perioden.
        public int AntalBusbesoeg { get; set; }
        public int Opholdsminutter { get; set; }
        public double MinutterPrBus { get; set; }

        // Beregningsgrundlag og samlet omsætning for 2026.
        public int AntalBusbesoeg2026 { get; set; }
        public int Opholdsminutter2026 { get; set; }
        public decimal Indkoerselsbetaling2026 { get; set; }
        public decimal Minutbetaling2026 { get; set; }
        public decimal SamletOmsaetning2026 { get; set; }
    }
}
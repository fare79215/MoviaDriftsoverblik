
using System;
using System.Collections.Generic;

namespace MoviaDriftsoverblik.App.Models
{
    // Statistik for én driftsdato. Input er unikke busbesøg.
    public sealed class DriftsdagStatistik
    {
        public DateTime Dato { get; set; }
        public int AntalBusbesoeg { get; set; }
        public int Opholdsminutter { get; set; }
        public double MinutterPrBus { get; set; }
        public double Busbesoeg7DagesSnit { get; set; }
        public double MinutterPrBus7DagesSnit { get; set; }

        // Kun datoer i 2026 har takster i denne version.
        public decimal? Indkoerselsbetaling2026 { get; set; }
        public decimal? Minutbetaling2026 { get; set; }
        public decimal? Omsaetning2026 { get; set; }
    }

    // Samlede nøgletal til økonomioversigten og graferne.
    public sealed class DriftsstatistikOversigt
    {
        public List<DriftsdagStatistik> Dage { get; set; } = new();
        public int AntalBusbesoeg { get; set; }
        public int Opholdsminutter { get; set; }
        public double MinutterPrBus { get; set; }

        public int AntalBusbesoeg2026 { get; set; }
        public int Opholdsminutter2026 { get; set; }
        public decimal Indkoerselsbetaling2026 { get; set; }
        public decimal Minutbetaling2026 { get; set; }
        public decimal SamletOmsaetning2026 { get; set; }
    }
}

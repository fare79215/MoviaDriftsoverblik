using System;
using System.Collections.Generic;
using System.Linq;

namespace MoviaDriftsoverblik.App.Models
{
    // Repræsenterer en importeret driftsdag med tilhørende busbesøg.
    public class ImporteretDriftsdag
    {
        public DateTime Driftsdato { get; }
        public string Filnavn { get; }
        public IReadOnlyList<Busbesoeg> Busbesoeg { get; }

        public ImporteretDriftsdag(
            DateTime driftsdato,
            string filnavn,
            IEnumerable<Busbesoeg> busbesoeg)
        {
            // Kontrollerer at driftsdatoen er angivet.
            if (driftsdato == default)
            {
                throw new ArgumentException(
                    "Driftsdatoen skal være gyldig.",
                    nameof(driftsdato));
            }

            // Filnavnet skal være angivet.
            if (string.IsNullOrWhiteSpace(filnavn))
            {
                throw new ArgumentException(
                    "Filnavnet må ikke være tomt.",
                    nameof(filnavn));
            }

            if (busbesoeg == null)
            {
                throw new ArgumentNullException(nameof(busbesoeg));
            }

            // Gemmer driftsdatoen uden klokkeslæt.
            Driftsdato = driftsdato.Date;
            Filnavn = filnavn;

            // Opretter en skrivebeskyttet kopi af listen.
            Busbesoeg = busbesoeg.ToList().AsReadOnly();
        }
    }
}
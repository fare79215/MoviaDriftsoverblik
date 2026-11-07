
using System;
using System.Collections.Generic;
using System.Linq;

// NAMESPACE:
// Indeholder de modeller, som beskriver
// data i MTC Driftsoverblik.
namespace MoviaDriftsoverblik.App.Models
{
    // KLASSE:
    // Repræsenterer én importeret driftsdag.
    //
    // Hver importeret driftsdag har:
    // 1. En driftsdato.
    // 2. Et CSV-filnavn.
    // 3. En samling af busbesøg.
    public class ImporteretDriftsdag
    {
        // PROPERTY:
        // Angiver hvilken driftsdag CSV-filen
        // tilhører.
        //
        // Driftsdatoen er uafhængig af bussernes
        // faktiske indgangs- og udgangstider.
        public DateTime Driftsdato { get; }

        // PROPERTY:
        // Gemmer navnet på den importerede CSV-fil.
        public string Filnavn { get; }

        // PROPERTY:
        // Indeholder alle busbesøg fra CSV-filen.
        //
        // IReadOnlyList forhindrer anden kode
        // i at ændre selve listen gennem
        // denne egenskab.
        public IReadOnlyList<Busbesoeg> Busbesoeg { get; }

        // CONSTRUCTOR:
        // Opretter en importeret driftsdag.
        //
        // Modtager driftsdato, filnavn og busbesøg.
        public ImporteretDriftsdag(
            DateTime driftsdato,
            string filnavn,
            IEnumerable<Busbesoeg> busbesoeg)
        {
            // VALIDERING:
            // Kontrollerer at driftsdatoen er angivet.
            if (driftsdato == default)
            {
                throw new ArgumentException(
                    "Driftsdatoen skal være gyldig.",
                    nameof(driftsdato));
            }

            // VALIDERING:
            // Kontrollerer at filnavnet ikke er tomt.
            if (string.IsNullOrWhiteSpace(filnavn))
            {
                throw new ArgumentException(
                    "Filnavnet må ikke være tomt.",
                    nameof(filnavn));
            }

            // VALIDERING:
            // Kontrollerer at busbesøgene ikke er null.
            if (busbesoeg == null)
            {
                throw new ArgumentNullException(
                    nameof(busbesoeg));
            }

            // EGENSKAB:
            // Gemmer datoen uden klokkeslæt.
            Driftsdato = driftsdato.Date;

            // EGENSKAB:
            // Gemmer CSV-filens navn.
            Filnavn = filnavn;

            // LINQ:
            // Opretter en separat liste af busbesøg.
            //
            // AsReadOnly gør listen skrivebeskyttet,
            // så samlingen ikke kan ændres direkte.
            Busbesoeg = busbesoeg.ToList().AsReadOnly();
        }
    }
}

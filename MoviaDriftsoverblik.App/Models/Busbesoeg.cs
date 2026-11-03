
using System;

namespace MoviaDriftsoverblik.App.Models
{
    // KLASSE:
    // Repræsenterer ét busbesøg på busterminalen.
    // Skoleversionen indeholder ingen nummerplader
    // eller rigtige operatørnavne.
    public class Busbesoeg
    {
        // EGENSKAB (STRING):
        // Indeholder en anonym operatørkode.
        // Eksempel: Operatør 01.
        public string OperatoerKode { get; set; } = string.Empty;

        // EGENSKAB (DATETIME):
        // Dato og klokkeslæt for bussens indkørsel.
        public DateTime Indgangstid { get; set; }

        // EGENSKAB (DATETIME):
        // Dato og klokkeslæt for bussens udkørsel.
        public DateTime Udgangstid { get; set; }

        // EGENSKAB (INT):
        // Antal opholdsminutter fra CSV-feltet quantity.
        public int Opholdsminutter { get; set; }

        // EGENSKAB (BOOL):
        // Viser om programmet selv har beregnet udgangstiden.
        public bool ErUdgangstidBeregnet { get; set; }

        // BEREGNET EGENSKAB:
        // Henter datoen fra indgangstidspunktet.
        // Bruges til at gruppere busbesøg efter driftsdag.
        public DateTime Driftsdato
        {
            get { return Indgangstid.Date; }
        }
    }
}

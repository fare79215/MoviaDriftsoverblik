using System;

namespace MoviaDriftsoverblik.App.Models
{
    // Repræsenterer et busbesøg på Københavns Busterminal.
    public class Busbesoeg
    {
        // Anonymiseret operatørkode.
        public string OperatoerKode { get; set; } = string.Empty;

        // Transaktions-ID bruges til at kontrollere for dubletter.
        public string TransaktionsId { get; set; } = string.Empty;

        // Tidspunkt for bussens ankomst.
        public DateTime Indgangstid { get; set; }

        // Registreret eller beregnet udgangstid.
        public DateTime Udgangstid { get; set; }

        // Samlet opholdstid på terminalen i minutter.
        public int Opholdsminutter { get; set; }

        // Angiver om udgangstiden er beregnet af systemet.
        public bool ErUdgangstidBeregnet { get; set; }

        // Driftsdatoen følger indgangstidspunktet,
        // også hvis bussen forlader terminalen efter midnat.
        public DateTime Driftsdato => Indgangstid.Date;
    }
}
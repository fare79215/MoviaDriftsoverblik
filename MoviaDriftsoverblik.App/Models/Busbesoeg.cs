
using System;

// NAMESPACE:
// Samler programmets datamodeller.
// Models indeholder klasser, der beskriver
// de data, vi arbejder med i MTC Driftsoverblik.
namespace MoviaDriftsoverblik.App.Models
{
    // KLASSE:
    // Busbesoeg repræsenterer ét busbesøg
    // på Københavns Busterminal.
    //
    // Hvert objekt indeholder oplysninger om:
    // 1. Hvilken operatør der har kørt bussen.
    // 2. Hvornår bussen ankom.
    // 3. Hvornår bussen forlod terminalen.
    // 4. Hvor mange minutter bussen opholdt sig.
    // 5. Om udgangstiden er beregnet automatisk.
    // 6. Hvilken driftsdato busbesøget tilhører.
    public class Busbesoeg
    {
        // PROPERTY (STRING):
        // Angiver koden på den operatør,
        // som er ansvarlig for busbesøget.
        //
        // Eksempel:
        // Operatoer01 eller Operatoer02.
        //
        // Vi bruger anonymiserede operatørkoder
        // i vores eksamensprojekt.
        public string OperatoerKode { get; set; }
            = string.Empty;

        // PROPERTY (STRING):
        // Gemmer det unikke transaktions-ID fra CSV-kolonnen
        // orderTransID. Vi bruger det KUN til dubletkontrol.
        //
        // To busbesøg på samme dato er ikke nødvendigvis dubletter.
        // To registreringer med samme orderTransID er derimod
        // den samme transaktion og må ikke tælles dobbelt.
        //
        // Tom tekst understøtter vores ældre MSTest-filer,
        // som ikke indeholder kolonnen orderTransID.
        public string TransaktionsId { get; set; } = string.Empty;

        // PROPERTY (DATETIME):
        // Angiver det faktiske tidspunkt,
        // hvor bussen ankom til busterminalen.
        //
        // Indeholder både dato og klokkeslæt.
        //
        // Eksempel:
        // 02-10-2026 kl. 23:55.
        public DateTime Indgangstid { get; set; }

        // PROPERTY (DATETIME):
        // Angiver det faktiske eller beregnede tidspunkt,
        // hvor bussen forlod busterminalen.
        //
        // Udgangstiden kan være på en anden dato
        // end indgangstiden, hvis bussen bliver
        // på terminalen over midnat.
        //
        // Eksempel:
        // 03-10-2026 kl. 00:10.
        public DateTime Udgangstid { get; set; }

        // PROPERTY (INT):
        // Angiver bussens samlede opholdstid
        // på terminalen målt i hele minutter.
        //
        // Eksempel:
        // Indgang kl. 23:55 og udgang kl. 00:10
        // giver 15 opholdsminutter.
        //
        // Værdien beregnes og kontrolleres
        // af vores eksisterende CSV-importservice.
        public int Opholdsminutter { get; set; }

        // PROPERTY (BOOL):
        // Angiver om bussens udgangstid er
        // beregnet automatisk af programmet.
        //
        // true betyder, at tidspunktet er beregnet.
        // false betyder, at det ikke er beregnet.
        //
        // Bruges blandt andet i vores detaljerede
        // busoversigt og til optælling.
        public bool ErUdgangstidBeregnet { get; set; }

        // PROPERTY (DATETIME):
        // Angiver hvilken driftsdato
        // det enkelte busbesøg tilhører.
        //
        // FORRETNINGSREGEL:
        // Driftsdatoen bestemmes ALTID
        // af bussens indgangstid.
        //
        // EKSEMPEL 1:
        // Indgang: 02-10-2026 kl. 23:55.
        // Udgang: 03-10-2026 kl. 00:10.
        // Driftsdato: 02-10-2026.
        //
        // EKSEMPEL 2:
        // Indgang: 02-10-2026 kl. 00:10.
        // Udgang: 02-10-2026 kl. 00:15.
        // Driftsdato: 02-10-2026.
        //
        // Date fjerner klokkeslættet
        // og returnerer kun datoen.
        //
        // => betyder, at egenskabens værdi
        // beregnes automatisk, når den læses.
        //
        // Vi bruger ikke set, da driftsdatoen
        // ikke skal kunne ændres uafhængigt
        // af bussens indgangstid.
        public DateTime Driftsdato => Indgangstid.Date;
    }
}


using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.VisualBasic.FileIO;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Fortæller, at klassen tilhører Services
// i vores Movia Driftsoverblik-projekt.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // CsvImportService har ansvaret for at læse
    // CSV-filer og omdanne dem til Busbesoeg-objekter.
    public class CsvImportService
    {
        // METODE:
        // Modtager filens placering som en string.
        // Returnerer en liste med alle Success-busbesøg.
        public List<Busbesoeg> LaesCsv(string filsti)
        {
            // LISTE:
            // Her samler vi de behandlede busbesøg.
            List<Busbesoeg> busbesoeg = new();

            // DICTIONARY:
            // Giver operatører anonyme koder.
            // De oprindelige navne gemmes ikke
            // i vores Busbesoeg-objekter.
            Dictionary<string, string> operatoerKoder = new();

            // OBJEKT:
            // Åbner CSV-filen.
            // using lukker filen automatisk bagefter.
            using TextFieldParser parser =
                new TextFieldParser(filsti);

            // EGENSKAB:
            // CSV-filen er opdelt med skilletegn.
            parser.TextFieldType = FieldType.Delimited;

            // METODE:
            // Komma bruges som skilletegn.
            parser.SetDelimiters(",");

            // EGENSKAB:
            // Tillader felter omsluttet af citationstegn.
            parser.HasFieldsEnclosedInQuotes = true;

            // ARRAY:
            // Læser første række med kolonnenavnene.
            string[]? kolonner = parser.ReadFields();

            // BETINGELSE:
            // Afviser en tom CSV-fil.
            if (kolonner == null || kolonner.Length == 0)
            {
                throw new FormatException(
                    "CSV-filen er tom.");
            }

            // METODEKALD:
            // Finder kolonnerne, vi skal bruge.
            int statusIndex =
                FindKolonne(kolonner, "sendstatus");

            int operatoerIndex =
                FindKolonne(kolonner, "operatorId");

            int indgangIndex =
                FindKolonne(kolonner, "entranceDateTime");

            int udgangIndex =
                FindKolonne(kolonner, "exitDateTime");

            int minutterIndex =
                FindKolonne(kolonner, "quantity");

            // VALGFRI KOLONNE:
            // De rigtige Visit Records har et unikt orderTransID.
            // Nogle af vores ældre MSTest-CSV'er har kun fem kolonner.
            // Derfor søger vi efter ID-kolonnen uden at kræve den.
            // -1 betyder, at kolonnen ikke findes i testfilen.
            int transaktionsIdIndex = Array.FindIndex(
                kolonner,
                navn => string.Equals(
                    navn.Trim().TrimStart('\uFEFF'),
                    "orderTransID",
                    StringComparison.OrdinalIgnoreCase));

            // VARIABEL (INT):
            // Holder styr på rækkenummeret.
            int raekkeNummer = 1;

            // LØKKE (WHILE):
            // Gennemgår alle registreringer i CSV-filen.
            while (!parser.EndOfData)
            {
                // TÆLLER:
                // Går videre til næste rækkenummer.
                raekkeNummer++;

                // ARRAY:
                // Læser én registrering fra CSV-filen.
                string[]? felter = parser.ReadFields();

                // BETINGELSE:
                // Stopper, hvis rækken ikke kan læses.
                if (felter == null)
                {
                    throw new FormatException(
                        $"Kan ikke læse række {raekkeNummer}.");
                }

                // BETINGELSE:
                // Nogle registreringer i Visit Records
                // er omsluttet af citationstegn.
                // De kan derfor blive læst som ét felt.
                if (felter.Length == 1)
                {
                    // METODE:
                    // Opdeler rækken ved komma.
                    // Vi begrænser antallet af dele,
                    // fordi det sidste CSV-felt kan
                    // indeholde JSON med kommaer.
                    felter = felter[0].Split(
                        new[] { ',' },
                        kolonner.Length,
                        StringSplitOptions.None);
                }

                // VALIDERING:
                // Rækken skal have det forventede
                // antal kolonner.
                if (felter.Length != kolonner.Length)
                {
                    throw new FormatException(
                        $"Forkert CSV-format i række {raekkeNummer}.");
                }

                // BETINGELSE (IF):
                // Kun registreringer med status Success
                // skal behandles som busbesøg.
                if (!string.Equals(
                    felter[statusIndex].Trim(),
                    "Success",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // STRING:
                // Henter orderTransID, hvis CSV-filen har kolonnen.
                // I gamle MSTest-filer uden ID bruges tom tekst.
                string transaktionsId = transaktionsIdIndex >= 0
                    ? felter[transaktionsIdIndex].Trim()
                    : string.Empty;

                // VALIDERING:
                // Når CSV-filen har en ID-kolonne, skal hver
                // Success-registrering også have et ID.
                if (transaktionsIdIndex >= 0 &&
                    string.IsNullOrWhiteSpace(transaktionsId))
                {
                    throw new FormatException(
                        $"Transaktions-ID mangler i række {raekkeNummer}.");
                }

                // VARIABEL (STRING):
                // Henter bussens indgangstid som tekst.
                string indgangTekst =
                    felter[indgangIndex].Trim();

                // METODEKALD:
                // Omdanner teksten til DateTime.
                DateTime indgang =
                    LaesDato(indgangTekst, raekkeNummer);

                // BETINGELSE:
                // Forsøger at omdanne quantity
                // til et helt tal.
                bool gyldigeMinutter = int.TryParse(
                    felter[minutterIndex].Trim(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int minutter);

                // VALIDERING:
                // Hvis quantity er ugyldig, afvises
                // hele importen frem for at udelade
                // en Success-registrering.
                if (!gyldigeMinutter || minutter < 0)
                {
                    throw new FormatException(
                        $"Ugyldige minutter i række {raekkeNummer}.");
                }

                // VARIABEL (STRING):
                // Henter udgangstiden som tekst.
                string udgangTekst =
                    felter[udgangIndex].Trim();

                // VARIABEL (DATETIME):
                // Skal indeholde bussens udgangstid.
                DateTime udgang;

                // VARIABEL (BOOL):
                // Angiver om udgangstiden er beregnet.
                bool erBeregnet = false;

                // BETINGELSE:
                // Hvis udgangstidspunktet mangler,
                // skal programmet selv beregne det.
                if (string.IsNullOrWhiteSpace(udgangTekst))
                {
                    // BEREGNING:
                    // Udgang = indgang + quantity minutter.
                    udgang = indgang.AddMinutes(minutter);

                    // BOOL:
                    // Markerer udgangstiden som beregnet.
                    erBeregnet = true;
                }
                else
                {
                    // METODEKALD:
                    // Omdanner den registrerede
                    // udgangstid til DateTime.
                    udgang =
                        LaesDato(udgangTekst, raekkeNummer);
                }

                // VALIDERING:
                // En bus må ikke have en udgangstid,
                // som ligger før indgangstiden.
                if (udgang < indgang)
                {
                    throw new FormatException(
                        $"Udgang før indgang i række {raekkeNummer}.");
                }

                // VARIABEL (STRING):
                // Læser operatøren midlertidigt.
                string oprindeligOperatoer =
                    felter[operatoerIndex].Trim();

                // VALIDERING:
                // En Success skal kunne knyttes
                // til en operatør.
                if (string.IsNullOrWhiteSpace(
                    oprindeligOperatoer))
                {
                    throw new FormatException(
                        $"Operatør mangler i række {raekkeNummer}.");
                }

                // BETINGELSE:
                // Undersøger om operatøren allerede
                // har fået en anonym kode.
                if (!operatoerKoder.TryGetValue(
                    oprindeligOperatoer,
                    out string? operatoerKode))
                {
                    // STRING:
                    // Opretter en anonym operatørkode.
                    operatoerKode =
                        $"Operatør {operatoerKoder.Count + 1:00}";

                    // DICTIONARY:
                    // Samme operatør får samme kode
                    // inden for denne CSV-import.
                    operatoerKoder.Add(
                        oprindeligOperatoer,
                        operatoerKode);
                }

                // OBJEKT:
                // Opretter et busbesøg ud fra
                // de behandlede CSV-oplysninger.
                Busbesoeg besoeg = new Busbesoeg
                {
                    // EGENSKAB:
                    // Gemmer kun den anonyme kode.
                    OperatoerKode = operatoerKode,

                    // EGENSKAB:
                    // ID'et bruges til at undgå dobbeltregistrering,
                    // når en CSV-række findes i flere filer.
                    TransaktionsId = transaktionsId,

                    // EGENSKAB:
                    // Gemmer bussens indgangstid.
                    Indgangstid = indgang,

                    // EGENSKAB:
                    // Gemmer bussens udgangstid.
                    Udgangstid = udgang,

                    // EGENSKAB:
                    // Gemmer opholdsminutter fra quantity.
                    Opholdsminutter = minutter,

                    // EGENSKAB:
                    // Angiver om udgangstiden blev beregnet.
                    ErUdgangstidBeregnet = erBeregnet
                };

                // LISTE:
                // Tilføjer busbesøget til listen.
                busbesoeg.Add(besoeg);
            }

            // RETURN:
            // Returnerer listen, når alle rækker
            // er behandlet uden fejl.
            return busbesoeg;
        }

        // HJÆLPEMETODE:
        // Finder en kolonne ud fra kolonnens navn.
        private int FindKolonne(
            string[] kolonner,
            string navn)
        {
            // LØKKE (FOR):
            // Gennemgår kolonnerne én efter én.
            for (int i = 0; i < kolonner.Length; i++)
            {
                // VARIABEL:
                // Fjerner mellemrum og eventuel
                // BOM-markering fra kolonnenavnet.
                string kolonneNavn = kolonner[i]
                    .Trim()
                    .TrimStart('\uFEFF');

                // BETINGELSE:
                // Sammenligner kolonnenavnene.
                if (string.Equals(
                    kolonneNavn,
                    navn,
                    StringComparison.OrdinalIgnoreCase))
                {
                    // RETURN:
                    // Returnerer kolonnens placering.
                    return i;
                }
            }

            // EXCEPTION:
            // Stopper importen, hvis kolonnen mangler.
            throw new FormatException(
                $"CSV-filen mangler kolonnen {navn}.");
        }

        // HJÆLPEMETODE:
        // Omdanner tekst til en dato med klokkeslæt.
        private DateTime LaesDato(
            string tekst,
            int raekkeNummer)
        {
            // ARRAY:
            // De datoformater CSV-importen accepterer.
            string[] formater =
            {
                "yyyy-MM-dd HH:mm",
                "yyyy-MM-dd HH:mm:ss"
            };

            // BETINGELSE:
            // Forsøger at konvertere teksten til DateTime.
            if (DateTime.TryParseExact(
                tekst,
                formater,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime dato))
            {
                // RETURN:
                // Returnerer den gyldige dato.
                return dato;
            }

            // EXCEPTION:
            // Stopper importen, hvis datoen er ugyldig.
            throw new FormatException(
                $"Ugyldig dato eller tid i række {raekkeNummer}.");
        }
    }
}

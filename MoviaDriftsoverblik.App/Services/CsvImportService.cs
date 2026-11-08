
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Indeholder serviceklasserne i MTC Driftsoverblik.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Læser CSV-filer fra Visit Records
    // og omdanner gyldige registreringer
    // til Busbesoeg-objekter.
    public class CsvImportService
    {
        // METODE:
        // Modtager filstien til en CSV-fil.
        //
        // Returnerer alle Success-registreringer
        // som en liste af Busbesoeg-objekter.
        public List<Busbesoeg> LaesCsv(string filsti)
        {
            // VALIDERING:
            // Kontrollerer at filstien er angivet.
            if (string.IsNullOrWhiteSpace(filsti))
            {
                throw new ArgumentException(
                    "Filstien må ikke være tom.",
                    nameof(filsti));
            }

            // LISTE:
            // Indeholder alle godkendte busbesøg.
            List<Busbesoeg> busbesoeg = new();

            // DICTIONARY:
            // Giver de oprindelige operatører
            // anonyme koder inden for den enkelte fil.
            Dictionary<string, string> operatoerKoder = new();

            // STREAMREADER:
            // Åbner CSV-filen og læser den som tekst.
            //
            // using sørger for, at filen lukkes,
            // når vi er færdige med at læse den.
            using StreamReader laeser = new StreamReader(filsti);

            // STRING:
            // Læser CSV-filens første linje,
            // som indeholder kolonnenavnene.
            string? overskrift = laeser.ReadLine();

            // VALIDERING:
            // En tom CSV-fil må ikke importeres.
            if (string.IsNullOrWhiteSpace(overskrift))
            {
                throw new FormatException(
                    "CSV-filen er tom.");
            }

            // ARRAY:
            // Opdeler overskriften ved komma.
            //
            // TrimStart fjerner en eventuel
            // BOM-markering fra filens begyndelse.
            string[] kolonner = overskrift
                .TrimStart('\uFEFF')
                .Split(',');

            // METODEKALD:
            // Finder placeringen af de kolonner,
            // vi skal bruge i CSV-filen.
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
            // Finder orderTransID, hvis den findes.
            //
            // De oprindelige Visit Records har et ID.
            // Nogle af vores ældre MSTest-filer
            // indeholder ikke denne kolonne.
            //
            // Derfor tillader vi også -1,
            // som betyder at kolonnen ikke findes.
            int transaktionsIdIndex = Array.FindIndex(
                kolonner,
                navn => string.Equals(
                    navn.Trim().TrimStart('\uFEFF'),
                    "orderTransID",
                    StringComparison.OrdinalIgnoreCase));

            // VARIABEL:
            // Holder styr på det fysiske linjenummer
            // i den originale CSV-fil.
            int linjeNummer = 1;

            // LØKKE:
            // Fortsætter indtil hele filen er læst.
            while (true)
            {
                // STRING:
                // Læser næste linje i CSV-filen.
                string? raekkeTekst = laeser.ReadLine();

                // BETINGELSE:
                // Stopper, når der ikke er flere linjer.
                if (raekkeTekst == null)
                {
                    break;
                }

                // TÆLLER:
                // Opdaterer linjenummeret.
                linjeNummer++;

                // BETINGELSE:
                // Springer helt tomme linjer over.
                if (string.IsNullOrWhiteSpace(raekkeTekst))
                {
                    continue;
                }

                // VARIABEL:
                // Gemmer hvor registreringen starter.
                int startLinje = linjeNummer;

                // SÆRLIG HÅNDTERING:
                // Originale Visit Records kan indeholde
                // linjeskift i et tekstfelt.
                //
                // Hvis der endnu ikke er nok kommaer
                // til alle kolonnerne, fortsætter vi
                // med at læse næste linje.
                while (TaelKommaer(raekkeTekst) <
                       kolonner.Length - 1)
                {
                    // METODE:
                    // Læser den næste fysiske linje.
                    string? naesteLinje = laeser.ReadLine();

                    // VALIDERING:
                    // Hvis filen slutter midt i en række,
                    // stopper vi importen med en fejl.
                    if (naesteLinje == null)
                    {
                        throw new FormatException(
                            $"CSV-rækken fra linje " +
                            $"{startLinje} er ufuldstændig.");
                    }

                    // TÆLLER:
                    // Registrerer at vi har læst
                    // endnu en fysisk linje.
                    linjeNummer++;

                    // STRING:
                    // Samler tekstlinjerne til én
                    // CSV-registrering.
                    raekkeTekst +=
                        Environment.NewLine + naesteLinje;
                }

                // ARRAY:
                // Opdeler CSV-rækken ved komma.
                //
                // VIGTIGT:
                // Vi begrænser opdelingen til
                // det antal kolonner, der står
                // i CSV-filens overskrift.
                //
                // Det sidste felt BCOPResponse
                // indeholder JSON med kommaer.
                //
                // Ved at begrænse opdelingen
                // bevarer vi hele JSON-teksten
                // i det sidste felt.
                string[] felter = raekkeTekst.Split(
                    new[] { ',' },
                    kolonner.Length,
                    StringSplitOptions.None);

                // VALIDERING:
                // Rækken skal have det forventede
                // antal felter.
                if (felter.Length != kolonner.Length)
                {
                    throw new FormatException(
                        $"Forkert CSV-format i række " +
                        $"fra linje {startLinje}.");
                }

                // BETINGELSE:
                // Kun registreringer med status Success
                // skal behandles som busbesøg.
                //
                // Andre statusværdier springes over.
                if (!string.Equals(
                    felter[statusIndex].Trim(),
                    "Success",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // STRING:
                // Henter det unikke transaktions-ID,
                // hvis CSV-filen har denne kolonne.
                string transaktionsId =
                    transaktionsIdIndex >= 0
                        ? felter[transaktionsIdIndex].Trim()
                        : string.Empty;

                // VALIDERING:
                // Originale filer med orderTransID
                // skal have et ID på hver Success-række.
                if (transaktionsIdIndex >= 0 &&
                    string.IsNullOrWhiteSpace(transaktionsId))
                {
                    throw new FormatException(
                        $"Transaktions-ID mangler " +
                        $"i række {startLinje}.");
                }

                // DATETIME:
                // Henter bussens indgangstid.
                DateTime indgang = LaesDato(
                    felter[indgangIndex].Trim(),
                    startLinje);

                // INT:
                // Forsøger at læse opholdsminutter
                // fra kolonnen quantity.
                bool gyldigeMinutter = int.TryParse(
                    felter[minutterIndex].Trim(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int minutter);

                // VALIDERING:
                // Opholdsminutter skal være et
                // gyldigt, ikke-negativt helt tal.
                if (!gyldigeMinutter || minutter < 0)
                {
                    throw new FormatException(
                        $"Ugyldige minutter " +
                        $"i række {startLinje}.");
                }

                // STRING:
                // Henter den registrerede udgangstid.
                string udgangTekst =
                    felter[udgangIndex].Trim();

                // DATETIME:
                // Skal indeholde bussens udgangstid.
                DateTime udgang;

                // BOOL:
                // Fortæller om vi selv har beregnet
                // den manglende udgangstid.
                bool erBeregnet = false;

                // BETINGELSE:
                // Hvis udgangstiden mangler,
                // beregner vi den ud fra opholdstiden.
                if (string.IsNullOrWhiteSpace(udgangTekst))
                {
                    // BEREGNING:
                    // Udgang = Indgang + Opholdsminutter.
                    udgang = indgang.AddMinutes(minutter);

                    // BOOL:
                    // Markerer den beregnede udgangstid.
                    erBeregnet = true;
                }
                else
                {
                    // METODEKALD:
                    // Læser den faktiske udgangstid.
                    udgang = LaesDato(
                        udgangTekst,
                        startLinje);
                }

                // VALIDERING:
                // Udgangstid må ikke ligge
                // før indgangstid.
                if (udgang < indgang)
                {
                    throw new FormatException(
                        $"Udgang før indgang " +
                        $"i række {startLinje}.");
                }

                // STRING:
                // Henter den oprindelige operatør.
                string oprindeligOperatoer =
                    felter[operatoerIndex].Trim();

                // VALIDERING:
                // En Success-registrering
                // skal have en operatør.
                if (string.IsNullOrWhiteSpace(
                    oprindeligOperatoer))
                {
                    throw new FormatException(
                        $"Operatør mangler " +
                        $"i række {startLinje}.");
                }

                // DICTIONARY:
                // Kontrollerer om operatøren
                // allerede har fået en anonym kode.
                if (!operatoerKoder.TryGetValue(
                    oprindeligOperatoer,
                    out string? operatoerKode))
                {
                    // STRING:
                    // Opretter næste anonyme kode.
                    operatoerKode =
                        $"Operatør {operatoerKoder.Count + 1:00}";

                    // DICTIONARY:
                    // Gemmer sammenhængen,
                    // så samme operatør får samme kode
                    // inden for denne fil.
                    operatoerKoder.Add(
                        oprindeligOperatoer,
                        operatoerKode);
                }

                // OBJEKT:
                // Opretter et busbesøg med de
                // oplysninger vi har indlæst.
                Busbesoeg besoeg = new Busbesoeg
                {
                    // PROPERTY:
                    // Gemmer transaktions-ID'et.
                    TransaktionsId = transaktionsId,

                    // PROPERTY:
                    // Gemmer anonymiseret operatørkode.
                    OperatoerKode = operatoerKode,

                    // PROPERTY:
                    // Gemmer faktiske indgangstid.
                    Indgangstid = indgang,

                    // PROPERTY:
                    // Gemmer faktisk eller beregnet udgang.
                    Udgangstid = udgang,

                    // PROPERTY:
                    // Gemmer opholdsminutter.
                    Opholdsminutter = minutter,

                    // PROPERTY:
                    // Viser om udgangen er beregnet.
                    ErUdgangstidBeregnet = erBeregnet
                };

                // LISTE:
                // Tilføjer busbesøget til resultatet.
                busbesoeg.Add(besoeg);
            }

            // RETURN:
            // Returnerer alle godkendte busbesøg.
            return busbesoeg;
        }

        // PRIVAT HJÆLPEMETODE:
        // Tæller antal kommaer i en tekst.
        //
        // Bruges til at finde ud af,
        // om en CSV-registrering fortsætter
        // på næste fysiske linje.
        private static int TaelKommaer(string tekst)
        {
            // TÆLLER:
            // Starter på 0 kommaer.
            int antal = 0;

            // FOREACH:
            // Gennemgår alle tegn i teksten.
            foreach (char tegn in tekst)
            {
                // BETINGELSE:
                // Hvis tegnet er et komma,
                // tæller vi én op.
                if (tegn == ',')
                {
                    antal++;
                }
            }

            // RETURN:
            // Returnerer det samlede antal kommaer.
            return antal;
        }

        // PRIVAT HJÆLPEMETODE:
        // Finder en kolonne ud fra dens navn.
        private static int FindKolonne(
            string[] kolonner,
            string navn)
        {
            // FOR-LØKKE:
            // Gennemgår alle kolonner.
            for (int i = 0; i < kolonner.Length; i++)
            {
                // STRING:
                // Fjerner mellemrum og BOM.
                string kolonneNavn = kolonner[i]
                    .Trim()
                    .TrimStart('\uFEFF');

                // BETINGELSE:
                // Sammenligner kolonnenavnet
                // uden forskel på store/små bogstaver.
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
            // Stopper importen ved manglende kolonne.
            throw new FormatException(
                $"CSV-filen mangler kolonnen {navn}.");
        }

        // PRIVAT HJÆLPEMETODE:
        // Omdanner dato og klokkeslæt fra tekst.
        private static DateTime LaesDato(
            string tekst,
            int raekkeNummer)
        {
            // ARRAY:
            // Indeholder de datoformater,
            // vores Visit Records accepterer.
            string[] formater =
            {
                "yyyy-MM-dd HH:mm",
                "yyyy-MM-dd HH:mm:ss"
            };

            // BETINGELSE:
            // Forsøger at konvertere teksten
            // til et DateTime-objekt.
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
            // Stopper importen ved ugyldig dato.
            throw new FormatException(
                $"Ugyldig dato eller tid " +
                $"i række {raekkeNummer}.");
        }
    }
}

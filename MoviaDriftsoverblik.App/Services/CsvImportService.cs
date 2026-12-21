using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Læser Visit Records og opretter busbesøg for registreringer med status Success.
    public class CsvImportService
    {
        public List<Busbesoeg> LaesCsv(string filsti)
        {
            if (string.IsNullOrWhiteSpace(filsti))
            {
                throw new ArgumentException("Filstien må ikke være tom.", nameof(filsti));
            }

            List<Busbesoeg> busbesoeg = new();
            Dictionary<string, string> operatoerKoder = new();

            using StreamReader laeser = new StreamReader(filsti);
            string? overskrift = laeser.ReadLine();

            if (string.IsNullOrWhiteSpace(overskrift))
            {
                throw new FormatException("CSV-filen er tom.");
            }

            string[] kolonner = overskrift.TrimStart('\uFEFF').Split(',');
            int statusIndex = FindKolonne(kolonner, "sendstatus");
            int operatoerIndex = FindKolonne(kolonner, "operatorId");
            int indgangIndex = FindKolonne(kolonner, "entranceDateTime");
            int udgangIndex = FindKolonne(kolonner, "exitDateTime");
            int minutterIndex = FindKolonne(kolonner, "quantity");

            // Ældre filer kan mangle kolonnen orderTransID.
            int transaktionsIdIndex = Array.FindIndex(
                kolonner,
                navn => string.Equals(
                    navn.Trim().TrimStart('\uFEFF'),
                    "orderTransID",
                    StringComparison.OrdinalIgnoreCase));

            int linjeNummer = 1;

            while (true)
            {
                string? raekkeTekst = laeser.ReadLine();

                if (raekkeTekst == null)
                {
                    break;
                }

                linjeNummer++;

                if (string.IsNullOrWhiteSpace(raekkeTekst))
                {
                    continue;
                }

                int startLinje = linjeNummer;

                // Fortsæt på næste linje, hvis rækken har for få kommaer.
                while (TaelKommaer(raekkeTekst) < kolonner.Length - 1)
                {
                    string? naesteLinje = laeser.ReadLine();

                    if (naesteLinje == null)
                    {
                        throw new FormatException(
                            $"CSV-rækken fra linje " +
                            $"{startLinje} er ufuldstændig.");
                    }

                    linjeNummer++;
                    raekkeTekst += Environment.NewLine + naesteLinje;
                }

                // Sidste felt kan indeholde kommaer, som skal bevares.
                string[] felter = raekkeTekst.Split(
                    new[] { ',' },
                    kolonner.Length,
                    StringSplitOptions.None);

                if (felter.Length != kolonner.Length)
                {
                    throw new FormatException(
                        $"Forkert CSV-format i række " +
                        $"fra linje {startLinje}.");
                }

                if (!string.Equals(
                    felter[statusIndex].Trim(),
                    "Success",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string transaktionsId = transaktionsIdIndex >= 0
                        ? felter[transaktionsIdIndex].Trim()
                        : string.Empty;

                // Hvis kolonnen findes, skal hver Success-række have et transaktions-ID.
                if (transaktionsIdIndex >= 0 &&
                    string.IsNullOrWhiteSpace(transaktionsId))
                {
                    throw new FormatException(
                        $"Transaktions-ID mangler " +
                        $"i række {startLinje}.");
                }

                DateTime indgang = LaesDato(felter[indgangIndex].Trim(), startLinje);

                bool gyldigeMinutter = int.TryParse(
                    felter[minutterIndex].Trim(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int minutter);

                if (!gyldigeMinutter || minutter < 0)
                {
                    throw new FormatException(
                        $"Ugyldige minutter " +
                        $"i række {startLinje}.");
                }

                string udgangTekst = felter[udgangIndex].Trim();
                DateTime udgang;
                bool erBeregnet = false;

                // Beregn kun udgangstiden, når den mangler i filen.
                if (string.IsNullOrWhiteSpace(udgangTekst))
                {
                    udgang = indgang.AddMinutes(minutter);
                    erBeregnet = true;
                }
                else
                {
                    udgang = LaesDato(udgangTekst, startLinje);
                }

                if (udgang < indgang)
                {
                    throw new FormatException(
                        $"Udgang før indgang " +
                        $"i række {startLinje}.");
                }

                string oprindeligOperatoer = felter[operatoerIndex].Trim();

                if (string.IsNullOrWhiteSpace(oprindeligOperatoer))
                {
                    throw new FormatException(
                        $"Operatør mangler " +
                        $"i række {startLinje}.");
                }

                // Samme operatør får samme kode inden for denne fil.
                if (!operatoerKoder.TryGetValue(
                    oprindeligOperatoer,
                    out string? operatoerKode))
                {
                    operatoerKode = $"Operatør {operatoerKoder.Count + 1:00}";
                    operatoerKoder.Add(oprindeligOperatoer, operatoerKode);
                }

                Busbesoeg besoeg = new Busbesoeg
                {
                    TransaktionsId = transaktionsId,
                    OperatoerKode = operatoerKode,
                    Indgangstid = indgang,
                    Udgangstid = udgang,
                    Opholdsminutter = minutter,
                    ErUdgangstidBeregnet = erBeregnet
                };

                busbesoeg.Add(besoeg);
            }

            return busbesoeg;
        }

        private static int TaelKommaer(string tekst)
        {
            int antal = 0;

            foreach (char tegn in tekst)
            {
                if (tegn == ',')
                {
                    antal++;
                }
            }

            return antal;
        }

        private static int FindKolonne(string[] kolonner, string navn)
        {
            for (int i = 0; i < kolonner.Length; i++)
            {
                string kolonneNavn = kolonner[i].Trim().TrimStart('\uFEFF');

                if (string.Equals(
                    kolonneNavn,
                    navn,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            throw new FormatException(
                $"CSV-filen mangler kolonnen {navn}.");
        }

        private static DateTime LaesDato(string tekst, int raekkeNummer)
        {
            string[] formater =
            {
                "yyyy-MM-dd HH:mm",
                "yyyy-MM-dd HH:mm:ss"
            };

            if (DateTime.TryParseExact(
                tekst,
                formater,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime dato))
            {
                return dato;
            }

            throw new FormatException(
                $"Ugyldig dato eller tid " +
                $"i række {raekkeNummer}.");
        }
    }
}
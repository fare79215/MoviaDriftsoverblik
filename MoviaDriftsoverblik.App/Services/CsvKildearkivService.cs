
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Arkiverer de originale CSV-filer og bevarer
    // alle deres gyldige Success-registreringer.
    //
    // Vi skelner mellem:
    // 1. Originale registreringer fra CSV-filerne.
    // 2. Unikke busbesøg baseret på TransaktionsId.
    public class CsvKildearkivService
    {
        // DICTIONARY:
        // Gemmer hver original CSV-fil én gang.
        //
        // Nøglen er filens SHA256-fingeraftryk.
        // To filer med præcis samme indhold
        // får det samme fingeraftryk.
        private readonly Dictionary<string, ArkiveretCsvFil>
            _filer = new(StringComparer.Ordinal);

        // METODE:
        // Importerer flere CSV-filer til vores kildearkiv.
        //
        // Returnerer antallet af nye originale
        // Success-registreringer.
        public int ImporterFiler(IEnumerable<string> filstier)
        {
            // VALIDERING:
            // Kontrollerer at der er en samling af filer.
            if (filstier == null)
            {
                throw new ArgumentNullException(
                    nameof(filstier));
            }

            // DICTIONARY:
            // Opbevarer filerne midlertidigt.
            //
            // Arkivet ændres først, når alle nye
            // filer er læst uden fejl.
            Dictionary<string, ArkiveretCsvFil> nyeFiler =
                new(StringComparer.Ordinal);

            // OBJEKT:
            // Genbruger vores eksisterende CSV-parser.
            CsvImportService importService = new();

            // FOREACH:
            // Gennemgår alle valgte CSV-filer.
            foreach (string filsti in filstier)
            {
                // VALIDERING:
                // Filstien må ikke være tom.
                if (string.IsNullOrWhiteSpace(filsti))
                {
                    throw new ArgumentException(
                        "En filsti mangler.",
                        nameof(filstier));
                }

                // FILHÅNDTERING:
                // Indlæser alle originale bytes.
                //
                // Dermed bevarer vi også kolonner,
                // JSON-data og øvrige oplysninger,
                // som Busbesoeg-modellen ikke indeholder.
                byte[] originaltIndhold =
                    File.ReadAllBytes(filsti);

                // SHA256:
                // Beregner et fingeraftryk af filen.
                string fingeraftryk = Convert.ToHexString(
                    SHA256.HashData(originaltIndhold));

                // BETINGELSE:
                // Hvis en identisk fil allerede findes
                // i arkivet eller i denne import,
                // skal den ikke arkiveres igen.
                if (_filer.ContainsKey(fingeraftryk) ||
                    nyeFiler.ContainsKey(fingeraftryk))
                {
                    continue;
                }

                // METODEKALD:
                // Indlæser alle Success-registreringer.
                //
                // Vi frasorterer IKKE gentagne
                // transaktions-ID'er på dette trin.
                List<Busbesoeg> registreringer =
                    importService.LaesCsv(filsti);

                // OBJEKT:
                // Opretter én arkiveret CSV-fil.
                ArkiveretCsvFil fil = new(
                    Path.GetFileName(filsti),
                    fingeraftryk,
                    originaltIndhold,
                    registreringer);

                // DICTIONARY:
                // Gemmer filen midlertidigt.
                nyeFiler.Add(fingeraftryk, fil);
            }

            // FOREACH:
            // Først nu gemmes de nye filer i arkivet.
            foreach (ArkiveretCsvFil fil in nyeFiler.Values)
            {
                _filer.Add(fil.Fingeraftryk, fil);
            }

            // LINQ:
            // Tæller alle nye originale Success-rækker.
            return nyeFiler.Values.Sum(
                f => f.SuccessRegistreringer.Count);
        }

        // METODE:
        // Returnerer alle originale Success-rækker
        // fra alle arkiverede CSV-filer.
        //
        // Hvis samme transaktion optræder i to
        // forskellige filer, bevares begge forekomster.
        public List<Busbesoeg> HentOriginaleSuccess()
        {
            return _filer.Values
                .SelectMany(f => f.SuccessRegistreringer)
                .ToList();
        }

        // METODE:
        // Returnerer unikke busbesøg til statistik.
        //
        // Her bruger vi TransaktionsId til
        // at undgå dobbeltoptælling.
        //
        // Ingen originale kilderegistreringer slettes.
        public List<Busbesoeg> HentUnikkeBusbesoeg()
        {
            // HASHSET:
            // Holder styr på de ID'er, vi har mødt.
            HashSet<string> kendteId =
                new(StringComparer.Ordinal);

            // LISTE:
            // Indeholder resultatet uden gentagne ID'er.
            List<Busbesoeg> unikkeBusbesoeg = new();

            // FOREACH:
            // Gennemgår samtlige originale rækker.
            foreach (Busbesoeg besoeg in
                     HentOriginaleSuccess())
            {
                // BETINGELSE:
                // Ældre testregistreringer uden ID
                // bevares som selvstændige registreringer.
                if (string.IsNullOrWhiteSpace(
                    besoeg.TransaktionsId))
                {
                    unikkeBusbesoeg.Add(besoeg);
                    continue;
                }

                // HASHSET:
                // Add returnerer true første gang
                // et transaktions-ID forekommer.
                if (kendteId.Add(besoeg.TransaktionsId))
                {
                    unikkeBusbesoeg.Add(besoeg);
                }
            }

            // RETURN:
            // Returnerer de unikke busbesøg.
            return unikkeBusbesoeg;
        }

        // METODE:
        // Tæller gentagne transaktioner.
        //
        // Disse er stadig bevaret i kildearkivet.
        public int HentAntalGentagelser()
        {
            return HentOriginaleSuccess().Count
                 - HentUnikkeBusbesoeg().Count;
        }

        // METODE:
        // Returnerer oplysninger om de arkiverede filer.
        public List<ArkiveretCsvFil> HentFiler()
        {
            return _filer.Values.ToList();
        }
    }

    // KLASSE:
    // Repræsenterer én original arkiveret CSV-fil.
    //
    // Gemmer både filens komplette indhold
    // og dens indlæste Success-registreringer.
    public class ArkiveretCsvFil
    {
        // PROPERTY:
        // Navnet på den oprindelige CSV-fil.
        public string Filnavn { get; }

        // PROPERTY:
        // SHA256-fingeraftryk af filens indhold.
        public string Fingeraftryk { get; }

        // PRIVAT FELT:
        // Bevarer en kopi af CSV-filens originale bytes.
        private readonly byte[] _originaltIndhold;

        // PROPERTY:
        // Indeholder alle Success-registreringer
        // fra denne konkrete CSV-fil.
        public IReadOnlyList<Busbesoeg> SuccessRegistreringer
        {
            get;
        }

        // CONSTRUCTOR:
        // Opretter en arkiveret CSV-fil.
        public ArkiveretCsvFil(
            string filnavn,
            string fingeraftryk,
            byte[] originaltIndhold,
            IEnumerable<Busbesoeg> registreringer)
        {
            // VALIDERING:
            // Ingen af samlingerne må være null.
            ArgumentNullException.ThrowIfNull(
                originaltIndhold);

            ArgumentNullException.ThrowIfNull(
                registreringer);

            // EGENSKABER:
            // Gemmer filnavn og fingeraftryk.
            Filnavn = filnavn;
            Fingeraftryk = fingeraftryk;

            // KOPI:
            // Beskytter originalindholdet mod ændringer
            // fra andre dele af programmet.
            _originaltIndhold =
                (byte[])originaltIndhold.Clone();

            // LISTE:
            // Gemmer alle Success-registreringer.
            SuccessRegistreringer = registreringer
                .ToList()
                .AsReadOnly();
        }

        // METODE:
        // Returnerer en kopi af det originale CSV-indhold.
        //
        // Dermed kan vi senere gemme filindholdet i SQL.
        public byte[] HentOriginaltIndhold()
        {
            return (byte[])_originaltIndhold.Clone();
        }
    }
}

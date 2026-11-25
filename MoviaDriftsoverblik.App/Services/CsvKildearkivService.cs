
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // SERVICE:
    // Arkiverer originale CSV-filer og adskiller
    // originale Success-rækker fra unikke busbesøg.
    //
    // KILDEARKIV:
    // Alle Success-rækker og originale filbytes bevares.
    //
    // AKTIV OVERSIGT:
    // Kun driftsdatoer, der ikke er skjult.
    //
    // STATISTIK:
    // Hvert orderTransID tælles kun én gang.
    //
    // Alt ligger foreløbig i hukommelsen.
    // Permanent lagring kommer senere med SQL.

    public partial class CsvKildearkivService
    {
        // DICTIONARY:
        // Gemmer hver CSV-fil én gang.
        //
        // Nøglen er et SHA256-fingeraftryk
        // beregnet ud fra filens originale indhold.
        private readonly Dictionary<string, ArkiveretCsvFil>
            _filer = new(StringComparer.Ordinal);

        // HASHSET:
        // Indeholder driftsdatoer, som medarbejderen
        // har fjernet fra den aktive oversigt.
        //
        // De originale CSV-filer slettes ikke.
        private readonly HashSet<DateTime>
            _udeladteDriftsdatoer = new();

        // METODE:
        // Importerer én eller flere originale CSV-filer.
        //
        // 1. Læser og kontrollerer filerne.
        // 2. Kontrollerer transaktions-ID'er.
        // 3. Bevarer alle originale Success-rækker.
        // 4. Arkiverer nye filer.
        // 5. Genaktiverer tidligere skjulte datoer.
        //
        // RETURN:
        // Antallet af nye arkiverede Success-rækker.
        public int ImporterFiler(
            IEnumerable<string> filstier)
        {
            // VALIDERING:
            // Der skal være en samling af filstier.
            if (filstier == null)
            {
                throw new ArgumentNullException(
                    nameof(filstier));
            }

            // OBJEKT:
            // Genbruger vores eksisterende CSV-parser.
            CsvImportService importService = new();

            // DICTIONARY:
            // Nye filer gemmes midlertidigt,
            // indtil alle filer er kontrolleret.
            Dictionary<string, ArkiveretCsvFil>
                nyeFiler = new(StringComparer.Ordinal);

            // LISTE:
            // Indeholder alle valgte CSV-filer,
            // også dem der allerede er arkiveret.
            //
            // Bruges til at genaktivere driftsdatoer.
            List<ArkiveretCsvFil> valgteFiler = new();

            // DICTIONARY:
            // Indeholder kendte transaktions-ID'er.
            Dictionary<string, Busbesoeg>
                kendteTransaktioner =
                    new(StringComparer.Ordinal);

            // FOREACH:
            // Gennemgår alle eksisterende
            // Success-registreringer.
            foreach (Busbesoeg besoeg
                     in HentOriginaleSuccess())
            {
                // STRING:
                // Henter transaktions-ID'et.
                string? id = besoeg.TransaktionsId;

                // BETINGELSE:
                // Kun transaktioner med ID gemmes
                // i vores opslag.
                if (!string.IsNullOrWhiteSpace(id) &&
                    !kendteTransaktioner.ContainsKey(id))
                {
                    kendteTransaktioner.Add(
                        id,
                        besoeg);
                }
            }

            // FOREACH:
            // Gennemgår de valgte CSV-filer.
            foreach (string filsti in filstier)
            {
                // VALIDERING:
                // Filstien må ikke være tom.
                if (string.IsNullOrWhiteSpace(filsti))
                {
                    throw new ArgumentException(
                        "En af filstierne er tom.",
                        nameof(filstier));
                }

                // FILHÅNDTERING:
                // Læser hele den originale CSV-fil
                // som bytes.
                //
                // Dermed bevarer vi også kolonner,
                // JSON-indhold og anden information,
                // der ikke findes i Busbesoeg-modellen.
                byte[] indhold =
                    File.ReadAllBytes(filsti);

                // SHA256:
                // Beregner filens fingeraftryk.
                string fingeraftryk =
                    Convert.ToHexString(
                        SHA256.HashData(indhold));

                // BETINGELSE:
                // Hvis filen allerede er arkiveret,
                // skal den ikke gemmes igen.
                //
                // Den tilføjes dog til valgteFiler,
                // så skjulte datoer kan genaktiveres.
                if (_filer.TryGetValue(
                    fingeraftryk,
                    out ArkiveretCsvFil? alleredeArkiveret))
                {
                    valgteFiler.Add(
                        alleredeArkiveret);

                    continue;
                }

                // BETINGELSE:
                // Hvis samme fil er valgt flere gange
                // i denne import, gemmes den kun én gang.
                if (nyeFiler.TryGetValue(
                    fingeraftryk,
                    out ArkiveretCsvFil? alleredeValgt))
                {
                    valgteFiler.Add(
                        alleredeValgt);

                    continue;
                }

                // METODEKALD:
                // Læser alle Success-registreringer.
                //
                // Her frasorterer vi IKKE
                // gentagne transaktions-ID'er.
                List<Busbesoeg> registreringer =
                    importService.LaesCsv(filsti);

                // FOREACH:
                // Kontrollerer de indlæste transaktioner.
                foreach (Busbesoeg besoeg in registreringer)
                {
                    // STRING:
                    // Henter transaktions-ID'et.
                    string? id = besoeg.TransaktionsId;

                    // BETINGELSE:
                    // Ældre testfiler kan mangle ID.
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    // BETINGELSE:
                    // Undersøger om samme ID
                    // allerede er kendt.
                    if (kendteTransaktioner.TryGetValue(
                        id,
                        out Busbesoeg? eksisterende))
                    {
                        // VALIDERING:
                        // Samme ID må godt forekomme
                        // i flere forskellige CSV-filer.
                        //
                        // Men tidspunkt og opholdsminutter
                        // skal være ens.
                        if (!ErSammeTransaktion(
                            eksisterende,
                            besoeg))
                        {
                            throw new InvalidOperationException(
                                $"Transaktions-ID {id} har " +
                                "modstridende indgangstid, " +
                                "udgangstid eller opholdsminutter. " +
                                "Ingen filer fra denne import " +
                                "blev gemt.");
                        }
                    }
                    else
                    {
                        // DICTIONARY:
                        // Gemmer transaktionen,
                        // så den kan sammenlignes
                        // med efterfølgende registreringer.
                        kendteTransaktioner.Add(
                            id,
                            besoeg);
                    }
                }

                // OBJEKT:
                // Opretter en arkiveret CSV-fil.
                ArkiveretCsvFil nyFil = new(
                    Path.GetFileName(filsti),
                    fingeraftryk,
                    indhold,
                    registreringer);

                // DICTIONARY:
                // Gemmer filen midlertidigt.
                nyeFiler.Add(
                    fingeraftryk,
                    nyFil);

                // LISTE:
                // Gemmer den som en valgt fil.
                valgteFiler.Add(nyFil);
            }

            // FOREACH:
            // Alle filer er kontrolleret.
            //
            // Nu kan de nye filer tilføjes
            // til det permanente kildearkiv
            // i programmets hukommelse.
            foreach (ArkiveretCsvFil fil in nyeFiler.Values)
            {
                _filer.Add(
                    fil.Fingeraftryk,
                    fil);
            }

            // FOREACH:
            // Gennemgår alle valgte filer.
            foreach (ArkiveretCsvFil fil in valgteFiler)
            {
                // FOREACH:
                // Gennemgår filens Success-registreringer.
                foreach (Busbesoeg besoeg
                         in fil.SuccessRegistreringer)
                {
                    // HASHSET:
                    // Fjerner datoen fra listen
                    // over skjulte driftsdatoer.
                    //
                    // Dermed kan samme CSV-fil
                    // bruges til at genaktivere dagen.
                    _udeladteDriftsdatoer.Remove(
                        besoeg.Driftsdato.Date);
                }
            }

            // RETURN:
            // Tæller kun de NYE kilderegistreringer,
            // der blev arkiveret i denne import.
            return nyeFiler.Values.Sum(
                fil => fil.SuccessRegistreringer.Count);
        }

        // METODE:
        // Returnerer alle originale Success-rækker
        // fra samtlige arkiverede CSV-filer.
        //
        // Hvis samme orderTransID findes i to filer,
        // bevares begge originale registreringer.
        public List<Busbesoeg> HentOriginaleSuccess()
        {
            return _filer.Values
                .SelectMany(
                    fil => fil.SuccessRegistreringer)
                .ToList();
        }

        // METODE:
        // Returnerer originale Success-rækker
        // fra de AKTIVE driftsdatoer.
        //
        // Skjulte datoer medtages ikke.
        public List<Busbesoeg> HentAktiveOriginaleSuccess()
        {
            return HentOriginaleSuccess()
                .Where(b =>
                    !_udeladteDriftsdatoer.Contains(
                        b.Driftsdato.Date))
                .ToList();
        }

        // METODE:
        // Returnerer unikke busbesøg fra
        // HELE kildearkivet.
        //
        // Samme transaktions-ID tælles én gang.
        //
        // Registreringer uden ID bevares
        // som selvstændige busbesøg.
        public List<Busbesoeg> HentUnikkeBusbesoeg()
        {
            // HASHSET:
            // Holder styr på kendte transaktions-ID'er.
            HashSet<string> setAfId =
                new(StringComparer.Ordinal);

            // LISTE:
            // Resultatet med unikke busbesøg.
            List<Busbesoeg> unikke = new();

            // FOREACH:
            // Gennemgår alle originale Success-rækker.
            foreach (Busbesoeg besoeg
                     in HentOriginaleSuccess())
            {
                // STRING:
                // Henter transaktions-ID.
                string? id = besoeg.TransaktionsId;

                // BETINGELSE:
                // Hvis ID mangler, bevares registreringen.
                //
                // Hvis ID findes, tilføjes registreringen
                // kun første gang ID'et forekommer.
                if (string.IsNullOrWhiteSpace(id) ||
                    setAfId.Add(id))
                {
                    unikke.Add(besoeg);
                }
            }

            // RETURN:
            // Returnerer listen over unikke busbesøg.
            return unikke;
        }

        // METODE:
        // Returnerer unikke busbesøg fra
        // de AKTIVE driftsdatoer.
        //
        // Denne liste bruges til:
        // - DataGrid
        // - Daglige opholdsminutter
        // - Aktiv driftsoversigt
        // - Senere statistikmodul
        public List<Busbesoeg> HentAktiveUnikkeBusbesoeg()
        {
            return HentUnikkeBusbesoeg()
                .Where(b =>
                    !_udeladteDriftsdatoer.Contains(
                        b.Driftsdato.Date))
                .ToList();
        }

        // METODE:
        // Skjuler én driftsdato fra den aktive oversigt.
        //
        // Originale CSV-filer og Success-rækker
        // forbliver i kildearkivet.
        //
        // RETURN:
        // Antallet af unikke busbesøg,
        // som blev fjernet fra den aktive oversigt.
        public int SletDriftsdato(DateTime dato)
        {
            // DATETIME:
            // Vi arbejder kun med kalenderdatoen.
            DateTime driftsdato = dato.Date;

            // LINQ:
            // Tæller aktive busbesøg for datoen.
            int antal = HentAktiveUnikkeBusbesoeg()
                .Count(b =>
                    b.Driftsdato.Date == driftsdato);

            // BETINGELSE:
            // Kun datoer med aktive busbesøg skjules.
            if (antal > 0)
            {
                _udeladteDriftsdatoer.Add(driftsdato);
            }

            // RETURN:
            // Returnerer antal fjernede busbesøg.
            return antal;
        }

        // METODE:
        // Beregner hvor mange Success-rækker
        // der gentager et transaktions-ID.
        //
        // Disse rækker er stadig bevaret
        // i kildearkivet.
        public int HentAntalGentagelser()
        {
            return HentOriginaleSuccess().Count
                 - HentUnikkeBusbesoeg().Count;
        }

        // METODE:
        // Returnerer alle arkiverede CSV-filer.
        public List<ArkiveretCsvFil> HentFiler()
        {
            return _filer.Values.ToList();
        }

        // PRIVAT HJÆLPEMETODE:
        // Sammenligner to registreringer
        // med samme transaktions-ID.
        //
        // Operatørkode sammenlignes ikke,
        // da den anonymiseres separat pr. CSV-fil.
        private static bool ErSammeTransaktion(
            Busbesoeg a,
            Busbesoeg b)
        {
            return a.Indgangstid == b.Indgangstid &&
                   a.Udgangstid == b.Udgangstid &&
                   a.Opholdsminutter == b.Opholdsminutter;
        }
    }

    // MODEL:
    // Repræsenterer én original CSV-fil,
    // der er gemt i vores kildearkiv.
    public class ArkiveretCsvFil
    {
        // PROPERTY:
        // Oprindeligt filnavn.
        public string Filnavn { get; }

        // PROPERTY:
        // SHA256-fingeraftryk.
        public string Fingeraftryk { get; }

        // PRIVAT FELT:
        // Gemmer de originale CSV-bytes.
        private readonly byte[] _originaltIndhold;

        // PROPERTY:
        // Alle Success-registreringer fra filen.
        public IReadOnlyList<Busbesoeg>
            SuccessRegistreringer
        { get; }

        // CONSTRUCTOR:
        // Opretter den arkiverede fil.
        public ArkiveretCsvFil(
            string filnavn,
            string fingeraftryk,
            byte[] originaltIndhold,
            IEnumerable<Busbesoeg> registreringer)
        {
            // VALIDERING:
            // Samlingerne må ikke være null.
            ArgumentNullException.ThrowIfNull(
                originaltIndhold);

            ArgumentNullException.ThrowIfNull(
                registreringer);

            // PROPERTY:
            // Gemmer filnavn.
            Filnavn = filnavn;

            // PROPERTY:
            // Gemmer fingeraftryk.
            Fingeraftryk = fingeraftryk;

            // KOPI:
            // Bevarer originale bytes.
            _originaltIndhold =
                (byte[])originaltIndhold.Clone();

            // LISTE:
            // Gemmer alle Success-rækker.
            SuccessRegistreringer = registreringer
                .ToList()
                .AsReadOnly();
        }

        // METODE:
        // Returnerer en kopi af originalindholdet.
        //
        // Vi skal senere kunne gemme
        // dette indhold i SQL-databasen.
        public byte[] HentOriginaltIndhold()
        {
            return (byte[])_originaltIndhold.Clone();
        }
    }
}

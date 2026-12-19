using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Håndterer kildefiler og aktive driftsdatoer i hukommelsen.
    public partial class CsvKildearkivService
    {
        // Filens SHA256-fingeraftryk bruges til dubletkontrol.
        private readonly Dictionary<string, ArkiveretCsvFil>
            _filer = new(StringComparer.Ordinal);

        // Indeholder driftsdatoer, der er skjult fra oversigten.
        private readonly HashSet<DateTime> _udeladteDriftsdatoer = new();

        // Importerer CSV-filer og returnerer antallet af nye Success-rækker.
        public int ImporterFiler(IEnumerable<string> filstier)
        {
            if (filstier == null)
            {
                throw new ArgumentNullException(nameof(filstier));
            }

            CsvImportService importService = new();

            Dictionary<string, ArkiveretCsvFil>
                nyeFiler = new(StringComparer.Ordinal);

            List<ArkiveretCsvFil> valgteFiler = new();

            Dictionary<string, Busbesoeg> kendteTransaktioner =
                new(StringComparer.Ordinal);

            // Henter kendte transaktioner fra tidligere importer.
            foreach (Busbesoeg besoeg in HentOriginaleSuccess())
            {
                string? id = besoeg.TransaktionsId;

                if (!string.IsNullOrWhiteSpace(id) &&
                    !kendteTransaktioner.ContainsKey(id))
                {
                    kendteTransaktioner.Add(id, besoeg);
                }
            }

            // Gennemgår de valgte CSV-filer.
            foreach (string filsti in filstier)
            {
                if (string.IsNullOrWhiteSpace(filsti))
                {
                    throw new ArgumentException(
                        "En af filstierne er tom.",
                        nameof(filstier));
                }

                // Bevarer hele den originale fil og beregner dens fingeraftryk.
                byte[] indhold = File.ReadAllBytes(filsti);

                string fingeraftryk =
                    Convert.ToHexString(SHA256.HashData(indhold));

                // Tidligere arkiverede filer kan genaktivere skjulte datoer.
                if (_filer.TryGetValue(
                    fingeraftryk,
                    out ArkiveretCsvFil? alleredeArkiveret))
                {
                    valgteFiler.Add(alleredeArkiveret);
                    continue;
                }

                // Samme fil skal kun arkiveres én gang.
                if (nyeFiler.TryGetValue(
                    fingeraftryk,
                    out ArkiveretCsvFil? alleredeValgt))
                {
                    valgteFiler.Add(alleredeValgt);
                    continue;
                }

                // Indlæser filens Success-registreringer.
                List<Busbesoeg> registreringer =
                    importService.LaesCsv(filsti);

                foreach (Busbesoeg besoeg in registreringer)
                {
                    string? id = besoeg.TransaktionsId;

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    // Kontrollerer at gentagne transaktions-ID'er
                    // har samme tidspunkter og opholdsminutter.
                    if (kendteTransaktioner.TryGetValue(
                        id, out Busbesoeg? eksisterende))
                    {
                        if (!ErSammeTransaktion(eksisterende, besoeg))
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
                        kendteTransaktioner.Add(id, besoeg);
                    }
                }

                // Opretter den arkiverede CSV-fil.
                ArkiveretCsvFil nyFil = new(
                    Path.GetFileName(filsti),
                    fingeraftryk,
                    indhold,
                    registreringer);

                nyeFiler.Add(fingeraftryk, nyFil);
                valgteFiler.Add(nyFil);
            }

            // Tilføjer først filerne, når hele importen er kontrolleret.
            foreach (ArkiveretCsvFil fil in nyeFiler.Values)
            {
                _filer.Add(fil.Fingeraftryk, fil);
            }

            // Genaktiverer tidligere skjulte driftsdatoer.
            foreach (ArkiveretCsvFil fil in valgteFiler)
            {
                foreach (Busbesoeg besoeg in fil.SuccessRegistreringer)
                {
                    _udeladteDriftsdatoer.Remove(besoeg.Driftsdato.Date);
                }
            }

            return nyeFiler.Values.Sum(
                fil => fil.SuccessRegistreringer.Count);
        }

        // Henter alle originale Success-registreringer.
        public List<Busbesoeg> HentOriginaleSuccess()
        {
            return _filer.Values
                .SelectMany(fil => fil.SuccessRegistreringer)
                .ToList();
        }

        // Henter originale registreringer fra aktive driftsdatoer.
        public List<Busbesoeg> HentAktiveOriginaleSuccess()
        {
            return HentOriginaleSuccess()
                .Where(b => !_udeladteDriftsdatoer.Contains(
                    b.Driftsdato.Date))
                .ToList();
        }

        // Henter unikke busbesøg fra hele kildearkivet.
        public List<Busbesoeg> HentUnikkeBusbesoeg()
        {
            HashSet<string> setAfId = new(StringComparer.Ordinal);

            List<Busbesoeg> unikke = new();

            foreach (Busbesoeg besoeg in HentOriginaleSuccess())
            {
                string? id = besoeg.TransaktionsId;

                // Registreringer uden ID bevares.
                // Samme transaktions-ID tælles kun én gang.
                if (string.IsNullOrWhiteSpace(id) || setAfId.Add(id))
                {
                    unikke.Add(besoeg);
                }
            }

            return unikke;
        }

        // Henter unikke busbesøg fra aktive driftsdatoer.
        public List<Busbesoeg> HentAktiveUnikkeBusbesoeg()
        {
            return HentUnikkeBusbesoeg()
                .Where(b => !_udeladteDriftsdatoer.Contains(
                    b.Driftsdato.Date))
                .ToList();
        }

        // Skjuler en driftsdato uden at slette de originale registreringer.
        public int SletDriftsdato(DateTime dato)
        {
            DateTime driftsdato = dato.Date;

            int antal = HentAktiveUnikkeBusbesoeg()
                .Count(b => b.Driftsdato.Date == driftsdato);

            if (antal > 0)
            {
                _udeladteDriftsdatoer.Add(driftsdato);
            }

            return antal;
        }

        // Beregner antallet af gentagne registreringer.
        public int HentAntalGentagelser()
        {
            return HentOriginaleSuccess().Count
                 - HentUnikkeBusbesoeg().Count;
        }

        // Henter alle arkiverede CSV-filer.
        public List<ArkiveretCsvFil> HentFiler()
        {
            return _filer.Values.ToList();
        }

        // Sammenligner registreringer med samme transaktions-ID.
        // Operatørkoden kan variere mellem forskellige CSV-filer.
        private static bool ErSammeTransaktion(
            Busbesoeg a,
            Busbesoeg b)
        {
            return a.Indgangstid == b.Indgangstid &&
                   a.Udgangstid == b.Udgangstid &&
                   a.Opholdsminutter == b.Opholdsminutter;
        }
    }

    // Repræsenterer en original CSV-fil med tilhørende Success-registreringer.
    public class ArkiveretCsvFil
    {
        public string Filnavn { get; }
        public string Fingeraftryk { get; }

        private readonly byte[] _originaltIndhold;

        public IReadOnlyList<Busbesoeg> SuccessRegistreringer { get; }

        public ArkiveretCsvFil(
            string filnavn,
            string fingeraftryk,
            byte[] originaltIndhold,
            IEnumerable<Busbesoeg> registreringer)
        {
            ArgumentNullException.ThrowIfNull(originaltIndhold);
            ArgumentNullException.ThrowIfNull(registreringer);

            Filnavn = filnavn;
            Fingeraftryk = fingeraftryk;

            // Gemmer en kopi af det originale filindhold.
            _originaltIndhold = (byte[])originaltIndhold.Clone();

            SuccessRegistreringer = registreringer
                .ToList()
                .AsReadOnly();
        }

        // Returnerer en kopi, så originalindholdet beskyttes mod ændringer.
        public byte[] HentOriginaltIndhold()
        {
            return (byte[])_originaltIndhold.Clone();
        }
    }
}
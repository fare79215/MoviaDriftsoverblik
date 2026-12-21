using System;
using System.Collections.Generic;
using System.Linq;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Håndterer importerede busbesøg og driftsdatoer i hukommelsen.
    public class DriftsdagRegisterService
    {
        private readonly List<Busbesoeg> _busbesoeg = new();

        // Importerer busbesøg og returnerer antallet af nye registreringer.
        public int ImporterBusbesoeg(IEnumerable<Busbesoeg> nyeBusbesoeg)
        {
            if (nyeBusbesoeg == null)
            {
                throw new ArgumentNullException(nameof(nyeBusbesoeg));
            }

            List<Busbesoeg> nyeListe = nyeBusbesoeg.ToList();

            // Henter eksisterende transaktions-ID'er til dubletkontrol.
            Dictionary<string, Busbesoeg> kendteId = _busbesoeg
                .Where(b => !string.IsNullOrWhiteSpace(b.TransaktionsId))
                .ToDictionary(b => b.TransaktionsId, StringComparer.Ordinal);

            // Nye busbesøg gemmes midlertidigt, indtil importen er godkendt.
            List<Busbesoeg> tilfoejelser = new();

            foreach (Busbesoeg besoeg in nyeListe)
            {
                if (besoeg == null)
                {
                    throw new ArgumentException(
                        "Importen indeholder et tomt busbesøg.",
                        nameof(nyeBusbesoeg));
                }

                // Registreringer uden transaktions-ID bevares.
                if (string.IsNullOrWhiteSpace(besoeg.TransaktionsId))
                {
                    tilfoejelser.Add(besoeg);
                    continue;
                }

                // Kontrollerer for gentagne transaktions-ID'er.
                if (kendteId.TryGetValue(
                    besoeg.TransaktionsId,
                    out Busbesoeg? eksisterende))
                {
                    if (!ErSammeTransaktion(eksisterende, besoeg))
                    {
                        throw new InvalidOperationException(
                            "Samme transaktions-ID findes med " +
                            "forskellige tidspunkter eller minutter. " +
                            "Importen er afvist.");
                    }

                    continue;
                }

                kendteId.Add(besoeg.TransaktionsId, besoeg);
                tilfoejelser.Add(besoeg);
            }

            // Tilføjer først registreringerne, når hele importen er kontrolleret.
            _busbesoeg.AddRange(tilfoejelser);

            return tilfoejelser.Count;
        }

        // Sammenligner registreringer med samme transaktions-ID.
        // Operatørkoden kan variere mellem CSV-filer.
        private static bool ErSammeTransaktion(
            Busbesoeg a,
            Busbesoeg b)
        {
            return a.Indgangstid == b.Indgangstid &&
                   a.Udgangstid == b.Udgangstid &&
                   a.Opholdsminutter == b.Opholdsminutter;
        }

        // Returnerer en kopi af listen over busbesøg.
        public List<Busbesoeg> HentAlle()
        {
            return _busbesoeg.ToList();
        }

        // Kontrollerer om driftsdatoen allerede er registreret.
        public bool ErDriftsdatoImporteret(DateTime dato)
        {
            return _busbesoeg.Any(
                b => b.Driftsdato == dato.Date);
        }

        // Fjerner busbesøg for den valgte driftsdato fra registret.
        public int SletDriftsdato(DateTime dato)
        {
            return _busbesoeg.RemoveAll(
                b => b.Driftsdato == dato.Date);
        }
    }
}
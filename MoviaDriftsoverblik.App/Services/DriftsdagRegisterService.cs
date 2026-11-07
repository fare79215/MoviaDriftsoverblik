using System;
using System.Collections.Generic;
using System.Linq;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Samler programmets serviceklasser og forretningslogik.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Holder styr på de busbesøg, som er importeret i programmet.
    //
    // VIGTIGE REGLER:
    // 1. Flere forskellige busbesøg må godt have samme driftsdato.
    // 2. Samme transaktion (orderTransID) må kun tælles én gang.
    // 3. Driftsdatoen er datoen i bussens Indgangstid.
    // 4. En hel driftsdato kan slettes og efterfølgende genimporteres.
    public class DriftsdagRegisterService
    {
        // PRIVAT FELT:
        // Indeholder alle godkendte busbesøg i hukommelsen.
        private readonly List<Busbesoeg> _busbesoeg = new();

        // METODE:
        // Modtager busbesøg fra én eller flere CSV-filer.
        //
        // Returnerer antallet af NYE registreringer, der blev tilføjet.
        // Gentagne transaktions-ID'er bliver kun registreret én gang.
        //
        // Hvis samme ID findes med modstridende tider/minutter,
        // afvises hele den nye import uden delvise ændringer.
        public int ImporterBusbesoeg(IEnumerable<Busbesoeg> nyeBusbesoeg)
        {
            // VALIDERING:
            // Der skal være en samling at importere fra.
            if (nyeBusbesoeg == null)
            {
                throw new ArgumentNullException(nameof(nyeBusbesoeg));
            }

            // LISTE:
            // Læser input én gang og opbevarer resultatet i en liste.
            List<Busbesoeg> nyeListe = nyeBusbesoeg.ToList();

            // DICTIONARY:
            // Slår allerede kendte transaktions-ID'er op hurtigt.
            // Vi springer tomme ID'er over, fordi ældre MSTest-filer
            // ikke indeholder kolonnen orderTransID.
            Dictionary<string, Busbesoeg> kendteId = _busbesoeg
                .Where(b => !string.IsNullOrWhiteSpace(b.TransaktionsId))
                .ToDictionary(b => b.TransaktionsId, StringComparer.Ordinal);

            // LISTE:
            // Her samler vi de nye busbesøg, før nogen ændring gemmes.
            // Dermed kan hele importen afvises, hvis en fejl opdages.
            List<Busbesoeg> tilfoejelser = new();

            // LØKKE:
            // Kontrollerer alle indlæste busbesøg ét ad gangen.
            foreach (Busbesoeg besoeg in nyeListe)
            {
                // VALIDERING:
                // Et null-objekt må ikke importeres.
                if (besoeg == null)
                {
                    throw new ArgumentException(
                        "Importen indeholder et tomt busbesøg.",
                        nameof(nyeBusbesoeg));
                }

                // BETINGELSE:
                // De gamle test-CSV'er har ingen orderTransID-kolonne.
                // Disse registreringer tillades fortsat, men har ikke
                // sikker ID-baseret dubletbeskyttelse.
                if (string.IsNullOrWhiteSpace(besoeg.TransaktionsId))
                {
                    tilfoejelser.Add(besoeg);
                    continue;
                }

                // BETINGELSE:
                // TryGetValue undersøger, om transaktionen allerede er
                // fundet tidligere eller i denne samme masseimport.
                if (kendteId.TryGetValue(
                    besoeg.TransaktionsId,
                    out Busbesoeg? eksisterende))
                {
                    // VALIDERING:
                    // Det samme ID må ikke have forskellige vigtige data.
                    // Operatørkode sammenlignes ikke, fordi CSV-importen
                    // anonymiserer operatører separat i hver fil.
                    if (!ErSammeTransaktion(eksisterende, besoeg))
                    {
                        throw new InvalidOperationException(
                            "Samme transaktions-ID findes med " +
                            "forskellige tidspunkter eller minutter. " +
                            "Importen er afvist.");
                    }

                    // CONTINUE:
                    // Spring dubletten over uden at tælle den igen.
                    continue;
                }

                // DICTIONARY:
                // Gemmer ID'et midlertidigt, så endnu en forekomst
                // i samme import også kan opdages.
                kendteId.Add(besoeg.TransaktionsId, besoeg);

                // LISTE:
                // Denne registrering er ny og skal tilføjes.
                tilfoejelser.Add(besoeg);
            }

            // LISTE:
            // Først nu tilføjer vi alle godkendte nye registreringer.
            // Hvis der opstod en fejl i løkken, nåede vi ikke hertil.
            _busbesoeg.AddRange(tilfoejelser);

            // RETURN:
            // Antal reelt tilføjede registreringer (uden ID-dubletter).
            return tilfoejelser.Count;
        }

        // PRIVAT HJÆLPEMETODE:
        // Sammenligner oplysningerne for samme transaktions-ID.
        // En fejl i én af værdierne kræver manuel afklaring.
        private static bool ErSammeTransaktion(
            Busbesoeg a,
            Busbesoeg b)
        {
            return a.Indgangstid == b.Indgangstid &&
                   a.Udgangstid == b.Udgangstid &&
                   a.Opholdsminutter == b.Opholdsminutter;
        }

        // METODE:
        // Returnerer en kopi af listen til WPF og andre services.
        // Det beskytter selve listestrukturen mod direkte ændringer.
        public List<Busbesoeg> HentAlle()
        {
            return _busbesoeg.ToList();
        }

        // METODE:
        // Kontrollerer, om vi har mindst ét busbesøg med den dato.
        // Datoen kommer fra bussens indgangstid.
        public bool ErDriftsdatoImporteret(DateTime dato)
        {
            return _busbesoeg.Any(
                b => b.Driftsdato == dato.Date);
        }

        // METODE:
        // Fjerner alle registreringer, hvis INDGANGSDATO
        // svarer til den dato, medarbejderen har valgt.
        //
        // Dette sletter ikke nabodagens registreringer,
        // selv om nogle busser forlader terminalen efter midnat.
        // De fjernede transaktions-ID'er kan genimporteres.
        public int SletDriftsdato(DateTime dato)
        {
            // LIST-METODE:
            // RemoveAll returnerer antallet af slettede busbesøg.
            return _busbesoeg.RemoveAll(
                b => b.Driftsdato == dato.Date);
        }
    }
}

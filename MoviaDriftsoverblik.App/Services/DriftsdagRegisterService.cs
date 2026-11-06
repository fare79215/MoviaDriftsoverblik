
using System;
using System.Collections.Generic;
using System.Linq;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Samler de klasser, som håndterer programmets logik.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Holder styr på importerede busbesøg og driftsdatoer.
    //
    // Klassen har tre hovedopgaver:
    // 1. Gemme busbesøg fra CSV-importen.
    // 2. Forhindre dobbeltimport af en driftsdato.
    // 3. Slette busbesøg fra en bestemt driftsdato.
    public class DriftsdagRegisterService
    {
        // PRIVAT FELT:
        // Listen indeholder alle importerede busbesøg.
        //
        // readonly betyder, at vi ikke kan udskifte
        // selve listen med en anden liste.
        // Vi kan stadig tilføje og slette elementer.
        private readonly List<Busbesoeg> _busbesoeg = new();

        // METODE:
        // Importerer en samling busbesøg.
        //
        // Hvis en driftsdato allerede findes,
        // afvises hele den nye import.
        public void ImporterBusbesoeg(
            IEnumerable<Busbesoeg> nyeBusbesoeg)
        {
            // BETINGELSE:
            // Kontrollerer at input ikke er null.
            if (nyeBusbesoeg == null)
            {
                throw new ArgumentNullException(
                    nameof(nyeBusbesoeg));
            }

            // LINQ:
            // Omdanner de nye registreringer til en liste.
            // Vi arbejder med en kopi af samlingen.
            List<Busbesoeg> nyeListe = nyeBusbesoeg.ToList();

            // BETINGELSE:
            // Hvis der ikke er nogen busbesøg,
            // er der intet at tilføje.
            if (nyeListe.Count == 0)
            {
                return;
            }

            // LINQ:
            // Finder alle driftsdatoer, som allerede
            // findes i vores register.
            //
            // HashSet bruges til hurtigt at kontrollere,
            // om en bestemt dato allerede eksisterer.
            HashSet<DateTime> eksisterendeDatoer = new(
                _busbesoeg.Select(b => b.Driftsdato.Date));

            // LINQ:
            // Finder de forskellige driftsdatoer
            // i den nye import.
            //
            // Distinct fjerner gentagne datoer.
            // Flere busbesøg på samme dato er tilladt.
            var nyeDatoer = nyeListe
                .Select(b => b.Driftsdato.Date)
                .Distinct()
                .ToList();

            // LINQ:
            // Undersøger om nogle af de nye datoer
            // allerede findes i registret.
            var dubletDatoer = nyeDatoer
                .Where(d => eksisterendeDatoer.Contains(d))
                .ToList();

            // BETINGELSE:
            // Hvis der findes mindst én dubletdato,
            // afvises hele importen.
            if (dubletDatoer.Count > 0)
            {
                // LINQ:
                // Omdanner dubletdatoerne til tekst.
                string datoTekst = string.Join(
                    ", ",
                    dubletDatoer.Select(
                        d => d.ToString("dd-MM-yyyy")));

                // EXCEPTION:
                // Sender en fejlbesked til den kode,
                // som har kaldt denne metode.
                //
                // Ingen nye busbesøg er tilføjet endnu.
                throw new InvalidOperationException(
                    "Følgende driftsdatoer er allerede " +
                    "importeret: " + datoTekst);
            }

            // METODE:
            // Tilføjer alle de nye busbesøg.
            //
            // Dette sker først, når alle datoer
            // er blevet kontrolleret.
            _busbesoeg.AddRange(nyeListe);
        }

        // METODE:
        // Returnerer alle importerede busbesøg.
        public List<Busbesoeg> HentAlle()
        {
            // ToList opretter en ny liste.
            // Dermed kan anden kode ikke direkte
            // tilføje eller fjerne elementer
            // i vores private liste.
            return _busbesoeg.ToList();
        }

        // METODE:
        // Kontrollerer om en driftsdato findes.
        public bool ErDriftsdatoImporteret(DateTime dato)
        {
            // LINQ:
            // Any returnerer true, hvis mindst
            // ét busbesøg har den ønskede dato.
            //
            // Date sikrer, at klokkeslættet
            // ikke påvirker sammenligningen.
            return _busbesoeg.Any(
                b => b.Driftsdato.Date == dato.Date);
        }

        // METODE:
        // Sletter alle busbesøg på den valgte dato.
        //
        // Returnerer antallet af slettede registreringer.
        public int SletDriftsdato(DateTime dato)
        {
            // LIST-METODE:
            // RemoveAll gennemgår hele listen
            // og fjerner de registreringer,
            // som matcher den valgte driftsdato.
            int antalSlettede = _busbesoeg.RemoveAll(
                b => b.Driftsdato.Date == dato.Date);

            // RETURN:
            // Fortæller hvor mange busbesøg
            // der blev slettet fra registret.
            return antalSlettede;
        }
    }
}

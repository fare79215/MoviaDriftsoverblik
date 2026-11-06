
using System;
using System.Collections.Generic;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Samler programmets serviceklasser.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Har ansvaret for at behandle flere CSV-filer
    // som én samlet import.
    public class CsvMasseImportService
    {
        // METODE:
        // Modtager flere CSV-filstier og returnerer
        // alle gyldige busbesøg fra filerne.
        public List<Busbesoeg> LaesFiler(
            IEnumerable<string> filstier)
        {
            // VALIDERING:
            // Kontrollerer at filstier er angivet.
            if (filstier == null)
            {
                throw new ArgumentNullException(
                    nameof(filstier));
            }

            // LISTE:
            // Indeholder alle gyldige busbesøg
            // fra den samlede CSV-import.
            List<Busbesoeg> alleBusbesoeg = new();

            // OBJEKT:
            // Opretter vores eksisterende CSV-service,
            // som læser og validerer den enkelte fil.
            CsvImportService importService = new();

            // LØKKE:
            // Gennemgår hver CSV-fil.
            foreach (string filsti in filstier)
            {
                // METODEKALD:
                // Læser gyldige Success-registreringer
                // fra den aktuelle fil.
                List<Busbesoeg> busserFraFil =
                    importService.LaesCsv(filsti);

                // VIGTIG FORRETNINGSREGEL:
                // En CSV-rapport kan indeholde busbesøg,
                // som fortsætter efter midnat.
                //
                // Derfor kan forskellige CSV-filer
                // lovligt indeholde registreringer
                // med samme kalenderdato.
                //
                // Vi må ikke afvise en fil alene,
                // fordi kalenderdatoen allerede findes
                // i en anden fil.

                // LISTE:
                // Tilføjer alle gyldige busbesøg
                // til den samlede import.
                alleBusbesoeg.AddRange(busserFraFil);
            }

            // RETURN:
            // Returnerer først den samlede liste,
            // når alle CSV-filer er behandlet korrekt.
            //
            // Hvis en fil fejler under indlæsningen,
            // returneres der ikke et delvist resultat.
            return alleBusbesoeg;
        }
    }
}

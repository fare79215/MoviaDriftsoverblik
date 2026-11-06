
using System;
using System.Collections.Generic;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Samler programmets services.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Har ansvaret for at behandle flere CSV-filer
    // som én samlet import.
    public class CsvMasseImportService
    {
        // METODE:
        // Modtager en samling filstier og returnerer
        // busbesøg fra alle filerne.
        public List<Busbesoeg> LaesFiler(
            IEnumerable<string> filstier)
        {
            // VALIDERING:
            // Filernes placeringer skal være angivet.
            if (filstier == null)
            {
                throw new ArgumentNullException(
                    nameof(filstier));
            }

            // LISTE:
            // Her samles alle importerede busbesøg.
            List<Busbesoeg> alleBusbesoeg = new();

            // OBJEKT:
            // Anvender vores eksisterende CSV-service.
            CsvImportService importService = new();

            // LØKKE:
            // Behandler hver CSV-fil i samlingen.
            foreach (string filsti in filstier)
            {
                // METODEKALD:
                // Læser alle Success-registreringer
                // fra den aktuelle fil.
                List<Busbesoeg> busserFraFil =
                    importService.LaesCsv(filsti);

                // LISTE:
                // Samler busbesøgene fra filerne.
                alleBusbesoeg.AddRange(busserFraFil);
            }

            // RETURN:
            // Listen returneres først, når samtlige
            // CSV-filer er behandlet uden fejl.
            return alleBusbesoeg;
        }
    }
}

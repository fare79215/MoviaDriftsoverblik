
using System;
using System.Collections.Generic;
using System.IO;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Indeholder services til behandling af CSV-filer.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Håndterer import af en eller flere CSV-filer.
    public class CsvMasseImportService
    {
        // METODE:
        // Importerer flere CSV-filer og samler
        // alle gyldige busbesøg i én liste.
        public List<Busbesoeg> LaesFiler(
            IEnumerable<string> filstier)
        {
            // VALIDERING:
            // Kontrollerer at filstier ikke er null.
            if (filstier == null)
            {
                throw new ArgumentNullException(
                    nameof(filstier));
            }

            // LISTE:
            // Samler busbesøg fra alle CSV-filer.
            List<Busbesoeg> alleBusbesoeg = new();

            // OBJEKT:
            // Opretter vores eksisterende CSV-importservice.
            CsvImportService importService = new();

            // LØKKE:
            // Gennemgår alle valgte CSV-filer.
            foreach (string filsti in filstier)
            {
                // METODEKALD:
                // Læser alle gyldige busbesøg fra filen.
                List<Busbesoeg> busserFraFil =
                    importService.LaesCsv(filsti);

                // LISTE:
                // Tilføjer busbesøgene til den samlede liste.
                //
                // Vi kontrollerer ikke dubletter alene
                // ud fra indgangstidens kalenderdato,
                // fordi busbesøg kan fortsætte over midnat.
                alleBusbesoeg.AddRange(busserFraFil);
            }

            // RETURN:
            // Returnerer alle busbesøg, når
            // samtlige filer er behandlet.
            return alleBusbesoeg;
        }

        // NY METODE:
        // Indlæser en CSV-fil som en importeret driftsdag.
        //
        // Driftsdatoen gives som argument,
        // fordi den kan være forskellig fra
        // busbesøgenes kalenderdato.
        public ImporteretDriftsdag LaesDriftsdag(
            string filsti,
            DateTime driftsdato)
        {
            // VALIDERING:
            // Kontrollerer at filstien er angivet.
            if (string.IsNullOrWhiteSpace(filsti))
            {
                throw new ArgumentException(
                    "Filstien må ikke være tom.",
                    nameof(filsti));
            }

            // OBJEKT:
            // Opretter vores eksisterende CSV-service.
            CsvImportService importService = new();

            // METODEKALD:
            // Læser alle gyldige busbesøg fra CSV-filen.
            List<Busbesoeg> busserFraFil =
                importService.LaesCsv(filsti);

            // METODE:
            // Henter filnavnet uden mappestien.
            string filnavn = Path.GetFileName(filsti);

            // OBJEKT:
            // Opretter en importeret driftsdag.
            //
            // Busbesøgene beholder deres faktiske tider,
            // men knyttes til den angivne driftsdato.
            ImporteretDriftsdag driftsdag =
                new ImporteretDriftsdag(
                    driftsdato,
                    filnavn,
                    busserFraFil);

            // RETURN:
            // Returnerer driftsdagen med alle busbesøg.
            return driftsdag;
        }
    }
}

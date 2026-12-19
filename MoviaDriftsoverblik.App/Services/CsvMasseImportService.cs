using System;
using System.Collections.Generic;
using System.IO;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Håndterer import af en eller flere CSV-filer.
    public class CsvMasseImportService
    {
        // Samler busbesøg fra de valgte CSV-filer.
        public List<Busbesoeg> LaesFiler(IEnumerable<string> filstier)
        {
            if (filstier == null)
            {
                throw new ArgumentNullException(nameof(filstier));
            }

            List<Busbesoeg> alleBusbesoeg = new();
            CsvImportService importService = new();

            foreach (string filsti in filstier)
            {
                List<Busbesoeg> busserFraFil =
                    importService.LaesCsv(filsti);

                alleBusbesoeg.AddRange(busserFraFil);
            }

            return alleBusbesoeg;
        }

        // Indlæser en CSV-fil og knytter den til en angivet driftsdato.
        public ImporteretDriftsdag LaesDriftsdag(
            string filsti,
            DateTime driftsdato)
        {
            if (string.IsNullOrWhiteSpace(filsti))
            {
                throw new ArgumentException(
                    "Filstien må ikke være tom.",
                    nameof(filsti));
            }

            CsvImportService importService = new();

            List<Busbesoeg> busserFraFil =
                importService.LaesCsv(filsti);

            string filnavn = Path.GetFileName(filsti);

            // Busbesøgene beholder deres oprindelige tidspunkter.
            return new ImporteretDriftsdag(
                driftsdato,
                filnavn,
                busserFraFil);
        }
    }
}
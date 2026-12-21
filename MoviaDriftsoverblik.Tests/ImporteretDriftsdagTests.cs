using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester import af en driftsdag med busbesøg på tværs af midnat.
    [TestClass]
    public class ImporteretDriftsdagTests
    {
        [TestMethod]
        public void LaesDriftsdag_BevarerDriftsdatoOverMidnat()
        {
            // Arrange
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                const string kolonner =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity";

                // CSV-filen indeholder busbesøg før og efter midnat.
                string csv =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-01 23:50,2026-10-02 00:05,15\n" +
                    "Success,Operatoer02,2026-10-02 00:10,2026-10-02 00:20,10";

                File.WriteAllText(filsti, csv);

                CsvMasseImportService service = new();

                DateTime driftsdato = new(2026, 10, 1);

                // Act
                var resultat = service.LaesDriftsdag(filsti, driftsdato);

                // Assert
                Assert.AreEqual(driftsdato, resultat.Driftsdato);

                Assert.HasCount(2, resultat.Busbesoeg);

                Assert.AreEqual(
                    new DateTime(2026, 10, 2),
                    resultat.Busbesoeg[1].Indgangstid.Date);

                Assert.AreEqual(
                    25, resultat.Busbesoeg.Sum(b => b.Opholdsminutter));
            }
            finally
            {
                // Sletter den midlertidige testfil.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }
    }
}
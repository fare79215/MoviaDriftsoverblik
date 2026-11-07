
using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Indeholder vores automatiserede tests.
namespace MoviaDriftsoverblik.Tests
{
    // TESTKLASSE:
    // Kontrollerer at busbesøg efter midnat
    // knyttes til den korrekte driftsdato.
    [TestClass]
    public class ImporteretDriftsdagTests
    {
        // TEST 12:
        // En CSV-fil for 1. oktober indeholder
        // også en busregistrering efter midnat.
        //
        // Begge registreringer skal stadig
        // tilhøre driftsdagen 1. oktober.
        [TestMethod]
        public void LaesDriftsdag_BevarerDriftsdatoOverMidnat()
        {
            // ARRANGE:
            // Opretter en midlertidig CSV-fil.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Definerer CSV-filens kolonner.
                string kolonner =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity";

                // STRING:
                // Første bus kommer før midnat.
                //
                // Anden bus kommer efter midnat,
                // men tilhører samme CSV-driftsdag.
                string csv =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-01 23:50,2026-10-02 00:05,15\n" +
                    "Success,Operatoer02,2026-10-02 00:10,2026-10-02 00:20,10";

                // METODE:
                // Skriver testdata til CSV-filen.
                File.WriteAllText(filsti, csv);

                // OBJEKT:
                // Opretter masseimportservicen.
                CsvMasseImportService service = new();

                // VARIABEL:
                // Angiver den korrekte driftsdato.
                DateTime driftsdato =
                    new DateTime(2026, 10, 1);

                // ACT:
                // Indlæser CSV-filen som én driftsdag.
                var resultat = service.LaesDriftsdag(
                    filsti,
                    driftsdato);

                // ASSERT:
                // Driftsdatoen skal være 1. oktober.
                Assert.AreEqual(
                    driftsdato,
                    resultat.Driftsdato);

                // ASSERT:
                // Begge busbesøg skal være bevaret.
                Assert.AreEqual(
                    2,
                    resultat.Busbesoeg.Count);

                // ASSERT:
                // Det andet busbesøg har faktisk
                // indgangstid den 2. oktober.
                Assert.AreEqual(
                    new DateTime(2026, 10, 2),
                    resultat.Busbesoeg[1].Indgangstid.Date);

                // ASSERT:
                // Begge busbesøg skal samlet
                // have 25 opholdsminutter.
                Assert.AreEqual(
                    25,
                    resultat.Busbesoeg.Sum(
                        b => b.Opholdsminutter));
            }
            finally
            {
                // OPRYDNING:
                // Sletter den midlertidige CSV-fil.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }
    }
}

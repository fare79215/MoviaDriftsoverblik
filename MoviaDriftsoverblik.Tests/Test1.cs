
using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Indeholder vores automatiske tests.
namespace MoviaDriftsoverblik.Tests
{
    // KLASSE:
    // Samler alle tests af CsvImportService.
    [TestClass]
    public class CsvImportServiceTests
    {
        // TEST 1:
        // Kontrollerer, at kun Success importeres.
        [TestMethod]
        public void LaesCsv_ImportererKunSuccess()
        {
            // ARRANGE:
            // Opretter en midlertidig CSV-fil.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Indeholder to registreringer med
                // forskellige statusværdier.
                string csvIndhold =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity\n" +
                    "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                    "Failed,Operatoer02,2026-10-20 09:00,2026-10-20 09:30,30";

                // METODE:
                // Skriver indholdet til CSV-filen.
                File.WriteAllText(filsti, csvIndhold);

                // OBJEKT:
                // Opretter den service, vi tester.
                CsvImportService service = new();

                // ACT:
                // Importerer CSV-filen.
                var resultat = service.LaesCsv(filsti);

                // ASSERT:
                // Kun én registrering må importeres.
                Assert.AreEqual(1, resultat.Count);

                // ASSERT:
                // Opholdstiden skal være 10 minutter.
                Assert.AreEqual(
                    10,
                    resultat[0].Opholdsminutter);

                // ASSERT:
                // Driftsdatoen skal være korrekt.
                Assert.AreEqual(
                    new DateTime(2026, 10, 20),
                    resultat[0].Driftsdato);
            }
            finally
            {
                // BETINGELSE:
                // Sletter den midlertidige fil.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }

        // TEST 2:
        // Kontrollerer automatisk beregning
        // af en manglende udgangstid.
        [TestMethod]
        public void LaesCsv_BeregnerManglendeUdgangstid()
        {
            // ARRANGE:
            // Opretter en midlertidig CSV-fil.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Udgangstiden mangler.
                // Opholdstiden er 15 minutter.
                string csvIndhold =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity\n" +
                    "Success,Operatoer01,2026-10-20 08:00,,15";

                // METODE:
                // Skriver CSV-indholdet til filen.
                File.WriteAllText(filsti, csvIndhold);

                // OBJEKT:
                // Opretter vores CSV-importservice.
                CsvImportService service = new();

                // ACT:
                // Læser den oprettede CSV-fil.
                var resultat = service.LaesCsv(filsti);

                // ASSERT:
                // Én registrering skal importeres.
                Assert.AreEqual(1, resultat.Count);

                // ASSERT:
                // Indgangstiden skal være 08:00.
                Assert.AreEqual(
                    new DateTime(2026, 10, 20, 8, 0, 0),
                    resultat[0].Indgangstid);

                // ASSERT:
                // Udgangstiden skal være 08:15.
                Assert.AreEqual(
                    new DateTime(2026, 10, 20, 8, 15, 0),
                    resultat[0].Udgangstid);

                // ASSERT:
                // Opholdstiden skal være 15 minutter.
                Assert.AreEqual(
                    15,
                    resultat[0].Opholdsminutter);

                // ASSERT:
                // Udgangstiden skal være markeret
                // som automatisk beregnet.
                Assert.IsTrue(
                    resultat[0].ErUdgangstidBeregnet);
            }
            finally
            {
                // BETINGELSE:
                // Sletter filen efter testen.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }

        // TEST 3:
        // Kontrollerer, at ugyldige minutter
        // medfører afvisning af CSV-importen.
        [TestMethod]
        public void LaesCsv_AfviserUgyldigeOpholdsminutter()
        {
            // ARRANGE:
            // Opretter en midlertidig CSV-fil.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Første registrering er gyldig.
                // Anden registrering har ugyldig quantity.
                string csvIndhold =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity\n" +
                    "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                    "Success,Operatoer02,2026-10-20 09:00,2026-10-20 09:30,ABC";

                // METODE:
                // Skriver CSV-filen.
                File.WriteAllText(filsti, csvIndhold);

                // OBJEKT:
                // Opretter vores CSV-importservice.
                CsvImportService service = new();

                // ACT OG ASSERT:
                // Forventer en FormatException,
                // fordi quantity er ugyldig.
                Assert.ThrowsExactly<FormatException>(() =>
                {
                    service.LaesCsv(filsti);
                });
            }
            finally
            {
                // BETINGELSE:
                // Sletter filen efter testen.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }

        // TEST 4:
        // Kontrollerer, at en ugyldig dato
        // medfører afvisning af CSV-importen.
        [TestMethod]
        public void LaesCsv_AfviserUgyldigDato()
        {
            // ARRANGE:
            // Opretter en midlertidig CSV-fil.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Første registrering er gyldig.
                // Anden registrering har klokkeslæt 25:15.
                string csvIndhold =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity\n" +
                    "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                    "Success,Operatoer02,2026-10-20 25:15,2026-10-20 09:30,15";

                // METODE:
                // Opretter CSV-filen.
                File.WriteAllText(filsti, csvIndhold);

                // OBJEKT:
                // Opretter CSV-importservice.
                CsvImportService service = new();

                // ACT OG ASSERT:
                // Forventer en FormatException,
                // fordi indgangstiden er ugyldig.
                Assert.ThrowsExactly<FormatException>(() =>
                {
                    service.LaesCsv(filsti);
                });
            }
            finally
            {
                // BETINGELSE:
                // Sletter CSV-filen efter testen.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }
    }
}


using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Samler testene i vores testprojekt.
namespace MoviaDriftsoverblik.Tests
{
    // KLASSE:
    // Indeholder automatiske tests af masseimporten.
    [TestClass]
    public class CsvMasseImportServiceTests
    {
        // TESTMETODE 5:
        // Kontrollerer import af flere CSV-filer.
        [TestMethod]
        public void LaesFiler_ImportererFlereCsvFiler()
        {
            // ARRANGE:
            // Opretter to midlertidige filstier.
            string filsti1 = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            string filsti2 = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Definerer CSV-filernes kolonner.
                string kolonner =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity";

                // STRING:
                // Første fil indeholder en Success
                // og en Failed-registrering.
                string csv1 =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                    "Failed,Operatoer02,2026-10-20 09:00,2026-10-20 09:30,30";

                // STRING:
                // Anden fil indeholder en Success
                // fra en anden driftsdato.
                string csv2 =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-21 10:00,2026-10-21 10:15,15";

                // METODE:
                // Skriver indholdet til begge filer.
                File.WriteAllText(filsti1, csv1);
                File.WriteAllText(filsti2, csv2);

                // OBJEKT:
                // Opretter masseimportservicen.
                CsvMasseImportService service = new();

                // ACT:
                // Importerer begge CSV-filer.
                var resultat = service.LaesFiler(
                    new[] { filsti1, filsti2 });

                // ASSERT:
                // Kontrollerer antallet af busbesøg.
                Assert.AreEqual(2, resultat.Count);

                // ASSERT:
                // Kontrollerer samlede opholdsminutter.
                Assert.AreEqual(
                    25,
                    resultat.Sum(b => b.Opholdsminutter));

                // ASSERT:
                // Kontrollerer antallet af driftsdage.
                Assert.AreEqual(
                    2,
                    resultat.Select(b => b.Driftsdato)
                            .Distinct()
                            .Count());
            }
            finally
            {
                // OPRYDNING:
                // Sletter midlertidige CSV-filer.
                if (File.Exists(filsti1))
                    File.Delete(filsti1);

                if (File.Exists(filsti2))
                    File.Delete(filsti2);
            }
        }

        // TESTMETODE 6:
        // Kontrollerer at hele importen afvises,
        // hvis en af filerne indeholder en fejl.
        [TestMethod]
        public void LaesFiler_AfviserSamletImportVedFejl()
        {
            // ARRANGE:
            // Opretter to midlertidige filstier.
            string filsti1 = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            string filsti2 = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                // STRING:
                // Definerer CSV-filernes kolonner.
                string kolonner =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity";

                // STRING:
                // Første CSV-fil indeholder gyldige data.
                string csv1 =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10";

                // STRING:
                // Anden CSV-fil indeholder ugyldig quantity.
                string csv2 =
                    kolonner + "\n" +
                    "Success,Operatoer02,2026-10-21 09:00,2026-10-21 09:30,ABC";

                // METODE:
                // Opretter begge CSV-filer.
                File.WriteAllText(filsti1, csv1);
                File.WriteAllText(filsti2, csv2);

                // OBJEKT:
                // Opretter masseimportservicen.
                CsvMasseImportService service = new();

                // ACT OG ASSERT:
                // Kontrollerer at servicen afviser
                // importen ved ugyldige data.
                Assert.ThrowsExactly<FormatException>(() =>
                {
                    service.LaesFiler(
                        new[] { filsti1, filsti2 });
                });
            }
            finally
            {
                // OPRYDNING:
                // Sletter de midlertidige filer.
                if (File.Exists(filsti1))
                    File.Delete(filsti1);

                if (File.Exists(filsti2))
                    File.Delete(filsti2);
            }
        }
    }
}

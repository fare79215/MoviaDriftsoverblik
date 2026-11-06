
using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Samler testene i testprojektet.
namespace MoviaDriftsoverblik.Tests
{
    // TESTKLASSE:
    // Kontrollerer at masseimporten tillader
    // busbesøg, som fortsætter over midnat.
    [TestClass]
    public class CsvDubletDatoTests
    {
        // TEST 11:
        // To forskellige CSV-rapporter må gerne
        // indeholde besøg med samme kalenderdato.
        [TestMethod]
        public void LaesFiler_TilladerBusbesoegOverMidnat()
        {
            // ARRANGE:
            // Opretter to midlertidige CSV-filer.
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

                // FØRSTE RAPPORT:
                // Indeholder et besøg før midnat
                // og et besøg efter midnat.
                string csv1 =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-01 23:50,2026-10-02 00:05,15\n" +
                    "Success,Operatoer01,2026-10-02 00:10,2026-10-02 00:20,10";

                // ANDEN RAPPORT:
                // Indeholder et andet busbesøg
                // fra 2. oktober.
                string csv2 =
                    kolonner + "\n" +
                    "Success,Operatoer02,2026-10-02 08:00,2026-10-02 08:15,15";

                // METODE:
                // Skriver indholdet til testfilerne.
                File.WriteAllText(filsti1, csv1);
                File.WriteAllText(filsti2, csv2);

                // OBJEKT:
                // Opretter masseimportservicen.
                CsvMasseImportService service = new();

                // ACT:
                // Importerer begge rapporter samlet.
                var resultat = service.LaesFiler(
                    new[] { filsti1, filsti2 });

                // ASSERT:
                // Alle tre busbesøg skal accepteres.
                Assert.AreEqual(3, resultat.Count);

                // ASSERT:
                // Opholdsminutterne skal være:
                // 15 + 10 + 15 = 40 minutter.
                Assert.AreEqual(
                    40,
                    resultat.Sum(b => b.Opholdsminutter));
            }
            finally
            {
                // OPRYDNING:
                // Sletter de midlertidige testfiler.
                if (File.Exists(filsti1))
                    File.Delete(filsti1);

                if (File.Exists(filsti2))
                    File.Delete(filsti2);
            }
        }
    }
}

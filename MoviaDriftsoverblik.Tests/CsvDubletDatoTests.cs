using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester import af busbesøg på tværs af midnat.
    [TestClass]
    public class CsvDubletDatoTests
    {
        [TestMethod]
        public void LaesFiler_TilladerBusbesoegOverMidnat()
        {
            // Arrange
            string filsti1 = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            string filsti2 = Path.Combine(
                Path.GetTempPath(),
                $"csvtest_{Guid.NewGuid():N}.csv");

            try
            {
                const string kolonner =
                    "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity";

                // Første fil indeholder busbesøg på begge sider af midnat.
                string csv1 =
                    kolonner + "\n" +
                    "Success,Operatoer01,2026-10-01 23:50,2026-10-02 00:05,15\n" +
                    "Success,Operatoer01,2026-10-02 00:10,2026-10-02 00:20,10";

                // Anden fil indeholder et yderligere besøg den 2. oktober.
                string csv2 =
                    kolonner + "\n" +
                    "Success,Operatoer02,2026-10-02 08:00,2026-10-02 08:15,15";

                File.WriteAllText(filsti1, csv1);
                File.WriteAllText(filsti2, csv2);

                CsvMasseImportService service = new();

                // Act
                var resultat = service.LaesFiler(
                    new[] { filsti1, filsti2 });

                // Assert
                Assert.HasCount(3, resultat);

                Assert.AreEqual(
                    40, resultat.Sum(b => b.Opholdsminutter));
            }
            finally
            {
                // Sletter de midlertidige testfiler.
                if (File.Exists(filsti1))
                {
                    File.Delete(filsti1);
                }

                if (File.Exists(filsti2))
                {
                    File.Delete(filsti2);
                }
            }
        }
    }
}
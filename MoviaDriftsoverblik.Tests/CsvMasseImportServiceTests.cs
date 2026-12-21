using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester masseimport af CSV-filer og håndtering af ugyldige data.
    [TestClass]
    public class CsvMasseImportServiceTests
    {
        private readonly CsvMasseImportService _service = new();

        private readonly string _mappe = Path.Combine(
            Path.GetTempPath(),
            $"csvtest_{Guid.NewGuid():N}");

        private const string Kolonner =
            "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity\n";

        // Opretter en midlertidig mappe før hver test.
        [TestInitialize]
        public void OpretTestmappe()
        {
            Directory.CreateDirectory(_mappe);
        }

        // Fjerner testfiler og mappe efter hver test.
        [TestCleanup]
        public void RydOp()
        {
            if (Directory.Exists(_mappe))
            {
                Directory.Delete(_mappe, true);
            }
        }

        // Kontrollerer import af flere CSV-filer med forskellige driftsdatoer.
        [TestMethod]
        public void LaesFiler_ImportererFlereCsvFiler()
        {
            // Arrange
            string filsti1 = Path.Combine(_mappe, "20.csv");
            string filsti2 = Path.Combine(_mappe, "21.csv");

            string csv1 =
                Kolonner +
                "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                "Failed,Operatoer02,2026-10-20 09:00,2026-10-20 09:30,30";

            string csv2 =
                Kolonner +
                "Success,Operatoer01,2026-10-21 10:00,2026-10-21 10:15,15";

            File.WriteAllText(filsti1, csv1);
            File.WriteAllText(filsti2, csv2);

            // Act
            var resultat = _service.LaesFiler(
                new[] { filsti1, filsti2 });

            // Assert
            Assert.HasCount(2, resultat);

            Assert.AreEqual(
                25, resultat.Sum(b => b.Opholdsminutter));

            Assert.AreEqual(
                2, resultat.Select(b => b.Driftsdato)
                           .Distinct()
                           .Count());
        }

        // Kontrollerer at masseimporten afvises ved ugyldige opholdsminutter.
        [TestMethod]
        public void LaesFiler_AfviserSamletImportVedFejl()
        {
            // Arrange
            string filsti1 = Path.Combine(_mappe, "20.csv");
            string filsti2 = Path.Combine(_mappe, "21.csv");

            string csv1 =
                Kolonner +
                "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10";

            string csv2 =
                Kolonner +
                "Success,Operatoer02,2026-10-21 09:00,2026-10-21 09:30,ABC";

            File.WriteAllText(filsti1, csv1);
            File.WriteAllText(filsti2, csv2);

            // Act og Assert
            Assert.ThrowsExactly<FormatException>(() =>
            {
                _service.LaesFiler(new[] { filsti1, filsti2 });
            });
        }
    }
}
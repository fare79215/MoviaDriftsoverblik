using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester CSV-import og validering af registreringer.
    [TestClass]
    public class CsvImportServiceTests
    {
        private readonly CsvImportService _service = new();

        private readonly string _filsti = Path.Combine(
            Path.GetTempPath(),
            $"csvtest_{Guid.NewGuid():N}.csv");

        private const string Kolonner =
            "sendstatus,operatorId,entranceDateTime,exitDateTime,quantity";

        // Sletter den midlertidige CSV-fil efter hver test.
        [TestCleanup]
        public void RydOp()
        {
            if (File.Exists(_filsti))
            {
                File.Delete(_filsti);
            }
        }

        // Kontrollerer at kun registreringer med status Success importeres.
        [TestMethod]
        public void LaesCsv_ImportererKunSuccess()
        {
            // Arrange
            string csvIndhold =
                Kolonner + "\n" +
                "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                "Failed,Operatoer02,2026-10-20 09:00,2026-10-20 09:30,30";

            File.WriteAllText(_filsti, csvIndhold);

            // Act
            var resultat = _service.LaesCsv(_filsti);

            // Assert
            Assert.HasCount(1, resultat);

            Assert.AreEqual(10, resultat[0].Opholdsminutter);

            Assert.AreEqual(
                new DateTime(2026, 10, 20),
                resultat[0].Driftsdato);
        }

        // Kontrollerer beregning af en manglende udgangstid.
        [TestMethod]
        public void LaesCsv_BeregnerManglendeUdgangstid()
        {
            // Arrange
            string csvIndhold =
                Kolonner + "\n" +
                "Success,Operatoer01,2026-10-20 08:00,,15";

            File.WriteAllText(_filsti, csvIndhold);

            // Act
            var resultat = _service.LaesCsv(_filsti);

            // Assert
            Assert.HasCount(1, resultat);

            Assert.AreEqual(
                new DateTime(2026, 10, 20, 8, 0, 0),
                resultat[0].Indgangstid);

            Assert.AreEqual(
                new DateTime(2026, 10, 20, 8, 15, 0),
                resultat[0].Udgangstid);

            Assert.AreEqual(15, resultat[0].Opholdsminutter);

            Assert.IsTrue(resultat[0].ErUdgangstidBeregnet);
        }

        // Kontrollerer at ugyldige opholdsminutter afvises.
        [TestMethod]
        public void LaesCsv_AfviserUgyldigeOpholdsminutter()
        {
            // Arrange
            string csvIndhold =
                Kolonner + "\n" +
                "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                "Success,Operatoer02,2026-10-20 09:00,2026-10-20 09:30,ABC";

            File.WriteAllText(_filsti, csvIndhold);

            // Act og Assert
            Assert.ThrowsExactly<FormatException>(() =>
            {
                _service.LaesCsv(_filsti);
            });
        }

        // Kontrollerer at et ugyldigt klokkeslæt afvises.
        [TestMethod]
        public void LaesCsv_AfviserUgyldigDato()
        {
            // Arrange
            string csvIndhold =
                Kolonner + "\n" +
                "Success,Operatoer01,2026-10-20 08:00,2026-10-20 08:10,10\n" +
                "Success,Operatoer02,2026-10-20 25:15,2026-10-20 09:30,15";

            File.WriteAllText(_filsti, csvIndhold);

            // Act og Assert
            Assert.ThrowsExactly<FormatException>(() =>
            {
                _service.LaesCsv(_filsti);
            });
        }
    }
}
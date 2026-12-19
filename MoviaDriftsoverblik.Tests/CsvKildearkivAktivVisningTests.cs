using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester kildearkivet, aktive driftsdatoer og dubletkontrol.
    [TestClass]
    public class CsvKildearkivAktivVisningTests
    {
        private readonly CsvKildearkivService _service = new();

        private readonly string _mappe = Path.Combine(
            Path.GetTempPath(),
            $"mtc_{Guid.NewGuid():N}");

        private const string Kolonner =
            "orderTransID,sendstatus,operatorId," +
            "entranceDateTime,exitDateTime,quantity\n";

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

        // Kontrollerer at en skjult driftsdato kan genaktiveres
        // uden at oprette dubletter i kildearkivet.
        [TestMethod]
        public void SletDato_BevarArkiv_OgGenaktiverVedGenimport()
        {
            // Arrange
            string filsti = Path.Combine(_mappe, "01.csv");

            string csv =
                Kolonner +
                "123,Success,OperatoerA," +
                "2026-10-01 09:00,2026-10-01 09:10,10";

            File.WriteAllText(filsti, csv);

            // Importerer CSV-filen.
            int antalImporterede =
                _service.ImporterFiler(new[] { filsti });

            Assert.AreEqual(1, antalImporterede);
            Assert.HasCount(1, _service.HentOriginaleSuccess());
            Assert.HasCount(1, _service.HentAktiveUnikkeBusbesoeg());

            // Fjerner driftsdatoen fra den aktive oversigt.
            int antalSlettede =
                _service.SletDriftsdato(new DateTime(2026, 10, 1));

            Assert.AreEqual(1, antalSlettede);
            Assert.HasCount(0, _service.HentAktiveUnikkeBusbesoeg());

            // De originale registreringer skal fortsat være arkiveret.
            Assert.HasCount(1, _service.HentOriginaleSuccess());
            Assert.HasCount(1, _service.HentFiler());

            // Genimporterer samme CSV-fil.
            int antalVedGenimport =
                _service.ImporterFiler(new[] { filsti });

            Assert.AreEqual(0, antalVedGenimport);
            Assert.HasCount(1, _service.HentOriginaleSuccess());
            Assert.HasCount(1, _service.HentAktiveUnikkeBusbesoeg());
        }

        // Kontrollerer at samme transaktion bevares i begge kildefiler,
        // men kun tælles én gang i den aktive oversigt.
        [TestMethod]
        public void ToKilder_SammeTransaktion_BevarBeggeMenTaelEnGang()
        {
            // Arrange
            string fil1 = Path.Combine(_mappe, "02.csv");
            string fil2 = Path.Combine(_mappe, "03.csv");

            string besoeg =
                "123,Success,OperatoerA," +
                "2026-10-02 23:55,2026-10-03 00:10,15";

            File.WriteAllText(fil1, Kolonner + besoeg);

            // Den anden fil indeholder også en Failed-registrering.
            File.WriteAllText(
                fil2,
                Kolonner + besoeg + "\n" +
                "124,Failed,OperatoerA," +
                "2026-10-03 08:00,2026-10-03 08:05,5");

            // Act
            int antalImporterede =
                _service.ImporterFiler(new[] { fil1, fil2 });

            var aktiveBusbesoeg =
                _service.HentAktiveUnikkeBusbesoeg();

            // Assert
            Assert.AreEqual(2, antalImporterede);
            Assert.HasCount(2, _service.HentOriginaleSuccess());
            Assert.HasCount(1, aktiveBusbesoeg);
            Assert.AreEqual(1, _service.HentAntalGentagelser());

            // Driftsdatoen følger indgangstidspunktet.
            Assert.AreEqual(
                new DateTime(2026, 10, 2),
                aktiveBusbesoeg[0].Driftsdato);
        }
    }
}
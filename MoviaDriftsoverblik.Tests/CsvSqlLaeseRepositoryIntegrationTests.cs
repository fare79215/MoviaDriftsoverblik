
using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester at gemte CSV-data kan hentes fra SQL Server.
    [TestClass]
    public class CsvSqlLaeseRepositoryIntegrationTests
    {
        [TestMethod]
        [TestCategory("Integration")]
        public void HentAlleArkiveredeFiler_SkalHenteOktoberData()
        {
            // Opretter forbindelsen og vores læse-repository.
            SqlForbindelseService sqlService = new();
            CsvSqlLaeseRepository repository = new(sqlService);

            // Henter de arkiverede filer fra SQL Server.
            var filer = repository.HentAlleArkiveredeFiler();

            // Finder den originale CSV-fil fra 1. oktober.
            var fil = filer.SingleOrDefault(f =>
                string.Equals(
                    f.Filnavn,
                    "01_okt_2026.csv",
                    StringComparison.OrdinalIgnoreCase));

            // Filen skal være til stede.
            Assert.IsNotNull(
                fil,
                "CSV-filen fra 1. oktober blev ikke fundet.");

            // Henter Success-registreringerne fra filen.
            var registreringer = fil!.SuccessRegistreringer;

            // Kontrollerer antal registreringer.
            Assert.AreEqual(106, registreringer.Count);

            // Kontrollerer samlede opholdsminutter.
            int minutter = registreringer.Sum(
                b => b.Opholdsminutter);

            Assert.AreEqual(1504, minutter);

            // Ingen af disse udgangstider var beregnede.
            Assert.AreEqual(
                0,
                registreringer.Count(
                    b => b.ErUdgangstidBeregnet));

            // Driftsdato skal være indgangsdatoen.
            Assert.IsTrue(registreringer.All(b =>
                b.Driftsdato.Date ==
                new DateTime(2026, 10, 1)));
        }
    }
}

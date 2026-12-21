using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester genindlæsning af arkiverede CSV-data fra SQL Server.
    [TestClass]
    public class CsvSqlLaeseRepositoryIntegrationTests
    {
        [TestMethod]
        [TestCategory("Integration")]
        public void HentAlleArkiveredeFiler_SkalHenteOktoberData()
        {
            // Arrange
            SqlForbindelseService sqlService = new();
            CsvSqlLaeseRepository repository = new(sqlService);

            const string filnavn = "01_okt_2026.csv";

            DateTime forventetDato = new(2026, 10, 1);

            // Act
            var filer = repository.HentAlleArkiveredeFiler();

            var fil = filer.SingleOrDefault(f =>
                string.Equals(
                    f.Filnavn,
                    filnavn,
                    StringComparison.OrdinalIgnoreCase));

            // Assert
            Assert.IsNotNull(
                fil,
                "CSV-filen fra 1. oktober blev ikke fundet.");

            var registreringer = fil!.SuccessRegistreringer;

            Assert.HasCount(106, registreringer);

            Assert.AreEqual(
                1504, registreringer.Sum(b => b.Opholdsminutter));

            Assert.AreEqual(
                0, registreringer.Count(b => b.ErUdgangstidBeregnet));

            // Alle registreringer skal tilhøre den 1. oktober.
            Assert.IsTrue(
                registreringer.All(b => b.Driftsdato.Date == forventetDato));
        }
    }
}
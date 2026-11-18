
using System;

// Giver adgang til MSTest.
using Microsoft.VisualStudio.TestTools.UnitTesting;

// Giver adgang til vores SQL Repository.
using MoviaDriftsoverblik.App.Repositories;

// Giver adgang til vores SQL-forbindelsesservice.
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // TESTCLASS:
    // Fortæller MSTest, at klassen
    // indeholder automatiserede tests.
    [TestClass]
    public class CsvKildeFilRepositoryIntegrationTests
    {
        // TESTMETHOD:
        // Fortæller MSTest, at metoden
        // skal kunne køres som en test.
        [TestMethod]

        // TESTCATEGORY:
        // Markerer testen som integrationstest,
        // fordi den bruger den rigtige SQL Server.
        [TestCategory("Integration")]

        public void HentAntalArkiveredeFiler_SkalKunneLaeseFraSqlServer()
        {
            // Opretter vores forbindelsesservice.
            SqlForbindelseService sqlService = new();

            // Kontrollerer, at forbindelsen
            // peger på den rigtige database.
            string databaseNavn =
                sqlService.HentAktivDatabase();

            Assert.AreEqual(
                "MoviaDriftsoverblikDb",
                databaseNavn);

            // Opretter vores Repository.
            //
            // Vi sender forbindelsesservicen
            // ind gennem konstruktøren.
            CsvKildeFilRepository repository =
                new CsvKildeFilRepository(sqlService);

            // Kalder repository-metoden,
            // som udfører SELECT COUNT(*)
            // på dbo.CsvKildeFil.
            int antal =
                repository.HentAntalArkiveredeFiler();

            // Udskriver antallet i testens output.
            Console.WriteLine(
                $"Arkiverede CSV-filer i SQL: {antal}");

            // Kontrollerer, at SQL Server
            // returnerer et gyldigt antal.
            Assert.IsTrue(
                antal >= 0,
                "Antallet af CSV-filer må ikke være negativt.");
        }
    }
}

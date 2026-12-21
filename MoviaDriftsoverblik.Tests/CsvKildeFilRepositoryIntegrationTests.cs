using System;
using System.Data;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester arkivering af originale CSV-filer i SQL Server.
    [TestClass]
    public class CsvKildeFilRepositoryIntegrationTests
    {
        private readonly SqlForbindelseService _sqlService = new();

        // Kontrollerer forbindelsen og adgangen til kildearkivet.
        [TestMethod]
        [TestCategory("Integration")]
        public void HentAntalArkiveredeFiler_SkalKunneLaeseFraSqlServer()
        {
            // Arrange
            CsvKildeFilRepository repository = new(_sqlService);

            // Act
            string databaseNavn = _sqlService.HentAktivDatabase();
            int antal = repository.HentAntalArkiveredeFiler();

            // Assert
            Assert.AreEqual("MoviaDriftsoverblikDb", databaseNavn);
            Assert.IsGreaterThanOrEqualTo(0, antal);
        }

        // Kontrollerer at filindholdet bevares, og at dubletter undgås.
        [TestMethod]
        [TestCategory("Integration")]
        public void GemOriginalCsvFil_SkalBevareOriginaleBytes()
        {
            // Arrange
            string filnavn = $"MTC_TEST_{Guid.NewGuid():N}.csv";

            string filsti = Path.Combine(
                Path.GetTempPath(), filnavn);

            string csvTekst =
                "TestId;Vaerdi\r\n" +
                $"{Guid.NewGuid():N};Test\r\n";

            byte[] originaleBytes = Encoding.UTF8.GetBytes(csvTekst);

            string forventetSha256 =
                Convert.ToHexString(SHA256.HashData(originaleBytes));

            CsvKildeFilRepository repository = new(_sqlService);

            int? testFilId = null;

            try
            {
                File.WriteAllBytes(filsti, originaleBytes);

                // Act
                int id = repository.GemOriginalCsvFil(filsti);
                testFilId = id;

                // Assert
                Assert.IsGreaterThanOrEqualTo(1, id);

                // Samme fil skal returnere det eksisterende ID.
                int idAndenGang = repository.GemOriginalCsvFil(filsti);

                Assert.AreEqual(id, idAndenGang);

                // Henter filindholdet direkte fra databasen.
                using SqlConnection forbindelse =
                    _sqlService.OpretForbindelse();

                forbindelse.Open();

                const string sql = @"
                    SELECT Filindhold
                    FROM dbo.CsvKildeFil
                    WHERE Id = @Id
                    AND Sha256 = @Sha256;";

                using SqlCommand kommando = new(sql, forbindelse);

                kommando.Parameters.Add(
                    "@Id", SqlDbType.Int).Value = id;

                kommando.Parameters.Add(
                    "@Sha256", SqlDbType.Char, 64)
                    .Value = forventetSha256;

                object? resultat = kommando.ExecuteScalar();

                Assert.IsNotNull(
                    resultat,
                    "CSV-filen blev ikke fundet i databasen.");

                byte[] gemteBytes = (byte[])resultat;

                // Sammenligner det originale og det gemte filindhold.
                CollectionAssert.AreEqual(
                    originaleBytes,
                    gemteBytes,
                    "Filens originale bytes blev ændret.");
            }
            finally
            {
                // Fjerner testdata fra databasen og computeren.
                try
                {
                    if (testFilId.HasValue)
                    {
                        SletTestfil(
                            testFilId.Value,
                            filnavn,
                            forventetSha256);
                    }
                }
                finally
                {
                    if (File.Exists(filsti))
                    {
                        File.Delete(filsti);
                    }
                }
            }
        }

        // Sletter kun den registrering, der tilhører testfilen.
        private void SletTestfil(
            int id,
            string filnavn,
            string sha256)
        {
            using SqlConnection forbindelse =
                _sqlService.OpretForbindelse();

            forbindelse.Open();

            const string sql = @"
                DELETE FROM dbo.CsvKildeFil
                WHERE Id = @Id
                AND Filnavn = @Filnavn
                AND Sha256 = @Sha256;";

            using SqlCommand kommando = new(sql, forbindelse);

            kommando.Parameters.Add(
                "@Id", SqlDbType.Int).Value = id;

            kommando.Parameters.Add(
                "@Filnavn", SqlDbType.NVarChar, 260)
                .Value = filnavn;

            kommando.Parameters.Add(
                "@Sha256", SqlDbType.Char, 64)
                .Value = sha256;

            kommando.ExecuteNonQuery();
        }
    }
}
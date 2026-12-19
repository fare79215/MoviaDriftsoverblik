using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester lagring af udgangstider og driftsdatoer i SQL Server.
    [TestClass]
    public class CsvSuccessRegistreringRepositoryIntegrationTests
    {
        [TestMethod]
        [TestCategory("Integration")]
        public void GemRegistrering_SkalBevareUdgangstiderOgDriftsdato()
        {
            // Arrange
            SqlForbindelseService sqlService = new();
            CsvSuccessRegistreringRepository repository = new();

            string token = Guid.NewGuid().ToString("N");

            byte[] filindhold =
                Encoding.UTF8.GetBytes("MTC testfil: " + token);

            string sha256 =
                Convert.ToHexString(SHA256.HashData(filindhold));

            using SqlConnection forbindelse =
                sqlService.OpretForbindelse();

            forbindelse.Open();

            // Testdata gemmes i en midlertidig transaktion.
            using SqlTransaction transaktion =
                forbindelse.BeginTransaction();

            try
            {
                int kildeId = OpretTestfil(
                    forbindelse,
                    transaktion,
                    token,
                    sha256,
                    filindhold);

                // Busbesøget strækker sig over midnat.
                DateTime indgang = new(2026, 10, 2, 23, 55, 0);
                DateTime udgang = new(2026, 10, 3, 0, 10, 0);

                // Registrering med original udgangstid.
                Busbesoeg original = new()
                {
                    TransaktionsId = "TEST-ORIGINAL-" + token,
                    OperatoerKode = "Operatoer01",
                    Indgangstid = indgang,
                    Udgangstid = udgang,
                    Opholdsminutter = 15,
                    ErUdgangstidBeregnet = false
                };

                // Registrering med beregnet udgangstid.
                Busbesoeg beregnet = new()
                {
                    TransaktionsId = "TEST-BEREGNET-" + token,
                    OperatoerKode = "Operatoer02",
                    Indgangstid = indgang,
                    Udgangstid = udgang,
                    Opholdsminutter = 15,
                    ErUdgangstidBeregnet = true
                };

                // Act
                int originalId = repository.GemRegistrering(
                    kildeId, original, forbindelse, transaktion);

                int beregnetId = repository.GemRegistrering(
                    kildeId, beregnet, forbindelse, transaktion);

                // Henter de gemte registreringer fra databasen.
                const string laesSql = @"
                    SELECT Id,
                           UdgangstidOriginal,
                           UdgangstidKontrolleret,
                           ErUdgangstidBeregnet,
                           Driftsdato
                    FROM dbo.CsvSuccessRegistrering
                    WHERE CsvKildeFilId = @KildeId
                    ORDER BY CASE WHEN Id = @OriginalId THEN 0 ELSE 1 END;";

                using SqlCommand laesKommando =
                    new(laesSql, forbindelse, transaktion);

                laesKommando.Parameters.Add(
                    "@KildeId", SqlDbType.Int).Value = kildeId;

                laesKommando.Parameters.Add(
                    "@OriginalId", SqlDbType.Int).Value = originalId;

                using SqlDataReader laeser =
                    laesKommando.ExecuteReader();

                // Assert - registrering med original udgangstid.
                Assert.IsTrue(laeser.Read());
                Assert.AreEqual(originalId, laeser.GetInt32(0));
                Assert.AreEqual(udgang, laeser.GetDateTime(1));
                Assert.AreEqual(udgang, laeser.GetDateTime(2));
                Assert.IsFalse(laeser.GetBoolean(3));
                Assert.AreEqual(indgang.Date, laeser.GetDateTime(4));

                // Assert - registrering med beregnet udgangstid.
                Assert.IsTrue(laeser.Read());
                Assert.AreEqual(beregnetId, laeser.GetInt32(0));
                Assert.IsTrue(laeser.IsDBNull(1));
                Assert.AreEqual(udgang, laeser.GetDateTime(2));
                Assert.IsTrue(laeser.GetBoolean(3));
                Assert.AreEqual(indgang.Date, laeser.GetDateTime(4));

                // Der skal være præcis to registreringer.
                Assert.IsFalse(laeser.Read());
            }
            finally
            {
                // Fjerner testdata ved at rulle transaktionen tilbage.
                if (transaktion.Connection != null)
                {
                    transaktion.Rollback();
                }
            }

            // Kontrollerer at testfilen er fjernet efter rollback.
            const string kontrolSql = @"
                SELECT COUNT(*)
                FROM dbo.CsvKildeFil
                WHERE Sha256 = @Sha256;";

            using SqlCommand kontrol = new(kontrolSql, forbindelse);

            kontrol.Parameters.Add(
                "@Sha256", SqlDbType.Char, 64).Value = sha256;

            Assert.AreEqual(
                0, Convert.ToInt32(kontrol.ExecuteScalar()));
        }

        // Opretter en midlertidig kildefil til integrationstesten.
        private static int OpretTestfil(
            SqlConnection forbindelse,
            SqlTransaction transaktion,
            string token,
            string sha256,
            byte[] filindhold)
        {
            const string sql = @"
                INSERT INTO dbo.CsvKildeFil
                    (Filnavn, Sha256, Filindhold)
                OUTPUT INSERTED.Id
                VALUES
                    (@Filnavn, @Sha256, @Filindhold);";

            using SqlCommand kommando =
                new(sql, forbindelse, transaktion);

            kommando.Parameters.Add(
                "@Filnavn", SqlDbType.NVarChar, 260)
                .Value = $"MTC_TEST_{token}.csv";

            kommando.Parameters.Add(
                "@Sha256", SqlDbType.Char, 64)
                .Value = sha256;

            kommando.Parameters.Add(
                "@Filindhold", SqlDbType.VarBinary, -1)
                .Value = filindhold;

            return Convert.ToInt32(kommando.ExecuteScalar());
        }
    }
}
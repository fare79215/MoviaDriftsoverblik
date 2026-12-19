using System;
using System.Collections.Generic;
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
    // Tester SQL-arkivering, dubletkontrol og tilbagerulning.
    [TestClass]
    public class CsvSqlArkiveringsServiceIntegrationTests
    {
        private readonly SqlForbindelseService _sql = new();

        // Kontrollerer at samme CSV-fil kun arkiveres én gang.
        [TestMethod]
        [TestCategory("Integration")]
        public void GemArkiveretFil_SkalGemmeAltOgUndgaaGentagenLagring()
        {
            // Arrange
            CsvSqlArkiveringsService arkivering = OpretArkivering();

            ArkiveretCsvFil fil = OpretTestFil(
                Guid.NewGuid().ToString("N"), false);

            try
            {
                // Act
                int foersteId = arkivering.GemArkiveretFil(fil);
                int andetId = arkivering.GemArkiveretFil(fil);

                // Assert
                Assert.IsGreaterThanOrEqualTo(1, foersteId);
                Assert.AreEqual(foersteId, andetId);

                var (antalFiler, antalSuccess) =
                    HentAntal(fil.Fingeraftryk);

                Assert.AreEqual(1, antalFiler);
                Assert.AreEqual(2, antalSuccess);
            }
            finally
            {
                RydOp(fil);
            }
        }

        // Kontrollerer at hele transaktionen rulles tilbage ved fejl.
        [TestMethod]
        [TestCategory("Integration")]
        public void GemArkiveretFil_SkalRulleAltTilbageHvisEnSuccessAfvises()
        {
            // Arrange
            CsvSqlArkiveringsService arkivering = OpretArkivering();

            ArkiveretCsvFil fil = OpretTestFil(
                Guid.NewGuid().ToString("N"), true);

            try
            {
                // Act og Assert
                SqlException fejl = Assert.ThrowsExactly<SqlException>(() =>
                {
                    arkivering.GemArkiveretFil(fil);
                });

                // SQL Server skal afvise den ugyldige registrering.
                Assert.AreEqual(547, fejl.Number);

                // Kontrollerer at arkiveringen er rullet tilbage.
                var (antalFiler, antalSuccess) =
                    HentAntal(fil.Fingeraftryk);

                Assert.AreEqual(0, antalFiler);
                Assert.AreEqual(0, antalSuccess);
            }
            finally
            {
                RydOp(fil);
            }
        }

        // Opretter arkiveringsservicen med de nødvendige afhængigheder.
        private CsvSqlArkiveringsService OpretArkivering()
        {
            return new CsvSqlArkiveringsService(
                _sql,
                new CsvSuccessRegistreringRepository());
        }

        // Opretter en testfil med to Success-registreringer.
        private static ArkiveretCsvFil OpretTestFil(
            string token,
            bool ugyldigAnden)
        {
            byte[] bytes = Encoding.UTF8.GetBytes("MTC_TEST_" + token);

            string sha256 =
                Convert.ToHexString(SHA256.HashData(bytes));

            DateTime indgang = new(2026, 10, 2, 23, 55, 0);

            List<Busbesoeg> success = new()
            {
                new Busbesoeg
                {
                    TransaktionsId = "TEST-A-" + token,
                    OperatoerKode = "Operatoer01",
                    Indgangstid = indgang,
                    Udgangstid = indgang.AddMinutes(15),
                    Opholdsminutter = 15,
                    ErUdgangstidBeregnet = false
                },

                new Busbesoeg
                {
                    TransaktionsId = "TEST-B-" + token,
                    OperatoerKode = "Operatoer02",
                    Indgangstid = indgang,

                    // Den ugyldige registrering har 20 minutters ophold
                    // mellem tidspunkterne, men kun 15 registrerede minutter.
                    Udgangstid = indgang.AddMinutes(ugyldigAnden ? 20 : 15),

                    Opholdsminutter = 15,
                    ErUdgangstidBeregnet = true
                }
            };

            return new ArkiveretCsvFil(
                "MTC_TEST_" + token + ".csv",
                sha256,
                bytes,
                success);
        }

        // Henter antallet af kildefiler og tilhørende Success-rækker.
        private (int Filer, int Success) HentAntal(string sha256)
        {
            using SqlConnection forbindelse = _sql.OpretForbindelse();

            forbindelse.Open();

            const string forespoergsel = @"
                SELECT
                    (SELECT COUNT(*)
                     FROM dbo.CsvKildeFil
                     WHERE Sha256 = @Sha256),

                    (SELECT COUNT(*)
                     FROM dbo.CsvSuccessRegistrering r
                     INNER JOIN dbo.CsvKildeFil f
                         ON f.Id = r.CsvKildeFilId
                     WHERE f.Sha256 = @Sha256);";

            using SqlCommand kommando =
                new(forespoergsel, forbindelse);

            kommando.Parameters.Add(
                "@Sha256", SqlDbType.Char, 64).Value = sha256;

            using SqlDataReader laeser = kommando.ExecuteReader();

            if (!laeser.Read())
            {
                throw new InvalidOperationException(
                    "SQL returnerede ikke antal rækker.");
            }

            return (laeser.GetInt32(0), laeser.GetInt32(1));
        }

        // Fjerner testens egne registreringer fra databasen.
        private void RydOp(ArkiveretCsvFil fil)
        {
            using SqlConnection forbindelse = _sql.OpretForbindelse();

            forbindelse.Open();

            using SqlTransaction transaktion =
                forbindelse.BeginTransaction();

            try
            {
                // Success-rækkerne slettes før kildefilen på grund af fremmednøglen.
                const string sletSql = @"
                    DELETE r
                    FROM dbo.CsvSuccessRegistrering r
                    INNER JOIN dbo.CsvKildeFil f
                        ON f.Id = r.CsvKildeFilId
                    WHERE f.Sha256 = @Sha256
                      AND f.Filnavn = @Filnavn;

                    DELETE FROM dbo.CsvKildeFil
                    WHERE Sha256 = @Sha256
                      AND Filnavn = @Filnavn;";

                using SqlCommand kommando =
                    new(sletSql, forbindelse, transaktion);

                kommando.Parameters.Add(
                    "@Sha256", SqlDbType.Char, 64)
                    .Value = fil.Fingeraftryk;

                kommando.Parameters.Add(
                    "@Filnavn", SqlDbType.NVarChar, 260)
                    .Value = fil.Filnavn;

                kommando.ExecuteNonQuery();

                transaktion.Commit();
            }
            catch
            {
                if (transaktion.Connection != null)
                {
                    transaktion.Rollback();
                }

                throw;
            }
        }
    }
}
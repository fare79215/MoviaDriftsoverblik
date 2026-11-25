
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
    [TestClass]
    public class CsvSqlArkiveringsServiceIntegrationTests
    {
        [TestMethod]
        [TestCategory("Integration")]
        public void GemArkiveretFil_SkalGemmeAltOgUndgaaGentagenLagring()
        {
            SqlForbindelseService sql = new();

            CsvSqlArkiveringsService arkivering =
                new(sql, new CsvSuccessRegistreringRepository());

            // Unikke testdata beskytter de rigtige CSV-registreringer.
            ArkiveretCsvFil fil = OpretTestFil(
                Guid.NewGuid().ToString("N"), false);

            try
            {
                // Første kald udfører COMMIT.
                // Andet kald må ikke oprette flere rækker.
                int foersteId = arkivering.GemArkiveretFil(fil);
                int andetId = arkivering.GemArkiveretFil(fil);

                Assert.IsGreaterThanOrEqualTo(1, foersteId);
                Assert.AreEqual(foersteId, andetId);

                var (antalFiler, antalSuccess) =
                    HentAntal(sql, fil.Fingeraftryk);

                Assert.AreEqual(1, antalFiler);
                Assert.AreEqual(2, antalSuccess);
            }
            finally
            {
                // Testens egne rækker fjernes efter kontrollen.
                RydOp(sql, fil);
            }
        }

        [TestMethod]
        [TestCategory("Integration")]
        public void GemArkiveretFil_SkalRulleAltTilbageHvisEnSuccessAfvises()
        {
            SqlForbindelseService sql = new();

            CsvSqlArkiveringsService arkivering =
                new(sql, new CsvSuccessRegistreringRepository());

            // Anden registrering får en ugyldig beregnet udgangstid.
            ArkiveretCsvFil fil = OpretTestFil(
                Guid.NewGuid().ToString("N"), true);

            try
            {
                bool afvistAfSql = false;

                try
                {
                    arkivering.GemArkiveretFil(fil);
                }
                catch (SqlException fejl) when (fejl.Number == 547)
                {
                    // SQL Server afviser rækken pga. CHECK-reglen.
                    afvistAfSql = true;
                }

                Assert.IsTrue(
                    afvistAfSql,
                    "Den ugyldige Success-registrering burde blive afvist.");

                // ROLLBACK skal have fjernet både kildefilen
                // og den første, gyldige Success-registrering.
                var (antalFiler, antalSuccess) =
                    HentAntal(sql, fil.Fingeraftryk);

                Assert.AreEqual(0, antalFiler);
                Assert.AreEqual(0, antalSuccess);
            }
            finally
            {
                // Ekstra oprydning ved en uventet fejl.
                RydOp(sql, fil);
            }
        }

        // Opretter en testkilde med to Success-registreringer.
        private static ArkiveretCsvFil OpretTestFil(
            string token,
            bool ugyldigAnden)
        {
            byte[] bytes =
                Encoding.UTF8.GetBytes("MTC_TEST_" + token);

            string sha256 = Convert.ToHexString(
                SHA256.HashData(bytes));

            DateTime indgang =
                new(2026, 10, 2, 23, 55, 0);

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

                    // Ugyldig test: 20 minutters udgangstid,
                    // men kun 15 registrerede opholdsminutter.
                    Udgangstid = indgang.AddMinutes(
                        ugyldigAnden ? 20 : 15),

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

        // Læser antal kildefiler og tilhørende Success-rækker.
        private static (int Filer, int Success) HentAntal(
            SqlForbindelseService sql,
            string sha256)
        {
            using SqlConnection forbindelse =
                sql.OpretForbindelse();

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
                "@Sha256", SqlDbType.Char, 64)
                .Value = sha256;

            using SqlDataReader laeser =
                kommando.ExecuteReader();

            if (!laeser.Read())
            {
                throw new InvalidOperationException(
                    "SQL returnerede ikke antal rækker.");
            }

            return (
                laeser.GetInt32(0),
                laeser.GetInt32(1)
            );
        }

        // Sletter kun testens egne rækker.
        private static void RydOp(
            SqlForbindelseService sql,
            ArkiveretCsvFil fil)
        {
            using SqlConnection forbindelse =
                sql.OpretForbindelse();

            forbindelse.Open();

            using SqlTransaction transaktion =
                forbindelse.BeginTransaction();

            try
            {
                // Sletter først Success-rækkerne pga. fremmednøglen.
                // Derefter slettes den originale testfil.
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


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
    [TestClass]
    public class CsvSuccessRegistreringRepositoryIntegrationTests
    {
        [TestMethod]
        [TestCategory("Integration")]
        public void GemRegistrering_SkalBevareUdgangstiderOgDriftsdato()
        {
            SqlForbindelseService sqlService = new();
            CsvSuccessRegistreringRepository repository = new();

            // Opretter en unik testfil og dens SHA256.
            string token = Guid.NewGuid().ToString("N");
            byte[] filindhold = Encoding.UTF8.GetBytes("MTC testfil: " + token);
            string sha256 = Convert.ToHexString(SHA256.HashData(filindhold));

            using SqlConnection forbindelse = sqlService.OpretForbindelse();
            forbindelse.Open();

            // Alle ændringer sker i én transaktion.
            using SqlTransaction transaktion = forbindelse.BeginTransaction();

            try
            {
                // Opretter en midlertidig kildefil i databasen.
                const string gemFilSql = @"
                    INSERT INTO dbo.CsvKildeFil
                        (Filnavn, Sha256, Filindhold)
                    OUTPUT INSERTED.Id
                    VALUES (@Filnavn, @Sha256, @Filindhold);";

                using SqlCommand filKommando =
                    new(gemFilSql, forbindelse, transaktion);

                filKommando.Parameters.Add(
                    "@Filnavn", SqlDbType.NVarChar, 260)
                    .Value = $"MTC_TEST_{token}.csv";

                filKommando.Parameters.Add(
                    "@Sha256", SqlDbType.Char, 64)
                    .Value = sha256;

                filKommando.Parameters.Add(
                    "@Filindhold", SqlDbType.VarBinary, -1)
                    .Value = filindhold;

                int kildeId = Convert.ToInt32(
                    filKommando.ExecuteScalar());

                // Busbesøg fra 2. oktober til 3. oktober.
                DateTime indgang = new(2026, 10, 2, 23, 55, 0);
                DateTime udgang = new(2026, 10, 3, 0, 10, 0);

                // Første besøg har en original udgangstid.
                Busbesoeg original = new()
                {
                    TransaktionsId = "TEST-ORIGINAL-" + token,
                    OperatoerKode = "Operatoer01",
                    Indgangstid = indgang,
                    Udgangstid = udgang,
                    Opholdsminutter = 15,
                    ErUdgangstidBeregnet = false
                };

                // Andet besøg mangler original udgangstid.
                Busbesoeg beregnet = new()
                {
                    TransaktionsId = "TEST-BEREGNET-" + token,
                    OperatoerKode = "Operatoer02",
                    Indgangstid = indgang,
                    Udgangstid = udgang,
                    Opholdsminutter = 15,
                    ErUdgangstidBeregnet = true
                };

                // Gemmer begge Success-registreringer i SQL.
                int originalId = repository.GemRegistrering(
                    kildeId, original, forbindelse, transaktion);

                int beregnetId = repository.GemRegistrering(
                    kildeId, beregnet, forbindelse, transaktion);

                // Henter de gemte oplysninger tilbage.
                const string laesSql = @"
                    SELECT Id, UdgangstidOriginal,
                           UdgangstidKontrolleret,
                           ErUdgangstidBeregnet, Driftsdato
                    FROM dbo.CsvSuccessRegistrering
                    WHERE Id IN (@OriginalId, @BeregnetId)
                    ORDER BY Id;";

                using SqlCommand laesKommando =
                    new(laesSql, forbindelse, transaktion);

                laesKommando.Parameters.Add(
                    "@OriginalId", SqlDbType.Int)
                    .Value = originalId;

                laesKommando.Parameters.Add(
                    "@BeregnetId", SqlDbType.Int)
                    .Value = beregnetId;

                using (SqlDataReader laeser =
                    laesKommando.ExecuteReader())
                {
                    // TEST 1: Original udgangstid findes.
                    Assert.IsTrue(laeser.Read());
                    Assert.AreEqual(originalId, laeser.GetInt32(0));
                    Assert.AreEqual(udgang, laeser.GetDateTime(1));
                    Assert.AreEqual(udgang, laeser.GetDateTime(2));
                    Assert.IsFalse(laeser.GetBoolean(3));
                    Assert.AreEqual(indgang.Date, laeser.GetDateTime(4));

                    // TEST 2: Original mangler og gemmes som NULL.
                    Assert.IsTrue(laeser.Read());
                    Assert.AreEqual(beregnetId, laeser.GetInt32(0));
                    Assert.IsTrue(laeser.IsDBNull(1));
                    Assert.AreEqual(udgang, laeser.GetDateTime(2));
                    Assert.IsTrue(laeser.GetBoolean(3));
                    Assert.AreEqual(indgang.Date, laeser.GetDateTime(4));

                    // Der skal kun være to testregistreringer.
                    Assert.IsFalse(laeser.Read());
                }
            }
            finally
            {
                // ROLLBACK fjerner testfilen og begge registreringer.
                if (transaktion.Connection != null)
                    transaktion.Rollback();
            }

            // Kontrollerer, at testfilen ikke ligger tilbage.
            using SqlCommand kontrol = new(
                "SELECT COUNT(*) FROM dbo.CsvKildeFil WHERE Sha256 = @Sha256;",
                forbindelse);

            kontrol.Parameters.Add(
                "@Sha256", SqlDbType.Char, 64)
                .Value = sha256;

            Assert.AreEqual(
                0,
                Convert.ToInt32(kontrol.ExecuteScalar()));
        }
    }
}

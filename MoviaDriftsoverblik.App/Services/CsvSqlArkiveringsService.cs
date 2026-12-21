using System;
using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Repositories;

namespace MoviaDriftsoverblik.App.Services
{
    // Arkiverer en CSV-fil og dens Success-registreringer i SQL Server.
    public class CsvSqlArkiveringsService
    {
        private readonly SqlForbindelseService _sqlForbindelse;
        private readonly CsvSuccessRegistreringRepository _registreringer;

        public CsvSqlArkiveringsService(
            SqlForbindelseService sqlForbindelse,
            CsvSuccessRegistreringRepository registreringer)
        {
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(nameof(sqlForbindelse));

            _registreringer = registreringer
                ?? throw new ArgumentNullException(nameof(registreringer));
        }

        // Gemmer kildefilen og returnerer dens database-ID.
        public int GemArkiveretFil(ArkiveretCsvFil fil)
        {
            ArgumentNullException.ThrowIfNull(fil);

            if (string.IsNullOrWhiteSpace(fil.Filnavn) ||
                fil.Filnavn.Length > 260)
            {
                throw new ArgumentException(
                    "Ugyldigt CSV-filnavn.", nameof(fil));
            }

            // Kontrollerer filens indhold mod det gemte fingeraftryk.
            byte[] originaleBytes = fil.HentOriginaltIndhold();

            string sha256 =
                Convert.ToHexString(SHA256.HashData(originaleBytes));

            if (!string.Equals(
                sha256,
                fil.Fingeraftryk,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "CSV-filens SHA256 stemmer ikke med kildearkivet.");
            }

            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            forbindelse.Open();

            // Kildefilen og registreringerne gemmes i samme transaktion.
            using SqlTransaction transaktion =
                forbindelse.BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Kontrollerer om filen findes, og beskytter mod samtidig import.
                const string findSql = @"
                    SELECT Id
                    FROM dbo.CsvKildeFil WITH (UPDLOCK, HOLDLOCK)
                    WHERE Sha256 = @Sha256;";

                using SqlCommand findKommando =
                    new(findSql, forbindelse, transaktion);

                findKommando.Parameters.Add(
                    "@Sha256", SqlDbType.Char, 64).Value = sha256;

                object? fundetId = findKommando.ExecuteScalar();

                int kildeFilId;

                if (fundetId != null && fundetId != DBNull.Value)
                {
                    kildeFilId = Convert.ToInt32(fundetId);

                    // Kontrollerer antallet af allerede gemte registreringer.
                    const string antalSql = @"
                        SELECT COUNT(*)
                        FROM dbo.CsvSuccessRegistrering
                        WHERE CsvKildeFilId = @KildeFilId;";

                    using SqlCommand antalKommando =
                        new(antalSql, forbindelse, transaktion);

                    antalKommando.Parameters.Add(
                        "@KildeFilId", SqlDbType.Int).Value = kildeFilId;

                    int gemteRaekker =
                        Convert.ToInt32(antalKommando.ExecuteScalar());

                    // Genbruger filens ID, hvis antallet af registreringer stemmer.
                    if (gemteRaekker == fil.SuccessRegistreringer.Count)
                    {
                        transaktion.Commit();
                        return kildeFilId;
                    }

                    // Afviser en eksisterende fil med et afvigende antal rækker.
                    if (gemteRaekker != 0)
                    {
                        throw new InvalidOperationException(
                            "Kildefilen har allerede et ufuldstændigt " +
                            "antal Success-rækker.");
                    }
                }
                else
                {
                    // Gemmer den originale CSV-fil.
                    const string gemFilSql = @"
                        INSERT INTO dbo.CsvKildeFil
                            (Filnavn, Sha256, Filindhold)
                        OUTPUT INSERTED.Id
                        VALUES
                            (@Filnavn, @Sha256, @Filindhold);";

                    using SqlCommand filKommando =
                        new(gemFilSql, forbindelse, transaktion);

                    filKommando.Parameters.Add(
                        "@Filnavn", SqlDbType.NVarChar, 260)
                        .Value = fil.Filnavn;

                    filKommando.Parameters.Add(
                        "@Sha256", SqlDbType.Char, 64)
                        .Value = sha256;

                    filKommando.Parameters.Add(
                        "@Filindhold", SqlDbType.VarBinary, -1)
                        .Value = originaleBytes;

                    object? nytId = filKommando.ExecuteScalar();

                    if (nytId == null || nytId == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "SQL Server returnerede ikke et fil-ID.");
                    }

                    kildeFilId = Convert.ToInt32(nytId);
                }

                // Bevarer alle originale Success-rækker, inklusive gentagelser.
                foreach (Busbesoeg besoeg in fil.SuccessRegistreringer)
                {
                    _registreringer.GemRegistrering(
                        kildeFilId,
                        besoeg,
                        forbindelse,
                        transaktion);
                }

                transaktion.Commit();

                return kildeFilId;
            }
            catch
            {
                // Ruller transaktionen tilbage ved fejl.
                if (transaktion.Connection != null)
                {
                    transaktion.Rollback();
                }

                throw;
            }
        }
    }
}
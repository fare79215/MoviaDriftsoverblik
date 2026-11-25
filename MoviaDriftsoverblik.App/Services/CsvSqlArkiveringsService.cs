
using System;
using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Repositories;

namespace MoviaDriftsoverblik.App.Services
{
    // Gemmer én arkiveret CSV-fil og alle dens Success-rækker samlet.
    // Kaldes først fra WPF, når vi har testet denne service særskilt.
    public class CsvSqlArkiveringsService
    {
        private readonly SqlForbindelseService _sqlForbindelse;
        private readonly CsvSuccessRegistreringRepository _registreringer;

        // Constructor injection: de nødvendige samarbejdspartnere gives udefra.
        public CsvSqlArkiveringsService(
            SqlForbindelseService sqlForbindelse,
            CsvSuccessRegistreringRepository registreringer)
        {
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(nameof(sqlForbindelse));

            _registreringer = registreringer
                ?? throw new ArgumentNullException(nameof(registreringer));
        }

        // Returnerer kildefilens ID i databasen.
        // Samme komplette kildefil gemmes ikke en gang til.
        public int GemArkiveretFil(ArkiveretCsvFil fil)
        {
            ArgumentNullException.ThrowIfNull(fil);

            if (string.IsNullOrWhiteSpace(fil.Filnavn) ||
                fil.Filnavn.Length > 260)
            {
                throw new ArgumentException(
                    "Ugyldigt CSV-filnavn.", nameof(fil));
            }

            // Bruger filens originale bytes fra kildearkivet.
            byte[] originaleBytes = fil.HentOriginaltIndhold();

            string sha256 = Convert.ToHexString(
                SHA256.HashData(originaleBytes));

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

            // Begynder én transaktion for hele arkiveringen.
            using SqlTransaction transaktion =
                forbindelse.BeginTransaction(
                    IsolationLevel.Serializable);

            try
            {
                // Kontrollerer om præcis samme kildefil findes.
                // Låsningen beskytter mod samtidig import.
                const string findSql = @"
                    SELECT Id
                    FROM dbo.CsvKildeFil WITH (UPDLOCK, HOLDLOCK)
                    WHERE Sha256 = @Sha256;";

                using SqlCommand findKommando =
                    new(findSql, forbindelse, transaktion);

                findKommando.Parameters.Add(
                    "@Sha256", SqlDbType.Char, 64)
                    .Value = sha256;

                object? fundetId =
                    findKommando.ExecuteScalar();

                int kildeFilId;

                if (fundetId != null &&
                    fundetId != DBNull.Value)
                {
                    // Kildefilen er allerede arkiveret.
                    kildeFilId = Convert.ToInt32(fundetId);

                    const string antalSql = @"
                        SELECT COUNT(*)
                        FROM dbo.CsvSuccessRegistrering
                        WHERE CsvKildeFilId = @KildeFilId;";

                    using SqlCommand antalKommando =
                        new(antalSql, forbindelse, transaktion);

                    antalKommando.Parameters.Add(
                        "@KildeFilId", SqlDbType.Int)
                        .Value = kildeFilId;

                    int gemteRaekker = Convert.ToInt32(
                        antalKommando.ExecuteScalar());

                    // Alle Success-rækker findes allerede.
                    if (gemteRaekker ==
                        fil.SuccessRegistreringer.Count)
                    {
                        transaktion.Commit();
                        return kildeFilId;
                    }

                    // En kildefil uden registreringer kan færdiggøres.
                    // En delvist gemt fil kræver nærmere undersøgelse.
                    if (gemteRaekker != 0)
                    {
                        throw new InvalidOperationException(
                            "Kildefilen har allerede et ufuldstændigt " +
                            "antal Success-rækker.");
                    }
                }
                else
                {
                    // Gemmer den originale CSV-fil i SQL Server.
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

                    object? nytId =
                        filKommando.ExecuteScalar();

                    if (nytId == null ||
                        nytId == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "SQL Server returnerede ikke et fil-ID.");
                    }

                    kildeFilId = Convert.ToInt32(nytId);
                }

                // Gemmer alle originale Success-rækker.
                // Gentagne transaktions-ID'er bevares som kildedata.
                foreach (Busbesoeg besoeg
                    in fil.SuccessRegistreringer)
                {
                    _registreringer.GemRegistrering(
                        kildeFilId,
                        besoeg,
                        forbindelse,
                        transaktion);
                }

                // Alle databasehandlinger lykkedes.
                transaktion.Commit();

                return kildeFilId;
            }
            catch
            {
                // En fejl medfører ROLLBACK af hele transaktionen.
                if (transaktion.Connection != null)
                {
                    transaktion.Rollback();
                }

                throw;
            }
        }
    }
}

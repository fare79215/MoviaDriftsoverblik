using System;
using System.Data;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App.Repositories
{
    // Håndterer arkivering af originale CSV-filer i SQL Server.
    public class CsvKildeFilRepository
    {
        private readonly SqlForbindelseService _sqlForbindelse;

        public CsvKildeFilRepository(SqlForbindelseService sqlForbindelse)
        {
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(nameof(sqlForbindelse));
        }

        // Henter antallet af arkiverede CSV-filer.
        public int HentAntalArkiveredeFiler()
        {
            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            forbindelse.Open();

            const string sql = "SELECT COUNT(*) FROM dbo.CsvKildeFil;";

            using SqlCommand kommando = new SqlCommand(sql, forbindelse);

            return Convert.ToInt32(kommando.ExecuteScalar());
        }

        // Gemmer CSV-filen og returnerer dens database-ID.
        public int GemOriginalCsvFil(string filsti)
        {
            if (string.IsNullOrWhiteSpace(filsti))
            {
                throw new ArgumentException(
                    "Du skal angive en gyldig filsti.",
                    nameof(filsti));
            }

            if (!File.Exists(filsti))
            {
                throw new FileNotFoundException(
                    "CSV-filen blev ikke fundet.",
                    filsti);
            }

            string filnavn = Path.GetFileName(filsti);

            // Filnavnet skal overholde databasens feltlængde.
            if (filnavn.Length > 260)
            {
                throw new ArgumentException(
                    "Filnavnet må højst være 260 tegn.",
                    nameof(filsti));
            }

            // Læser den originale fil og beregner dens kontrolværdi.
            byte[] filindhold = File.ReadAllBytes(filsti);
            string sha256 = Convert.ToHexString(SHA256.HashData(filindhold));

            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            forbindelse.Open();

            // Kontrollerer om filindholdet allerede er arkiveret.
            const string findSql = @"
                SELECT Id
                FROM dbo.CsvKildeFil
                WHERE Sha256 = @Sha256;";

            using (SqlCommand findKommando =
                new SqlCommand(findSql, forbindelse))
            {
                findKommando.Parameters.Add(
                    "@Sha256", SqlDbType.Char, 64).Value = sha256;

                object? eksisterendeId = findKommando.ExecuteScalar();

                if (eksisterendeId != null && eksisterendeId != DBNull.Value)
                {
                    return Convert.ToInt32(eksisterendeId);
                }
            }

            // Arkiverer filen og henter det nye ID.
            const string insertSql = @"
                INSERT INTO dbo.CsvKildeFil
                    (Filnavn, Sha256, Filindhold)
                OUTPUT INSERTED.Id
                VALUES
                    (@Filnavn, @Sha256, @Filindhold);";

            using SqlCommand insertKommando =
                new SqlCommand(insertSql, forbindelse);

            insertKommando.Parameters.Add(
                "@Filnavn", SqlDbType.NVarChar, 260).Value = filnavn;

            insertKommando.Parameters.Add(
                "@Sha256", SqlDbType.Char, 64).Value = sha256;

            insertKommando.Parameters.Add(
                "@Filindhold", SqlDbType.VarBinary, -1).Value = filindhold;

            object? nytId = insertKommando.ExecuteScalar();

            if (nytId == null || nytId == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "SQL Server returnerede ikke et fil-ID.");
            }

            return Convert.ToInt32(nytId);
        }
    }
}